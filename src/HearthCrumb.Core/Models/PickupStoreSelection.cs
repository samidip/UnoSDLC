namespace HearthCrumb.Models;

/// <summary>
/// The customer's chosen Pickup Store. Owned by <c>IPickupStoreService</c>; persisted to <c>IOfflineCache</c> key
/// <c>pickup-store-selection</c>. STORE-FR-005.
/// </summary>
/// <param name="StoreId">References <see cref="Store.Id"/>.</param>
/// <param name="SelectedAt">UTC; last-write-wins sync (research R9).</param>
public sealed record PickupStoreSelection(string StoreId, DateTimeOffset SelectedAt, PickupStoreSelectionSource Source);

/// <summary>Where a <see cref="PickupStoreSelection"/> came from.</summary>
public enum PickupStoreSelectionSource
{
    Device,
    /// <summary>Restored from the Member's Profile (006).</summary>
    Account,
}

/// <summary>Why the Pickup Store changed.</summary>
public enum PickupStoreChangeReason
{
    UserChoice,
    AccountSync,
    StoreDeactivated,
}

/// <summary>Outcome of <c>IPickupStoreService.RestoreAsync</c>.</summary>
public enum PickupStoreRestoreResult
{
    Restored,
    NoneSaved,
    StoreDeactivated,
}

/// <summary>
/// Cross-spec message, published through <c>IMessenger</c> (default channel) after the selection is persisted.
/// Consumers: 004 Cart revalidates (STORE-FR-007), 002 Menu and 001 Home reload, StoreChip updates.
/// </summary>
/// <param name="PreviousStoreId">Null on first selection.</param>
/// <param name="NewStoreId">Null when cleared (<see cref="PickupStoreChangeReason.StoreDeactivated"/>).</param>
/// <param name="ChangedAt">UTC, from <c>IClock</c>.</param>
public sealed record PickupStoreChangedMessage(
    string? PreviousStoreId,
    string? NewStoreId,
    PickupStoreChangeReason Reason,
    DateTimeOffset ChangedAt);

/// <summary>Thrown by <c>IPickupStoreService.SetPickupStoreAsync</c> when a store cannot be selected. STORE-FR-006.</summary>
public sealed class StoreNotSelectableException(string storeId, StoreSelectionCheck reason, string? message = null)
    : InvalidOperationException(message ?? $"Store '{storeId}' cannot be selected: {reason}.")
{
    public string StoreId { get; } = storeId;

    public StoreSelectionCheck Reason { get; } = reason;
}
