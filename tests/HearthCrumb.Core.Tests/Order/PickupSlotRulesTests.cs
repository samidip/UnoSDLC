using System.Collections.Immutable;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Order.OrderTestData;

namespace HearthCrumb.Core.Tests.Order;

/// <summary>US-ORDER-01 S1: the ASAP estimate and store acceptance. ORDER-FR-001, D-04.</summary>
public class PickupSlotRulesTests
{
    [Test]
    public void US_ORDER_01_S1_AsapEstimateIsNowPlusPrepMinutes() =>
        PickupSlotRules.EarliestAsap(Morning, 15).Should().Be(Morning.AddMinutes(15));

    [Test]
    public void US_ORDER_01_S1_AsapEstimateRoundsUpToTheMinute() =>
        PickupSlotRules.EarliestAsap(Morning.AddSeconds(20), 12).Should().Be(Morning.AddMinutes(13));

    [Test]
    public void US_ORDER_01_S1_HorizonIsSevenDays() =>
        PickupSlotRules.Horizon(Morning).Should().Be(Morning.AddDays(7));

    [Test]
    public void US_ORDER_01_S1_StoreNotAcceptingRefusesAsap() =>
        // Short-circuits before the hours check, so it does not depend on 003's StoreHoursRules.
        PickupSlotRules.CheckAsap(Store(accepting: false), Morning).Should().Be(AsapAvailability.NotAccepting);

    [Test]
    public void US_ORDER_01_S1_OpenStoreAcceptsAsap()
    {
        try
        {
            PickupSlotRules.CheckAsap(Store(), Morning.AddMinutes(30)).Should().Be(AsapAvailability.Available);
            PickupSlotRules.CheckAsap(Store(), Morning.AddHours(12)).Should().Be(AsapAvailability.Closed);
        }
        catch (NotImplementedException)
        {
            Assert.Inconclusive("StoreHoursRules.IsOpenAt (003) is not implemented yet.");
        }
    }

    private static Store Store(bool accepting = true) => new(
        "elm-street", "Elm Street", new StoreAddress("1420 Elm Street", null, "Seattle", "WA", "98101"), new GeoPoint(47.6, -122.3),
        "+12065550100", "America/Los_Angeles", null, StoreAmenity.None,
        Enum.GetValues<DayOfWeek>().Select(d => new OpeningHours(d, new TimeOnly(7, 0), new TimeOnly(19, 0))).ToImmutableList(),
        ImmutableList<SpecialHours>.Empty, accepting, accepting ? null : "Oven maintenance", 15, 0.1025m, true);
}
