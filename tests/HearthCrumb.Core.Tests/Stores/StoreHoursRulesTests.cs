using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Stores.TestStores;

namespace HearthCrumb.Core.Tests.Stores;

/// <summary>Store status in the store's local time (STORE-FR-004, SC-STORE-004), shown on every StorePicker row.</summary>
public class StoreHoursRulesTests
{
    private static readonly string[] Zones = ["America/Los_Angeles", "America/New_York", "Pacific/Honolulu", "Australia/Lord_Howe"];

    [TestCaseSource(nameof(Zones))]
    public void OpenAtOpeningBoundary_ClosedAtClosingBoundary(string zone)
    {
        var store = Make(zone: zone);
        StoreHoursRules.GetStatus(store, At(zone, 2026, 12, 18, 7, 0)).State.Should().Be(StoreOpenState.Open);
        StoreHoursRules.GetStatus(store, At(zone, 2026, 12, 18, 6, 59)).State.Should().Be(StoreOpenState.Closed);
        StoreHoursRules.GetStatus(store, At(zone, 2026, 12, 18, 19, 0)).State.Should().Be(StoreOpenState.Closed);
    }

    [TestCaseSource(nameof(Zones))]
    public void OpenUntil_ReportsStoreLocalClosingTime(string zone)
    {
        var status = StoreHoursRules.GetStatus(Make(zone: zone), At(zone, 2026, 12, 18, 14, 35));
        status.State.Should().Be(StoreOpenState.Open);
        status.ClosesAtLocal.Should().Be(new DateTime(2026, 12, 18, 19, 0, 0));
    }

    [TestCase(31, StoreOpenState.Open)]
    [TestCase(30, StoreOpenState.ClosingSoon)]
    [TestCase(1, StoreOpenState.ClosingSoon)]
    public void ClosingSoon_WithinThirtyMinutes(int minutesBeforeClose, StoreOpenState expected)
    {
        var now = At("America/Los_Angeles", 2026, 12, 18, 19, 0).AddMinutes(-minutesBeforeClose);
        StoreHoursRules.GetStatus(Make(), now).State.Should().Be(expected);
    }

    [Test]
    public void SpansMidnight_OpenAfterMidnight_ClosedAtClose()
    {
        var store = Make(opens: new TimeOnly(7, 0), closes: new TimeOnly(1, 0));
        StoreHoursRules.GetStatus(store, At("America/Los_Angeles", 2026, 12, 18, 23, 59)).State.Should().Be(StoreOpenState.Open);
        StoreHoursRules.GetStatus(store, At("America/Los_Angeles", 2026, 12, 19, 0, 30)).State.Should().Be(StoreOpenState.ClosingSoon);
        var closed = StoreHoursRules.GetStatus(store, At("America/Los_Angeles", 2026, 12, 19, 1, 0));
        closed.State.Should().Be(StoreOpenState.Closed);
        closed.NextOpenLocal.Should().Be(new DateTime(2026, 12, 19, 7, 0, 0));
    }

    [Test]
    public void ClosedAllDay_NextOpeningIsTheFollowingDay()
    {
        var weekly = Enum.GetValues<DayOfWeek>().Select(d => d == DayOfWeek.Sunday
            ? new OpeningHours(d, null, null)
            : new OpeningHours(d, new TimeOnly(7, 0), new TimeOnly(17, 0)));
        var status = StoreHoursRules.GetStatus(Make(weekly: weekly), At("America/Los_Angeles", 2026, 12, 20, 10, 0)); // Sunday
        status.State.Should().Be(StoreOpenState.Closed);
        status.NextOpenLocal.Should().Be(new DateTime(2026, 12, 21, 7, 0, 0));
    }

