using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Stores.TestStores;

namespace HearthCrumb.Core.Tests.Home;

/// <summary>US-HOME-02 store card and Start order mode (task T026). HOME-FR-004, HOME-FR-005, HOME-FR-006.</summary>
public class HomeStoreRulesTests
{
    private const string Seattle = "America/Los_Angeles";

    // Fri, Dec 18, 2026 in Seattle; TestStores open 7:00 AM to 7:00 PM every day
    private static DateTimeOffset Fri(int h, int m = 0) => At(Seattle, 2026, 12, 18, h, m);

    [Test]
    public void US_HOME_02_S3_NoStore_IsNoStore() =>
        HomeStoreRules.Summarize(null, Fri(9)).Should().Be(HomeStoreSummary.None);

    [Test]
    public void US_HOME_02_S1_OpenStore_IsAsapWithEstimateAndClosingTime()
    {
        var s = HomeStoreRules.Summarize(Make(), Fri(9));
        s.StoreId.Should().Be("elm-street");
        s.StoreName.Should().Be("Elm Street");
        s.Mode.Should().Be(StartOrderMode.Asap);
        s.IsOpen.Should().BeTrue();
        s.IsClosingSoon.Should().BeFalse();
        s.AsapEstimate.Should().Be(TimeSpan.FromMinutes(15));
        s.ClosesAt!.Value.DateTime.Should().Be(new DateTime(2026, 12, 18, 19, 0, 0));
        s.NextOpening.Should().BeNull();
    }

    [Test]
    public void US_HOME_02_S4_ClosedStore_IsScheduledWithTomorrowsOpening()
    {
        var s = HomeStoreRules.Summarize(Make(), Fri(19, 40));
        s.Mode.Should().Be(StartOrderMode.Scheduled);
        s.IsOpen.Should().BeFalse();
        s.AsapEstimate.Should().BeNull();
        s.NextOpening.Should().Be(At(Seattle, 2026, 12, 19, 7));
        s.NextOpening!.Value.DateTime.Should().Be(new DateTime(2026, 12, 19, 7, 0, 0), "it carries the store's wall clock");
    }

    [Test]
    public void US_HOME_02_S4_BeforeOpening_NextOpeningIsToday() =>
        HomeStoreRules.Summarize(Make(), Fri(6)).NextOpening.Should().Be(Fri(7));

    [TestCase(6, 59, StartOrderMode.Scheduled)]
    [TestCase(7, 0, StartOrderMode.Asap)]
    [TestCase(18, 59, StartOrderMode.Asap)]
    [TestCase(19, 0, StartOrderMode.Scheduled)]
    public void US_HOME_02_S1_S4_BoundaryMinutes(int h, int m, StartOrderMode expected) =>
        HomeStoreRules.Summarize(Make(), Fri(h, m)).Mode.Should().Be(expected);

    [TestCase(18, 29, false)]
    [TestCase(18, 30, true)]
    public void US_HOME_02_S1_ClosingSoon(int h, int m, bool expected) =>
        HomeStoreRules.Summarize(Make(), Fri(h, m)).IsClosingSoon.Should().Be(expected);

    [Test]
    public void US_HOME_02_S1_HoursPastMidnight_StayOpen()
    {
        var late = Make(opens: new TimeOnly(7, 0), closes: new TimeOnly(1, 0));
        HomeStoreRules.Summarize(late, At(Seattle, 2026, 12, 19, 0, 15)).Mode.Should().Be(StartOrderMode.Asap);
        HomeStoreRules.Summarize(late, At(Seattle, 2026, 12, 19, 1, 0)).NextOpening.Should().Be(At(Seattle, 2026, 12, 19, 7));
    }

    [Test]
    public void US_HOME_02_S4_SpecialHoursClosedDay_IsSkipped()
    {
        var store = Make(special: [new SpecialHours(new DateOnly(2026, 12, 19), true, null, null, "Staff day")]);
        HomeStoreRules.Summarize(store, Fri(20)).NextOpening.Should().Be(At(Seattle, 2026, 12, 20, 7));
    }

    [Test]
    public void US_HOME_02_S4_NextOpeningAfterDaylightSavingChange_UsesTheNewOffset()
    {
        // Clocks go forward in Seattle on Sun, Mar 14, 2027
        var s = HomeStoreRules.Summarize(Make(), At(Seattle, 2027, 3, 13, 20));
        s.NextOpening!.Value.Offset.Should().Be(TimeSpan.FromHours(-7));
        s.NextOpening.Value.DateTime.Should().Be(new DateTime(2027, 3, 14, 7, 0, 0));
    }

    [TestCase(9)]
    [TestCase(22)]
    public void US_HOME_02_Edge_NotAcceptingOrders_IsUnavailableWithReason_OpenOrClosed(int hour)
    {
        var s = HomeStoreRules.Summarize(Make(accepting: false, reason: "Oven maintenance: back tomorrow"), Fri(hour));
        s.Mode.Should().Be(StartOrderMode.Unavailable);
        s.UnavailableReason.Should().Be("Oven maintenance: back tomorrow");
        s.AsapEstimate.Should().BeNull();
    }

    [Test]
    public void US_HOME_02_Edge_NoOpeningWithinTwoWeeks_IsUnavailable()
    {
        var s = HomeStoreRules.Summarize(Make(weekly: Enum.GetValues<DayOfWeek>().Select(d => new OpeningHours(d, null, null))), Fri(9));
        s.Mode.Should().Be(StartOrderMode.Unavailable);
        s.UnavailableReason.Should().BeNull();
        s.NextOpening.Should().BeNull();
    }
}
