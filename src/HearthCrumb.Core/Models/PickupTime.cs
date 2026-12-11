namespace HearthCrumb.Models;

/// <summary>ASAP or a Scheduled pickup slot (glossary: Pickup Time, D-04).</summary>
public enum PickupTimeKind
{
    Asap,
    Scheduled,
}

/// <summary>When the order will be ready (glossary: Pickup Time). D-04.</summary>
/// <param name="SlotStart">Required iff <see cref="PickupTimeKind.Scheduled"/>.</param>
/// <param name="EstimatedAt">ASAP estimate or slot start.</param>
public sealed record PickupTime(PickupTimeKind Kind, DateTimeOffset? SlotStart, DateTimeOffset EstimatedAt)
{
    public static PickupTime Asap(DateTimeOffset estimate) => new(PickupTimeKind.Asap, null, estimate);

    public static PickupTime Scheduled(PickupSlot slot) => new(PickupTimeKind.Scheduled, slot.Start, slot.Start);
}
