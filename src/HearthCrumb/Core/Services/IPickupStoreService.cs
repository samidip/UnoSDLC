using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>
/// Gets and sets the current Pickup Store and broadcasts the change (<see cref="PickupStoreChangedMessage"/> and
/// <c>EntityMessage&lt;PickupStoreSelection&gt;</c>). Owned by specs/003-stores (data-model.md, F013).
/// </summary>
public partial interface IPickupStoreService
{
    /// <summary>The current selection, or null when none.</summary>
    PickupStoreSelection? Current { get; }

    ValueTask<Store?> GetPickupStoreAsync(CancellationToken ct);

    /// <summary>Restores the persisted selection at startup: Restored, NoneSaved, or StoreDeactivated.</summary>
    ValueTask<PickupStoreRestoreResult> RestoreAsync(CancellationToken ct);

    /// <summary>Selects and persists the Pickup Store (STORE-FR-005). Throws <see cref="StoreNotSelectableException"/> (STORE-FR-006).</summary>
    ValueTask SetPickupStoreAsync(Store store, CancellationToken ct);
}
