using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Stores.TestStores;

namespace HearthCrumb.Core.Tests.Stores;

/// <summary>US-STORE-01 (find stores near me): StoreSearchRules.SortByDistance and DisplayDistance. STORE-FR-001.</summary>
public class StoreSearchRulesNearbyTests
{
    /// <summary>Downtown Seattle, the device position of the store-location-seattle mock scenario.</summary>
    private static readonly GeoPoint Downtown = new(47.6080, -122.3350);

    private static readonly Store[] Stores =
    [
        Make("ballard", location: new GeoPoint(47.667, -122.384), zip: "98107"),
        Make("elm-street", location: new GeoPoint(47.6097, -122.337)),
        Make("tacoma-proctor", location: new GeoPoint(47.146, -122.475), city: "Tacoma", zip: "98407"),
        Make("pike-place", location: new GeoPoint(47.6094, -122.3417)),
        Make("capitol-hill", location: new GeoPoint(47.6253, -122.321), zip: "98122"),
        Make("closed-for-good", active: false, location: new GeoPoint(47.6081, -122.3351)),
    ];

    [Test]
    public void US_STORE_01_S1_GrantedListsNearestFirstWithDistance()
    {
        var result = StoreSearchRules.SortByDistance(Stores, Downtown);

        result.Outcome.Should().Be(StoreSearchOutcome.Nearby);
        result.Origin.Should().Be(Downtown);
        result.Stores.Select(s => s.Store.Id).Should().Equal("elm-street", "pike-place", "capitol-hill", "ballard", "tacoma-proctor");
        result.Stores.Should().OnlyContain(s => s.DistanceMiles.HasValue);
        result.Stores.Select(s => s.DistanceMiles!.Value).Should().BeInAscendingOrder();
    }

    [Test]
    public void US_STORE_01_S1_InactiveStoresExcluded()
    {
        // closed-for-good sits next to the origin but is deactivated
        StoreSearchRules.SortByDistance(Stores, Downtown).Stores.Select(s => s.Store.Id).Should().NotContain("closed-for-good");
    }

    [Test]
    public void US_STORE_01_S1_TiesBrokenByName()
    {
        var here = new GeoPoint(47.6, -122.3);
        var result = StoreSearchRules.SortByDistance([Make("zeta", location: here), Make("alpha", location: here), Make("mid", location: here)], here);
        result.Stores.Select(s => s.Store.Id).Should().Equal("alpha", "mid", "zeta");
    }

    [Test]
    public void US_STORE_01_Edge_FarFromStoresIsNoneNearbyAlphabeticalWithDistances()
    {
        var spokane = new GeoPoint(47.6588, -117.426);
        var result = StoreSearchRules.SortByDistance(Stores, spokane);

        result.Outcome.Should().Be(StoreSearchOutcome.NoneNearby);
        result.Stores.Select(s => s.Store.Id).Should().Equal("ballard", "capitol-hill", "elm-street", "pike-place", "tacoma-proctor");
    }

    [Test]
    public void US_STORE_01_Edge_JustInside50MilesIsNearby()
    {
        // 0.7° of latitude ≈ 48 mi
        var origin = new GeoPoint(47.146 - 0.7, -122.475);
        StoreSearchRules.SortByDistance(Stores, origin).Outcome.Should().Be(StoreSearchOutcome.Nearby);
        StoreSearchRules.SortByDistance(Stores, new GeoPoint(47.146 - 0.8, -122.475)).Outcome.Should().Be(StoreSearchOutcome.NoneNearby);
    }

    [Test]
    public void US_STORE_01_S1_NoOriginMeansNoDistances()
    {
        // Without a position the picker lists every store A to Z with no distance (StoreSearchRules.All)
        var all = StoreSearchRules.All(Stores);
        all.Outcome.Should().Be(StoreSearchOutcome.All);
        all.Stores.Should().OnlyContain(s => s.DistanceMiles == null);
    }

    [TestCase(0.04, 0.0, 1)]
    [TestCase(1.25, 1.3, 1)]
    [TestCase(9.94, 9.9, 1)]
    [TestCase(9.96, 10.0, 0)]
    [TestCase(10.6, 11.0, 0)]
    [TestCase(32.8, 33.0, 0)]
    public void US_STORE_01_S1_DistanceShownInTenthsBelow10MilesThenWholeMiles(double miles, double shown, int decimals)
    {
        var (value, places) = StoreSearchRules.DisplayDistance(miles);
        value.Should().BeApproximately(shown, 1e-9);
        places.Should().Be(decimals);
    }
}
