using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Stores.TestStores;

namespace HearthCrumb.Core.Tests.Stores;

/// <summary>US-STORE-01 S4: a store that closes within 30 minutes shows "Closing soon" (STORE-FR-004), in store time.</summary>
public class StoreClosingSoonTests
{
    private const string Pacific = "America/Los_Angeles";

    [TestCase(31, StoreOpenState.Open)]
    [TestCase(30, StoreOpenState.ClosingSoon)]
    [TestCase(1, StoreOpenState.ClosingSoon)]
    [TestCase(0, StoreOpenState.Closed)]
    public void US_STORE_01_S4_StoreClosingWithin30MinShowsClosingSoon(int minutesBeforeClose, StoreOpenState expected)
    {
        var now = At(Pacific, 2026, 12, 18, 19, 0).AddMinutes(-minutesBeforeClose);
        StoreHoursRules.GetStatus(Make(), now).State.Should().Be(expected);
    }

    [Test]
    public void US_STORE_01_S4_ClosingSoonReportsTheClosingTime()
    {
        // The shared mock scene: Fri Dec 18, 2:35 PM; University District closes at 3pm
        var store = Make("university-district", closes: new TimeOnly(15, 0));
        var status = StoreHoursRules.GetStatus(store, At(Pacific, 2026, 12, 18, 14, 35));
        status.State.Should().Be(StoreOpenState.ClosingSoon);
        status.ClosesAtLocal.Should().Be(new DateTime(2026, 12, 18, 15, 0, 0));
    }

    [TestCase(0, 29, StoreOpenState.Open)]
    [TestCase(0, 30, StoreOpenState.ClosingSoon)]
    [TestCase(0, 59, StoreOpenState.ClosingSoon)]
    [TestCase(1, 0, StoreOpenState.Closed)]
    public void US_STORE_01_S4_ClosePastMidnight(int hour, int minute, StoreOpenState expected)
    {
        // Capitol Hill: 7am–1am, so 00:30 the next day is 30 minutes before close
        var store = Make("capitol-hill", closes: new TimeOnly(1, 0));
        StoreHoursRules.GetStatus(store, At(Pacific, 2026, 12, 19, hour, minute)).State.Should().Be(expected);
    }

    [Test]
    public void US_STORE_01_S4_ClosingSoonBeforeMidnightWhenTheDayEndsAtMidnight()
    {
        var store = Make(closes: new TimeOnly(0, 0));
        StoreHoursRules.GetStatus(store, At(Pacific, 2026, 12, 18, 23, 40)).State.Should().Be(StoreOpenState.ClosingSoon);
        StoreHoursRules.GetStatus(store, At(Pacific, 2026, 12, 18, 23, 20)).State.Should().Be(StoreOpenState.Open);
    }

    [Test]
    public void US_STORE_01_S4_SpecialHoursEarlyCloseIsClosingSoon()
    {
        var store = Make(special: [new SpecialHours(new DateOnly(2026, 12, 24), false, new TimeOnly(7, 0), new TimeOnly(14, 0), "Christmas Eve")]);
        StoreHoursRules.GetStatus(store, At(Pacific, 2026, 12, 24, 13, 31)).State.Should().Be(StoreOpenState.ClosingSoon);
        StoreHoursRules.GetStatus(store, At(Pacific, 2026, 12, 24, 13, 29)).State.Should().Be(StoreOpenState.Open);
        // The weekly hours (7pm) don't apply that day
        StoreHoursRules.GetStatus(store, At(Pacific, 2026, 12, 24, 18, 45)).State.Should().Be(StoreOpenState.Closed);
    }

    [Test]
    public void US_STORE_01_S4_StoreZoneDecidesNotTheDevice()
    {
        // 6:40 PM in Seattle is 9:40 PM on the US Eastern build machine: still Closing soon for a Pacific store
        var store = Make();
        StoreHoursRules.GetStatus(store, At("America/New_York", 2026, 12, 18, 21, 40)).State.Should().Be(StoreOpenState.ClosingSoon);
    }
}
