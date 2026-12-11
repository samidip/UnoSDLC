using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Stores.TestStores;

namespace HearthCrumb.Core.Tests.Stores;

/// <summary>US-STORE-03: find a store without sharing location (STORE-FR-003). Distance per STORE-FR-001.</summary>
public class StoreSearchRulesTests
{
    private static readonly GeoPoint Downtown = new(47.6101, -122.336);
    private static readonly GeoPoint Spokane = new(47.66, -117.429);

    private static readonly Store[] Stores =
    [
        Make("elm-street", location: new GeoPoint(47.6097, -122.337)),
        Make("pike-place", location: new GeoPoint(47.6094, -122.3417)),
        Make("ballard", location: new GeoPoint(47.668, -122.384), zip: "98107"),
        Make("bellevue", location: new GeoPoint(47.616, -122.20), city: "Bellevue", zip: "98004"),
        Make("tacoma-proctor", location: new GeoPoint(47.268, -122.48), city: "Tacoma", zip: "98407"),
        Make("closed-for-good", active: false, location: new GeoPoint(47.6101, -122.336)),
    ];

    [Test]
    public void DistanceMiles_ZeroSymmetricAndKnown()
    {
        StoreSearchRules.DistanceMiles(Downtown, Downtown).Should().Be(0);
        var seattle = new GeoPoint(47.6062, -122.3321);
        var tacoma = new GeoPoint(47.2529, -122.4443);
        StoreSearchRules.DistanceMiles(seattle, tacoma).Should().BeApproximately(25, 0.5);
        StoreSearchRules.DistanceMiles(seattle, tacoma).Should().Be(StoreSearchRules.DistanceMiles(tacoma, seattle));
        StoreSearchRules.DistanceMiles(new GeoPoint(0, 0), new GeoPoint(0, 180)).Should().BeApproximately(Math.PI * StoreSearchRules.EarthRadiusMiles, 0.01);
    }

    [Test]
    public void US_STORE_03_S1_ZipSearchListsStoresByDistanceFromPlace()
    {
        var result = StoreSearchRules.Merge(Stores, "98101", Downtown, []);
        result.Outcome.Should().Be(StoreSearchOutcome.PlaceMatches);
        result.Query.Should().Be("98101");
        result.Stores.Select(s => s.Store.Id).Should().Equal("elm-street", "pike-place", "ballard", "bellevue", "tacoma-proctor");
        result.Stores.Should().OnlyContain(s => s.DistanceMiles != null);
        result.Stores.Select(s => s.DistanceMiles).Should().BeInAscendingOrder();
    }

    [Test]
    public void US_STORE_03_S1_NameSearchListsNameMatchFirst()
    {
        var result = StoreSearchRules.Merge(Stores, "ba", null, ["ballard", "elm-street"]);
        result.Outcome.Should().Be(StoreSearchOutcome.NameMatches);
        result.Stores.Select(s => s.Store.Id).Should().Equal("ballard", "elm-street"); // prefix match ranks first
    }

    [Test]
    public void US_STORE_03_S1_InactiveStoresNeverListed()
    {
        StoreSearchRules.Merge(Stores, "closed", null, ["closed-for-good"]).Stores.Should().NotContain(s => s.Store.Id == "closed-for-good");
        StoreSearchRules.SortByDistance(Stores, Downtown).Stores.Should().NotContain(s => s.Store.Id == "closed-for-good");
    }

    [Test]
    public void US_STORE_03_S2_NoMatchesListsAllAlphabeticallyWithNote()
    {
        var result = StoreSearchRules.Merge(Stores, "zzzz", null, []);
        result.Outcome.Should().Be(StoreSearchOutcome.NoMatches);
        result.Query.Should().Be("zzzz");
        result.Stores.Select(s => s.Store.Name).Should().BeInAscendingOrder().And.HaveCount(5);
    }

    [Test]
    public void US_STORE_03_S2_PlaceBeyond50MilesIsNoneNearbyAlphabetical()
    {
        var result = StoreSearchRules.Merge(Stores, "Spokane", Spokane, []);
        result.Outcome.Should().Be(StoreSearchOutcome.NoneNearby);
        result.Stores.Select(s => s.Store.Name).Should().BeInAscendingOrder();
    }

    [Test]
    public void US_STORE_03_S3_SeeAllStoresListsEveryStore()
    {
        var result = StoreSearchRules.All(Stores);
        result.Outcome.Should().Be(StoreSearchOutcome.All);
        result.Stores.Should().HaveCount(5);
        result.Stores.Select(s => s.Store.Name).Should().BeInAscendingOrder();
    }

    [Test]
    public void US_STORE_03_S1_OfflineMatchesNameCityOrZipCaseInsensitive()
    {
        StoreSearchRules.MatchLocally(Stores, "BELLEVUE").Stores.Select(s => s.Store.Id).Should().Equal("bellevue");
        StoreSearchRules.MatchLocally(Stores, "98107").Stores.Select(s => s.Store.Id).Should().Equal("ballard");
        StoreSearchRules.MatchLocally(Stores, "tacoma").Stores.Select(s => s.Store.Id).Should().Equal("tacoma-proctor");
        StoreSearchRules.MatchLocally(Stores, "nowhere").Outcome.Should().Be(StoreSearchOutcome.NoMatches);
    }

    [Test]
    public void SortByDistance_TiesBrokenByName()
    {
        var here = new GeoPoint(47.6, -122.3);
        var result = StoreSearchRules.SortByDistance([Make("b-store", location: here), Make("a-store", location: here)], here);
        result.Outcome.Should().Be(StoreSearchOutcome.Nearby);
        result.Stores.Select(s => s.Store.Id).Should().Equal("a-store", "b-store");
    }
}
