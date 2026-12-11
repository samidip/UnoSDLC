using System.Diagnostics;
using System.Globalization;
using HearthCrumb.Rules;

namespace HearthCrumb.Core.Tests.Order;

/// <summary>
/// US-ORDER-02 S1 (PCR-01): order times read on the store's clock, whatever the device's zone. Every instant here has an
/// explicit offset, so the result never depends on the test machine's zone. STORE-FR-004, SC-STORE-004.
/// </summary>
public class StoreTimeTests
{
    private const string Seattle = "America/Los_Angeles";
    private const string NewYork = "America/New_York";

    private static string Clock(DateTimeOffset at) => at.ToString("h:mm tt", CultureInfo.InvariantCulture);

    [Test]
    public void US_ORDER_02_S1_SeattleOrderReadsOnTheStoreClock()
    {
        // 7:45 AM in Seattle, seen from a device on US Eastern time (10:45 AM there)
        var placed = new DateTimeOffset(2026, 12, 9, 10, 45, 0, TimeSpan.FromHours(-5));
        var estimate = PickupSlotRules.EarliestAsap(placed, 15);

        var local = StoreTime.ToStoreLocal(estimate, Seattle);

        Clock(local).Should().Be("8:00 AM");
        local.Offset.Should().Be(TimeSpan.FromHours(-8));
        local.Should().Be(estimate, "the instant is unchanged; only the wall clock moves");
    }

    [Test]
    public void US_ORDER_02_S1_SameInstantReadsDifferentlyInTwoStoreZones()
    {
        var at = new DateTimeOffset(2026, 12, 9, 16, 0, 0, TimeSpan.Zero);

        Clock(StoreTime.ToStoreLocal(at, Seattle)).Should().Be("8:00 AM");
        Clock(StoreTime.ToStoreLocal(at, NewYork)).Should().Be("11:00 AM");
    }

    [Test]
    public void US_ORDER_02_S1_SummerOrderUsesDaylightTime()
    {
        // 7:45 AM PDT (UTC−7) on a July morning
        var placed = new DateTimeOffset(2026, 7, 15, 14, 45, 0, TimeSpan.Zero);

        var local = StoreTime.ToStoreLocal(PickupSlotRules.EarliestAsap(placed, 15), Seattle);

        Clock(local).Should().Be("8:00 AM");
        local.Offset.Should().Be(TimeSpan.FromHours(-7));
    }

    [Test]
    public void US_ORDER_02_S1_EstimateAcrossFallBackReadsStandardTime()
    {
        // 1 Nov 2026: 1:50 AM PDT; clocks fall back at 2:00 AM PDT to 1:00 AM PST, so +15 min reads 1:05 AM
        var placed = new DateTimeOffset(2026, 11, 1, 8, 50, 0, TimeSpan.Zero);

        Clock(StoreTime.ToStoreLocal(placed, Seattle)).Should().Be("1:50 AM");
        var ready = StoreTime.ToStoreLocal(PickupSlotRules.EarliestAsap(placed, 15), Seattle);
        Clock(ready).Should().Be("1:05 AM");
        ready.Offset.Should().Be(TimeSpan.FromHours(-8));
    }

    [Test]
    public void US_ORDER_02_S1_EstimateAcrossSpringForwardReadsDaylightTime()
    {
        // 8 Mar 2026: 1:50 AM PST; clocks spring forward at 2:00 AM to 3:00 AM PDT, so +15 min reads 3:05 AM
        var placed = new DateTimeOffset(2026, 3, 8, 9, 50, 0, TimeSpan.Zero);

        var ready = StoreTime.ToStoreLocal(PickupSlotRules.EarliestAsap(placed, 15), Seattle);

        Clock(ready).Should().Be("3:05 AM");
        ready.Offset.Should().Be(TimeSpan.FromHours(-7));
    }

    [TestCase("Not/AZone")]
    [TestCase("")]
    [TestCase(null)]
    public void US_ORDER_02_S1_UnknownZoneFallsBackToUtcAndIsFlagged(string? zoneId)
    {
        var at = new DateTimeOffset(2026, 12, 9, 7, 45, 0, TimeSpan.FromHours(-8));
        var listener = new RecordingListener();
        Trace.Listeners.Add(listener);
        try
        {
            var act = () => StoreTime.ToStoreLocal(at, zoneId, out _);
            act.Should().NotThrow();

            var local = StoreTime.ToStoreLocal(at, zoneId, out var usedFallback);

            usedFallback.Should().BeTrue();
            local.Offset.Should().Be(TimeSpan.Zero);
            Clock(local).Should().Be("3:45 PM");
            listener.Messages.Should().Contain(m => m.Contains("unknown store time zone"));
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }
    }

    [Test]
    public void US_ORDER_02_S1_KnownZoneIsNotFlagged()
    {
        StoreTime.ToStoreLocal(DateTimeOffset.UnixEpoch, Seattle, out var usedFallback);
        usedFallback.Should().BeFalse();
    }

    [Test]
    public void US_ORDER_02_S1_UnknownZoneDoesNotChangeStoreHoursBehaviour()
    {
        // StoreHoursRules keeps throwing for an invalid store zone (003 validates ids on load); only StoreTime falls back
        StoreTime.ToStoreLocal(DateTimeOffset.UnixEpoch, "Not/AZone");
        var store = TestStoresWithZone("Not/AZone");
        var act = () => StoreHoursRules.ToStoreLocal(store, DateTimeOffset.UnixEpoch);
        act.Should().Throw<TimeZoneNotFoundException>();
    }

    [Test]
    public void US_ORDER_02_S1_TodayAndTomorrowAreJudgedOnTheStoreClock()
    {
        // Ordered 8:45 PM in Seattle (11:45 PM in New York), ready 9:15 PM: still "today" at the store,
        // although a device on Eastern time is already past midnight
        var evening = new DateTimeOffset(2026, 12, 9, 20, 45, 0, TimeSpan.FromHours(-8));
        var estimate = evening.AddMinutes(30);
        StoreTime.DaysFrom(evening, estimate, Seattle).Should().Be(0);
        StoreTime.DaysFrom(evening, estimate, NewYork).Should().Be(1);

        // Past the store's midnight it is "tomorrow"
        var late = new DateTimeOffset(2026, 12, 9, 23, 55, 0, TimeSpan.FromHours(-8));
        StoreTime.DaysFrom(late, late.AddMinutes(15), Seattle).Should().Be(1);
    }

    private static HearthCrumb.Models.Store TestStoresWithZone(string zone) =>
        HearthCrumb.Core.Tests.Stores.TestStores.Make(zone: zone);

    private sealed class RecordingListener : TraceListener
    {
        public List<string> Messages { get; } = new();

        public override void Write(string? message) { }

        public override void WriteLine(string? message) { if (message is not null) Messages.Add(message); }

        public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? format, params object?[]? args) =>
            Messages.Add(args is null || format is null ? format ?? "" : string.Format(CultureInfo.InvariantCulture, format, args));
    }
}
