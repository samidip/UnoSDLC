using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Availability evaluation (US-MENU-01 card tags, US-MENU-02 detail add gating).
/// MENU-FR-009, MENU-FR-010, MENU-FR-011, MENU-FR-012. Implemented by 002; used by 004.
/// </summary>
public static partial class AvailabilityRules
{
    /// <summary>Poll interval while visible. MENU-FR-010.</summary>
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(30);

    /// <summary>Maximum staleness. MENU-FR-010.</summary>
    public static readonly TimeSpan MaxStaleness = TimeSpan.FromSeconds(60);

    /// <summary>No row = Available; AvailableFrom(t) with now ≥ t = Available. MENU-FR-010.</summary>
    public static Availability Effective(StoreAvailability? availability, DateTimeOffset now)
    {
        // MENU-FR-010: correct between polls; a missing row means Available.
        if (availability is null) return Availability.Available;
        if (availability.Status == Availability.AvailableFrom && (availability.AvailableFrom is null || now >= availability.AvailableFrom))
            return Availability.Available;
        return availability.Status;
    }

    /// <summary>NotOffered is hidden. MENU-FR-009.</summary>
    public static bool IsVisible(StoreAvailability? availability, DateTimeOffset now) =>
        Effective(availability, now) != Availability.NotOffered; // MENU-FR-009

    /// <summary>
    /// Available/LowStock → Allowed; SoldOut; NotOffered; ASAP (<paramref name="scheduledPickup"/> null) or scheduled
    /// before t → RequiresScheduledPickup(t). MENU-FR-011, MENU-FR-012.
    /// </summary>
    public static AddDecision EvaluateAdd(StoreAvailability? availability, DateTimeOffset? scheduledPickup, DateTimeOffset now)
    {
        return Effective(availability, now) switch
        {
            Availability.SoldOut => new AddDecision.SoldOut(),       // MENU-FR-011
            Availability.NotOffered => new AddDecision.NotOffered(), // MENU-FR-009
            Availability.AvailableFrom when scheduledPickup is { } pickup && pickup >= availability!.AvailableFrom!.Value => new AddDecision.Allowed(),
            Availability.AvailableFrom => new AddDecision.RequiresScheduledPickup(availability!.AvailableFrom!.Value), // MENU-FR-012
            _ => new AddDecision.Allowed(),
        };
    }

    /// <summary>
    /// First Available/LowStock item in the same category sharing most Dietary Tags, else null. Availability keyed by
    /// MenuItemId. MENU-FR-011.
    /// </summary>
    public static MenuItem? SuggestAlternative(MenuItem soldOut, StoreMenu menu, IReadOnlyDictionary<string, StoreAvailability> availability)
    {
        // MENU-FR-011: same category, orderable now (a missing row = Available; AvailableFrom is not "now").
        return menu.MenuItems
            .Where(i => i.CategoryId == soldOut.CategoryId && i.Id != soldOut.Id)
            .Where(i => !availability.TryGetValue(i.Id, out var a) || a.Status is Availability.Available or Availability.LowStock)
            .OrderByDescending(i => i.DietaryTags.Intersect(soldOut.DietaryTags).Count)
            .ThenBy(i => i.SortOrder)
            .ThenBy(i => i.Id, StringComparer.Ordinal)
            .FirstOrDefault();
    }
}
