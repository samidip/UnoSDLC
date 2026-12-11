using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Pickup Slot generation and evaluation, and the ASAP estimate. US-ORDER-01 (ASAP), US-ORDER-03 (slots, I5).
/// ORDER-FR-001, ORDER-FR-010, D-04. <c>GenerateSlots</c> and <see cref="Evaluate"/> land with US-ORDER-03 (WI-ORDER-03, I5).
/// </summary>
public static partial class PickupSlotRules
{
    /// <summary>D-04.</summary>
    public static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(15);

    /// <summary>Scheduling horizon. D-04.</summary>
    public static readonly TimeSpan HorizonLength = TimeSpan.FromDays(7);

    /// <summary>Sets IsSelectable and UnavailableReason. ORDER-FR-010. US-ORDER-03 (I5).</summary>
    public static PickupSlot Evaluate(PickupSlot slot, DateTimeOffset now, IEnumerable<DateTimeOffset> cartAvailableFrom) => throw new NotImplementedException();

    /// <summary>Last schedulable instant (now + 7 days). D-04.</summary>
    public static DateTimeOffset Horizon(DateTimeOffset now) => now + HorizonLength; // D-04

    /// <summary>Earliest ASAP estimate: now + prep minutes, rounded up to the whole minute. D-04.</summary>
    public static DateTimeOffset EarliestAsap(DateTimeOffset now, int prepMinutes)
    {
        // D-04
        var ready = now.AddMinutes(Math.Max(0, prepMinutes));
        var remainder = ready.Ticks % TimeSpan.TicksPerMinute;
        return remainder == 0 ? ready : ready.AddTicks(TimeSpan.TicksPerMinute - remainder);
    }

    /// <summary>
    /// Whether the store can take an ASAP order now: active, accepting orders, open now and at the estimate
    /// (uses <see cref="StoreHoursRules.IsOpenAt"/>, SC-STORE-003). ORDER-FR-001.
    /// </summary>
    public static AsapAvailability CheckAsap(Store store, DateTimeOffset now)
    {
        // ORDER-FR-001: store acceptance before payment
        if (!store.IsActive || !store.IsAcceptingOrders) return AsapAvailability.NotAccepting;
        var estimate = EarliestAsap(now, store.AsapEstimateMinutes);
        return StoreHoursRules.IsOpenAt(store, now) && StoreHoursRules.IsOpenAt(store, estimate)
            ? AsapAvailability.Available
            : AsapAvailability.Closed;
    }
}

/// <summary>Result of <see cref="PickupSlotRules.CheckAsap"/>. ORDER-FR-001.</summary>
public enum AsapAvailability
{
    Available,
    NotAccepting,
    Closed,
}
