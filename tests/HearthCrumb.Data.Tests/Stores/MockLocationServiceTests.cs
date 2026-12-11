using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Tests.Stores;

/// <summary>US-STORE-01: the mock device location (IMockControl.SetLocation, MockLocationService) and the near-me scenarios.</summary>
public class MockLocationServiceTests
{
    private static readonly GeoPoint Seattle = new(47.6080, -122.3350);

    private StoresTestHost _host = null!;
    private ILocationService _location = null!;

    [SetUp]
    public void SetUp()
    {
        _host = new StoresTestHost();
        _location = _host.Get<ILocationService>();
    }

    [TearDown]
    public void TearDown() => _host.Dispose();

    [Test]
    public async Task AfterDeviceReset_NoLocation_LikeDesktop()
    {
        _host.Control.SetLocation(LocationPermission.Granted, Seattle);
        await _host.Control.ResetDeviceStateAsync();

        (await _location.CheckPermissionAsync(default)).Should().Be(LocationPermission.Unsupported);
        (await _location.GetCurrentPositionAsync(default)).Should().BeNull();
        _location.LastKnownPosition.Should().BeNull();
    }

    [Test]
    public async Task US_STORE_01_S1_GrantedReturnsThePositionAndRemembersIt()
    {
        _host.Control.SetLocation(LocationPermission.Granted, Seattle);

        (await _location.CheckPermissionAsync(default)).Should().Be(LocationPermission.Granted);
        (await _location.GetCurrentPositionAsync(default)).Should().Be(Seattle);
        _location.LastKnownPosition.Should().Be(Seattle);
    }

    [Test]
    public async Task US_STORE_01_S2_CheckNeverPrompts_RequestIsThePrompt()
    {
        _host.Control.SetLocation(LocationPermission.NotDetermined, Seattle);

        // Checking twice changes nothing: no prompt was answered
        (await _location.CheckPermissionAsync(default)).Should().Be(LocationPermission.NotDetermined);
        (await _location.CheckPermissionAsync(default)).Should().Be(LocationPermission.NotDetermined);
        (await _location.GetCurrentPositionAsync(default)).Should().BeNull();

        (await _location.RequestPermissionAsync(default)).Should().Be(LocationPermission.Granted);
        (await _location.CheckPermissionAsync(default)).Should().Be(LocationPermission.Granted);
        (await _location.GetCurrentPositionAsync(default)).Should().Be(Seattle);
    }

    [Test]
    public async Task US_STORE_01_S3_DeniedAtThePromptIsNotAskedAgainThisSession()
    {
        _host.Control.SetLocation(LocationPermission.NotDetermined, null);

        (await _location.RequestPermissionAsync(default)).Should().Be(LocationPermission.Denied);
        _location.DeniedThisSession.Should().BeTrue();
        (await _location.CheckPermissionAsync(default)).Should().Be(LocationPermission.Denied);

        // Even if the device would now allow it, the session's denial stands (no-op)
        (await _location.RequestPermissionAsync(default)).Should().Be(LocationPermission.Denied);
    }

    [Test]
    public async Task US_STORE_01_S3_DeniedDeviceIsDeniedWithoutAsking()
    {
        _host.Control.SetLocation(LocationPermission.Denied);

        (await _location.CheckPermissionAsync(default)).Should().Be(LocationPermission.Denied);
        (await _location.RequestPermissionAsync(default)).Should().Be(LocationPermission.Denied);
        _location.DeniedThisSession.Should().BeTrue();
        (await _location.GetCurrentPositionAsync(default)).Should().BeNull();
    }

    [Test]
    public async Task SetLocationStartsANewSession()
    {
        _host.Control.SetLocation(LocationPermission.Denied);
        await _location.RequestPermissionAsync(default);

        _host.Control.SetLocation(LocationPermission.Granted, Seattle);
        _location.DeniedThisSession.Should().BeFalse();
        (await _location.CheckPermissionAsync(default)).Should().Be(LocationPermission.Granted);
    }

    [Test]
    public async Task US_STORE_01_Edge_ServicesOffIsReportedAndNeverGivesAPosition()
    {
        _host.Control.SetLocation(LocationPermission.ServicesOff, Seattle);

        (await _location.CheckPermissionAsync(default)).Should().Be(LocationPermission.ServicesOff);
        (await _location.RequestPermissionAsync(default)).Should().Be(LocationPermission.ServicesOff);
        _location.DeniedThisSession.Should().BeFalse();
        (await _location.GetCurrentPositionAsync(default)).Should().BeNull();
    }

    [Test]
    public async Task US_STORE_01_Edge_OfflineKeepsTheLastKnownPosition()
    {
        _host.Control.SetLocation(LocationPermission.Granted, Seattle);
        await _location.GetCurrentPositionAsync(default);

        _host.Control.SetOffline(true);
        _location.LastKnownPosition.Should().Be(Seattle);
    }

    [Test]
    public async Task US_STORE_01_S1_SeattleScenarioListsSeedStoresNearestFirst()
    {
        await _host.Control.ApplyScenarioAsync("store-location-seattle");
        var origin = await _location.GetCurrentPositionAsync(default);
        var catalog = await _host.Get<IStoreService>().GetStoresAsync(default);

        var result = StoreSearchRules.SortByDistance(catalog.Stores, origin!);

        result.Outcome.Should().Be(StoreSearchOutcome.Nearby);
        result.Stores.Select(s => s.Store.Id).Take(2).Should().Equal("elm-street", "pike-place");
        result.Stores[^1].Store.Id.Should().Be("tacoma-proctor");
        result.Stores.Should().HaveCount(12);
    }

    [Test]
    public async Task US_STORE_01_S4_ClosingSoonScenarioFreezesTheSharedScene()
    {
        await _host.Control.ApplyScenarioAsync("store-location-closing-soon");
        var udistrict = await _host.Get<IStoreService>().GetStoreAsync("university-district", default);

        StoreHoursRules.GetStatus(udistrict!, _host.Control.NowOverride!.Value).State.Should().Be(StoreOpenState.ClosingSoon);
    }

    [Test]
    public async Task US_STORE_01_Edge_FarAwayScenarioIsNoneNearby()
    {
        await _host.Control.ApplyScenarioAsync("store-location-far-away");
        var origin = await _location.GetCurrentPositionAsync(default);
        var catalog = await _host.Get<IStoreService>().GetStoresAsync(default);

        StoreSearchRules.SortByDistance(catalog.Stores, origin!).Outcome.Should().Be(StoreSearchOutcome.NoneNearby);
    }

    [Test]
    public async Task US_STORE_01_Edge_OfflineScenarioServesTheCachedCatalogAndLastKnownPosition()
    {
        await _host.Control.ApplyScenarioAsync("store-location-offline");

        var catalog = await _host.Get<IStoreService>().GetStoresAsync(default);
        catalog.IsFromCache.Should().BeTrue();
        catalog.Stores.Should().HaveCount(12);
        _location.LastKnownPosition.Should().Be(Seattle);
    }
}
