using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Data.Shared;
using HearthCrumb.Models;
using HearthCrumb.Services;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Data.Tests.Stores;

/// <summary>US-STORE-02: choose my Pickup Store (STORE-FR-005, STORE-FR-006) and the cross-spec messages.</summary>
public class PickupStoreServiceTests
{
    private StoresTestHost _host = null!;
    private readonly List<object> _messages = [];

    [SetUp]
    public void SetUp()
    {
        _messages.Clear();
        _host = new StoresTestHost();
        Listen(_host);
    }

    [TearDown]
    public void TearDown()
    {
        _host.Get<IMessenger>().UnregisterAll(this);
        _host.Dispose();
    }

    private void Listen(StoresTestHost host)
    {
        var messenger = host.Get<IMessenger>();
        messenger.UnregisterAll(this);
        messenger.Register<PickupStoreServiceTests, PickupStoreChangedMessage>(this, (r, m) => r._messages.Add(m));
        messenger.Register<PickupStoreServiceTests, EntityMessage<PickupStoreSelection>>(this, (r, m) => r._messages.Add(m));
    }

    private async Task<Store> StoreAsync(string id) => (await _host.Get<IStoreService>().GetStoreAsync(id, default))!;

    [Test]
    public async Task US_STORE_02_S1_OrderFromHereSetsPickupStoreAndPublishesOnce()
    {
        var service = _host.Get<IPickupStoreService>();
        await service.SetPickupStoreAsync(await StoreAsync("elm-street"), default);

        service.Current!.StoreId.Should().Be("elm-street");
        service.Current.Source.Should().Be(PickupStoreSelectionSource.Device);
        (await service.GetPickupStoreAsync(default))!.Name.Should().Be("Elm Street");
        _host.Cache.Contains(PickupStoreService.CacheKey).Should().BeTrue("the choice is persisted before it is broadcast");

        _messages.OfType<PickupStoreChangedMessage>().Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { PreviousStoreId = (string?)null, NewStoreId = "elm-street", Reason = PickupStoreChangeReason.UserChoice });
        _messages.OfType<EntityMessage<PickupStoreSelection>>().Should().ContainSingle()
            .Which.Change.Should().Be(EntityChange.Updated);
    }

    [Test]
    public async Task US_STORE_02_S1_ChoosingTheSameStoreAgainPublishesNothing()
    {
        var service = _host.Get<IPickupStoreService>();
        await service.SetPickupStoreAsync(await StoreAsync("elm-street"), default);
        _messages.Clear();
        await service.SetPickupStoreAsync(await StoreAsync("elm-street"), default);
        _messages.Should().BeEmpty();
    }

    [Test]
    public async Task US_STORE_02_S2_SelectionPersistsAcrossRestart()
    {
        await _host.Get<IPickupStoreService>().SetPickupStoreAsync(await StoreAsync("elm-street"), default);

        using var restarted = new StoresTestHost(_host.Cache);
        var service = restarted.Get<IPickupStoreService>();
        (await service.RestoreAsync(default)).Should().Be(PickupStoreRestoreResult.Restored);
        service.Current!.StoreId.Should().Be("elm-street");
        (await service.GetPickupStoreAsync(default))!.Id.Should().Be("elm-street");
    }

    [Test]
    public async Task US_STORE_02_S2_FreshInstallHasNoneSaved()
    {
        var service = _host.Get<IPickupStoreService>();
        (await service.RestoreAsync(default)).Should().Be(PickupStoreRestoreResult.NoneSaved);
        service.Current.Should().BeNull();
        (await service.GetPickupStoreAsync(default)).Should().BeNull();
    }

    [Test]
    public async Task US_STORE_02_S3_SwitchPublishesPreviousStoreForCartRevalidation()
    {
        var service = _host.Get<IPickupStoreService>();
        await service.SetPickupStoreAsync(await StoreAsync("elm-street"), default);
        await service.SetPickupStoreAsync(await StoreAsync("pike-place"), default);

        _messages.OfType<PickupStoreChangedMessage>().Last()
            .Should().BeEquivalentTo(new { PreviousStoreId = "elm-street", NewStoreId = "pike-place" });
    }

    [Test]
    public async Task US_STORE_02_S4_NotAcceptingStoreCannotBeSelected()
    {
        var service = _host.Get<IPickupStoreService>();
        var act = () => service.SetPickupStoreAsync(StoreAsync("queen-anne").Result, default).AsTask();
        (await act.Should().ThrowAsync<StoreNotSelectableException>()).Which.Reason.Should().Be(StoreSelectionCheck.NotAcceptingOrders);
        service.Current.Should().BeNull();
        _messages.Should().BeEmpty();
    }

    [Test]
    public async Task US_STORE_02_Edge_DeactivatedStoreIsClearedAtRestore()
    {
        await _host.Get<IPickupStoreService>().SetPickupStoreAsync(await StoreAsync("elm-street"), default);

        using var restarted = new StoresTestHost(_host.Cache);
        Listen(restarted);
        _messages.Clear();
        restarted.Control.SetStoreActive("elm-street", false);
        var service = restarted.Get<IPickupStoreService>();

        (await service.RestoreAsync(default)).Should().Be(PickupStoreRestoreResult.StoreDeactivated);
        service.Current.Should().BeNull();
        _messages.OfType<PickupStoreChangedMessage>().Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { PreviousStoreId = "elm-street", NewStoreId = (string?)null, Reason = PickupStoreChangeReason.StoreDeactivated });
        _messages.OfType<EntityMessage<PickupStoreSelection>>().Single().Change.Should().Be(EntityChange.Deleted);
        restarted.Get<IMessenger>().UnregisterAll(this);
    }

    [Test]
    public async Task MockScenario_SetsTheSharedScenarioPickupStore()
    {
        await _host.Control.ApplyScenarioAsync("store-pickup-elm-street");
        _host.Get<IPickupStoreService>().Current!.StoreId.Should().Be("elm-street");

        await _host.Control.ResetDeviceStateAsync();
        _host.Get<IPickupStoreService>().Current.Should().BeNull();
    }
}
