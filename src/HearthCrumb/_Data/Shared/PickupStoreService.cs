using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Data.Shared;

/// <summary>
/// The device's Pickup Store (FCR-03): persisted in IOfflineCache under CacheKey, broadcast
/// after every change as PickupStoreChangedMessage and EntityMessage of PickupStoreSelection.
/// Same in Mock and Api modes. US-STORE-02 (STORE-FR-005, STORE-FR-006).
/// </summary>
public sealed class PickupStoreService(IOfflineCache cache, IStoreService stores, IMessenger messenger, IClock clock) : IPickupStoreService
{
    public const string CacheKey = "pickup-store-selection";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private PickupStoreSelection? _current;
    private bool _loaded;

    public PickupStoreSelection? Current => _current;

    public async ValueTask<Store?> GetPickupStoreAsync(CancellationToken ct)
    {
        await EnsureLoadedAsync(ct);
        if (_current is not { } selection) return null;
        var store = await stores.GetStoreAsync(selection.StoreId, ct);
        return store is { IsActive: true } ? store : null;
    }

    public async ValueTask<PickupStoreRestoreResult> RestoreAsync(CancellationToken ct)
    {
        PickupStoreChangedMessage? cleared = null;
        PickupStoreSelection? removed = null;
        await _gate.WaitAsync(ct);
        try
        {
            _current = (await cache.GetAsync<PickupStoreSelection>(CacheKey, ct))?.Value;
            _loaded = true;
            if (_current is null) return PickupStoreRestoreResult.NoneSaved;

            Store? store;
            try
            {
                store = await stores.GetStoreAsync(_current.StoreId, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return PickupStoreRestoreResult.Restored;
            }

            if (store is { IsActive: true }) return PickupStoreRestoreResult.Restored;

            removed = _current;
            _current = null;
            await cache.RemoveAsync(CacheKey, ct);
            cleared = new PickupStoreChangedMessage(removed.StoreId, null, PickupStoreChangeReason.StoreDeactivated, clock.Now.ToUniversalTime());
        }
        finally
        {
            _gate.Release();
        }

        messenger.Send(cleared);
        messenger.Send(new EntityMessage<PickupStoreSelection>(EntityChange.Deleted, removed));
        return PickupStoreRestoreResult.StoreDeactivated;
    }

    public async ValueTask SetPickupStoreAsync(Store store, CancellationToken ct)
    {
        await EnsureLoadedAsync(ct);
        PickupStoreChangedMessage changed;
        PickupStoreSelection selection;
        await _gate.WaitAsync(ct);
        try
        {
            var check = StoreSelectionRules.Check(store, _current?.StoreId, cartLineCount: 0);
            if (StoreSelectionRules.IsBlocked(check)) throw new StoreNotSelectableException(store.Id, check, store.NotAcceptingOrdersReason);
            if (check == StoreSelectionCheck.AlreadySelected) return;

            var now = clock.Now.ToUniversalTime();
            var previous = _current?.StoreId;
            selection = new PickupStoreSelection(store.Id, now, PickupStoreSelectionSource.Device);
            await cache.SetAsync(CacheKey, selection, ct);
            _current = selection;
            changed = new PickupStoreChangedMessage(previous, store.Id, PickupStoreChangeReason.UserChoice, now);
        }
        finally
        {
            _gate.Release();
        }

        messenger.Send(changed);
        messenger.Send(new EntityMessage<PickupStoreSelection>(EntityChange.Updated, selection));
    }

    /// <summary>Mock only: the device state was wiped. Forgets the in-memory choice and broadcasts the clearing.</summary>
    internal void ForgetLocalSelection()
    {
        var previous = _current;
        _current = null;
        _loaded = true;
        if (previous is null) return;
        messenger.Send(new PickupStoreChangedMessage(previous.StoreId, null, PickupStoreChangeReason.UserChoice, clock.Now.ToUniversalTime()));
        messenger.Send(new EntityMessage<PickupStoreSelection>(EntityChange.Deleted, previous));
    }

    private async ValueTask EnsureLoadedAsync(CancellationToken ct)
    {
        if (_loaded) return;
        await _gate.WaitAsync(ct);
        try
        {
            if (_loaded) return;
            _current = (await cache.GetAsync<PickupStoreSelection>(CacheKey, ct))?.Value;
            _loaded = true;
        }
        finally
        {
            _gate.Release();
        }
    }
}
