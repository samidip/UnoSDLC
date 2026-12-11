using HearthCrumb.Data.Shared;
using HearthCrumb.Models;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Mock;

/// <summary>Stores (003) members of the mock control (FCR-01). US-STORE-01 (location), US-STORE-02, US-STORE-03.</summary>
public sealed partial class MockControl
{
    public LocationPermission LocationPermission { get; private set; } = LocationPermission.Unsupported;

    public GeoPoint? DevicePosition { get; private set; }

    public void SetLocation(LocationPermission permission, GeoPoint? position = null)
    {
        Update(() =>
        {
            LocationPermission = permission;
            DevicePosition = position;
        });
        // A new device state starts a new "session" for the denial rule (US-STORE-01 S3)
        services.GetService<MockLocationService>()?.ResetSession();
    }

    private readonly Dictionary<string, MockStoreOverride> _storeOverrides = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, MockStoreOverride> StoreOverrides
    {
        get
        {
            lock (_gate)
            {
                return new Dictionary<string, MockStoreOverride>(_storeOverrides);
            }
        }
    }

    public void SetStoreAcceptingOrders(string storeId, bool accepting, string? reason = null) =>
        Update(() => _storeOverrides[storeId] = Override(storeId) with
        {
            IsAcceptingOrders = accepting,
            NotAcceptingOrdersReason = accepting ? null : reason ?? "Not taking app orders right now",
        });

    public void SetStoreActive(string storeId, bool active) =>
        Update(() => _storeOverrides[storeId] = Override(storeId) with { IsActive = active });

    /// <summary>
    /// US-STORE-01 offline edge case: location allowed at <paramref name="position"/>, the catalog cached and a last known
    /// position taken while online, then the device goes offline.
    /// </summary>
    internal async ValueTask GoOfflineAfterNearMeAsync(GeoPoint position, CancellationToken ct)
    {
        SetLocation(LocationPermission.Granted, position);
        await services.GetRequiredService<IStoreService>().GetStoresAsync(ct);
        await services.GetRequiredService<MockLocationService>().GetCurrentPositionAsync(ct);
        SetOffline(true);
    }

    public async ValueTask SetPickupStoreAsync(string storeId, CancellationToken ct = default)
    {
        var store = await services.GetRequiredService<IStoreService>().GetStoreAsync(storeId, ct)
            ?? throw new ArgumentException($"Unknown store '{storeId}'", nameof(storeId));
        await services.GetRequiredService<IPickupStoreService>().SetPickupStoreAsync(store, ct);
    }

    private MockStoreOverride Override(string storeId) =>
        _storeOverrides.TryGetValue(storeId, out var current) ? current : new MockStoreOverride();

    partial void ResetStores()
    {
        _storeOverrides.Clear();
        LocationPermission = LocationPermission.Unsupported;
        DevicePosition = null;
        services.GetService<MockLocationService>()?.ResetSession();
        // ResetDeviceStateAsync has just cleared the offline cache: forget the in-memory Pickup Store too.
        services.GetService<PickupStoreService>()?.ForgetLocalSelection();
    }
}