    [Test]
    public void SpecialHours_ClosureOverridesWeeklyHours_WithReason()
    {
        var store = Make(special: [new SpecialHours(new DateOnly(2026, 12, 25), true, null, null, "Christmas Day")]);
        var status = StoreHoursRules.GetStatus(store, At("America/Los_Angeles", 2026, 12, 25, 10, 0));
        status.State.Should().Be(StoreOpenState.Closed);
        status.IsSpecialHours.Should().BeTrue();
        status.SpecialHoursReason.Should().Be("Christmas Day");
        status.NextOpenLocal.Should().Be(new DateTime(2026, 12, 26, 7, 0, 0));
    }

    [Test]
    public void SpecialHours_EarlyClose()
    {
        var store = Make(special: [new SpecialHours(new DateOnly(2026, 12, 24), false, new TimeOnly(7, 0), new TimeOnly(14, 0), "Christmas Eve")]);
        StoreHoursRules.GetStatus(store, At("America/Los_Angeles", 2026, 12, 24, 13, 45)).State.Should().Be(StoreOpenState.ClosingSoon);
        StoreHoursRules.IsOpenAt(store, At("America/Los_Angeles", 2026, 12, 24, 15, 0)).Should().BeFalse();
    }

    [Test]
    public void NoOpeningWithin14Days_NextOpenIsNull()
    {
        var weekly = Enum.GetValues<DayOfWeek>().Select(d => new OpeningHours(d, null, null));
        StoreHoursRules.GetStatus(Make(weekly: weekly), At("America/Los_Angeles", 2026, 12, 18, 10, 0)).NextOpenLocal.Should().BeNull();
    }

    [Test]
    public void DeviceZoneDoesNotMatter_StoreZoneDecides()
    {
        // 2026-12-18 08:00 in New York is 05:00 in Seattle: a Seattle store is still closed
        var instant = At("America/New_York", 2026, 12, 18, 8, 0);
        StoreHoursRules.GetStatus(Make(zone: "America/Los_Angeles"), instant).State.Should().Be(StoreOpenState.Closed);
        StoreHoursRules.GetStatus(Make(zone: "America/New_York"), instant).State.Should().Be(StoreOpenState.Open);
    }

    [Test]
    public void DstTransitions_KeepWallClockHours()
    {
        StoreHoursRules.GetStatus(Make(), At("America/Los_Angeles", 2027, 3, 14, 7, 30)).State.Should().Be(StoreOpenState.Open);
        StoreHoursRules.GetStatus(Make(), At("America/Los_Angeles", 2027, 11, 7, 18, 45)).State.Should().Be(StoreOpenState.ClosingSoon);
    }

    [Test]
    public void IsOpenAt_MatchesGetStatus()
    {
        var store = Make(opens: new TimeOnly(7, 0), closes: new TimeOnly(1, 0));
        var start = At("America/Los_Angeles", 2026, 12, 18, 0, 0);
        for (var m = 0; m < 48 * 60; m += 15)
        {
            var t = start.AddMinutes(m);
            StoreHoursRules.IsOpenAt(store, t).Should().Be(StoreHoursRules.GetStatus(store, t).State != StoreOpenState.Closed);
        }
    }

    [Test]
    public void GetWeek_StartsToday_AndUpcomingSpecialHoursAreWithin14Days()
    {
        var store = Make(special:
        [
            new SpecialHours(new DateOnly(2026, 12, 24), false, new TimeOnly(7, 0), new TimeOnly(14, 0), "Christmas Eve"),
            new SpecialHours(new DateOnly(2027, 1, 1), true, null, null, "New Year's Day"),
        ]);
        var now = At("America/Los_Angeles", 2026, 12, 18, 9, 0);
        var week = StoreHoursRules.GetWeek(store, now);
        week.Should().HaveCount(7);
        week[0].IsToday.Should().BeTrue();
        week[0].Date.Should().Be(new DateOnly(2026, 12, 18));
        week.Skip(1).Should().OnlyContain(d => !d.IsToday);
        week.Single(d => d.Date == new DateOnly(2026, 12, 24)).Closes.Should().Be(new TimeOnly(14, 0));
        StoreHoursRules.GetUpcomingSpecialHours(store, now).Select(s => s.Reason).Should().Equal("Christmas Eve");
    }
}
