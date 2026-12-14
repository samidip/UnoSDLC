using HearthCrumb.Models;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Stores (003) members of the mock control (FCR-01): device location, store overrides and the Pickup Store.
/// US-STORE-01 (location), US-STORE-02, US-STORE-03.
/// </summary>
public partial interface IMockControl
{
    /// <summary>
    /// What the mock device reports for location permission (US-STORE-01). After a device reset it is
    /// <see cref="LocationPermission.Unsupported"/> with no position, like Skia Desktop: StorePicker opens in manual search.
    /// </summary>
    LocationPermission LocationPermission { get; }

    /// <summary>The mock device position; null = no fix (and the OS prompt is answered "Don't allow").</summary>
    GeoPoint? DevicePosition { get; }

    /// <summary>
    /// US-STORE-01 / FCR-01: sets the device location state and clears this session's denial.
    /// <see cref="LocationPermission.NotDetermined"/> with a position = the OS prompt will be allowed;
    /// <see cref="LocationPermission.NotDetermined"/> without one = the OS prompt will be denied.
    /// </summary>
    void SetLocation(LocationPermission permission, GeoPoint? position = null);

    /// <summary>Per-store overrides applied on top of stores.json, keyed by <c>Store.Id</c>.</summary>
    IReadOnlyDictionary<string, MockStoreOverride> StoreOverrides { get; }

    /// <summary>US-STORE-02 S4 / STORE-FR-006: a store stops (or resumes) taking app orders, with a reason.</summary>
    void SetStoreAcceptingOrders(string storeId, bool accepting, string? reason = null);

    /// <summary>Deactivates or reactivates a store (edge case: the saved Pickup Store is deactivated).</summary>
    void SetStoreActive(string storeId, bool active);

    /// <summary>Sets the Pickup Store through <c>IPickupStoreService</c> (persisted and broadcast like a real choice).</summary>
    ValueTask SetPickupStoreAsync(string storeId, CancellationToken ct = default);
}

/// <summary>A mock override for one store. Null fields keep the seed value.</summary>
public sealed record MockStoreOverride(bool? IsAcceptingOrders = null, string? NotAcceptingOrdersReason = null, bool? IsActive = null);
