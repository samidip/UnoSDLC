namespace HearthCrumb.Models;

/// <summary>
/// A 15-minute window during store hours with limited order capacity (glossary: Pickup Slot). D-04, ORDER-FR-010.
/// </summary>
/// <param name="Start">Aligned to :00/:15/:30/:45.</param>
/// <param name="End"><c>Start + 15 min</c>.</param>
/// <param name="Remaining"><c>0 ≤ Remaining ≤ Capacity</c>.</param>
/// <param name="IsSelectable">Computed by <c>PickupSlotRules.Evaluate</c>. ORDER-FR-010.</param>
/// <param name="UnavailableReason"><see cref="SlotUnavailableReason.None"/> iff selectable (US-ORDER-03 S2).</param>
public sealed record PickupSlot(
    string StoreId,
    DateTimeOffset Start,
    DateTimeOffset End,
    int Capacity,
    int Remaining,
    bool IsSelectable = true,
    SlotUnavailableReason UnavailableReason = SlotUnavailableReason.None);

/// <summary>Why a slot cannot be selected (US-ORDER-03 S2/S3).</summary>
public enum SlotUnavailableReason
{
    None,
    Full,
    Past,
    OutsideHours,
    BeforeItemAvailable,
    BeyondHorizon,
}
