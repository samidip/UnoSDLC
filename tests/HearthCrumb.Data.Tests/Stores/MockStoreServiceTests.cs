using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Tests.Stores;

/// <summary>US-STORE-03: the seeded catalog and search without location (STORE-FR-003, STORE-FR-011).</summary>
public class MockStoreServiceTests
{
    private StoresTestHost _host = null!;
    private IStoreService _stores = null!;

    [SetUp]
    public void SetUp()
    {
        _host = new StoresTestHost();
        _stores = _host.Get<IStoreService>();
    }

    [TearDown]
    public void TearDown() => _host.Dispose();

    [Test]
    public async Task Catalog_Has12ActiveStores_AndExcludesDeactivated()
    {
        (await _stores.GetStoresAsync(default)).Stores.Should().HaveCount(12);

        _host.Control.SetStoreActive("fremont", false);
        var catalog = await _stores.GetStoresAsync(default);
        catalog.Stores.Should().HaveCount(11).And.NotContain(s => s.Id == "fremont");
        (await _stores.GetStoreAsync("fremont", default))!.IsActive.Should().BeFalse();
    }

    [Test]
    public async Task US_STORE_03_S1_ZipSearchListsStoresByDistanceFromPlace()
    {
        var result = await _stores.SearchAsync("98101", default);
        result.Outcome.Should().Be(StoreSearchOutcome.PlaceMatches);
        result.OriginLabel.Should().Be("Seattle, WA 98101");
        result.Stores[0].Store.Id.Should().Be("elm-street");
        result.Stores.Select(s => s.DistanceMiles).Should().BeInAscendingOrder();
        result.Stores.Should().HaveCount(12);
    }

    [Test]
    public async Task US_STORE_03_S1_CitySearchIsCaseInsensitive()
    {
        var result = await _stores.SearchAsync("bellevue", default);
        result.Outcome.Should().Be(StoreSearchOutcome.PlaceMatches);
        result.Stores[0].Store.Id.Should().Be("bellevue");
    }

    [Test]
    public async Task US_STORE_03_S1_NameSearchListsNameMatchFirst()
    {
        var result = await _stores.SearchAsync("Ballard", default);
        result.Outcome.Should().Be(StoreSearchOutcome.NameMatches);
        result.Stores[0].Store.Id.Should().Be("ballard");
    }

    [Test]
    public async Task US_STORE_03_S2_NoMatchesListsAllAlphabeticallyWithNote()
    {
        var result = await _stores.SearchAsync("zzzz", default);
        result.Outcome.Should().Be(StoreSearchOutcome.NoMatches);
        result.Query.Should().Be("zzzz");
        result.Stores.Should().HaveCount(12);
        result.Stores.Select(s => s.Store.Name).Should().BeInAscendingOrder(StringComparer.CurrentCultureIgnoreCase);
    }

    [Test]
    public async Task US_STORE_03_S2_FarPlaceIsNoneNearby()
    {
        var result = await _stores.SearchAsync("99201", default);
        result.Outcome.Should().Be(StoreSearchOutcome.NoneNearby);
        result.Stores.Should().HaveCount(12);
    }

    [Test]
    public async Task US_STORE_03_S3_SeeAllStoresListsEveryStore()
    {
        var catalog = await _stores.GetStoresAsync(default);
        Rules.StoreSearchRules.All(catalog.Stores).Stores.Should().HaveCount(12);
    }

    [Test]
    public async Task Offline_ReturnsCachedCatalogWithLastUpdated_AndMatchesLocally()
    {
        await _stores.GetStoresAsync(default);
        _host.Control.SetOffline(true);

        var catalog = await _stores.GetStoresAsync(default);
        catalog.IsFromCache.Should().BeTrue();
        catalog.Stores.Should().HaveCount(12);

        var result = await _stores.SearchAsync("98107", default);
        result.Stores.Select(s => s.Store.Id).Should().Equal("ballard");
    }

    [Test]
    public async Task FailNextRequest_SurfacesAnError_ThenRecovers()
    {
        _host.Control.FailNextRequest(MockStoreService.Area);
        await _stores.Invoking(s => s.GetStoresAsync(default).AsTask()).Should().ThrowAsync<MockFailureException>();
        (await _stores.GetStoresAsync(default)).Stores.Should().HaveCount(12);
    }

    [Test]
    public async Task SetStoreAcceptingOrders_IsReflected()
    {
        (await _stores.GetStoreAsync("queen-anne", default))!.IsAcceptingOrders.Should().BeFalse();
        _host.Control.SetStoreAcceptingOrders("pike-place", false, "Closed for an event");
        var pike = await _stores.GetStoreAsync("pike-place", default);
        pike!.IsAcceptingOrders.Should().BeFalse();
        pike.NotAcceptingOrdersReason.Should().Be("Closed for an event");
    }
}
