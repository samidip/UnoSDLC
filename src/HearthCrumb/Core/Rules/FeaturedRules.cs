using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Picks the "Fresh today" tiles for Home (US-HOME-01): up to 8 featured Menu Items for the Pickup Store with price and
/// Availability, never a Sold Out or Not Offered item (hidden and backfilled, research R-03), or chain-wide tiles without
/// price or availability when no store is chosen. Pure: time comes in as an argument. HOME-FR-001, HOME-FR-002, HOME-FR-003.
/// </summary>
public static class FeaturedRules
{
    /// <summary>Most tiles Home shows. HOME-FR-001.</summary>
    public const int MaxItems = 8;

    /// <summary>A placement is shown only with a valid window and ids; invalid ones are dropped, never thrown (HOME-FR-010).</summary>
    public static bool IsValid(FeaturedPlacement placement) =>
        !string.IsNullOrWhiteSpace(placement.Id)
        && !string.IsNullOrWhiteSpace(placement.MenuItemId)
        && placement.EndsAt > placement.StartsAt;

    /// <summary>Active window: <c>StartsAt ≤ now &lt; EndsAt</c>. HOME-FR-001.</summary>
    public static bool IsActive(FeaturedPlacement placement, DateTimeOffset now) =>
        placement.StartsAt <= now && now < placement.EndsAt; // HOME-FR-001

    /// <summary>
    /// Tiles for a Pickup Store: active, valid placements for the store or chain-wide; ordered by Priority, store-specific
    /// before chain-wide at equal priority, then newest StartsAt; deduped by MenuItemId; items missing from the store menu,
    /// Sold Out or Not Offered are dropped and lower placements backfill; at most <see cref="MaxItems"/>.
    /// </summary>
    /// <param name="menuItems">The store's menu (store prices, D-05).</param>
    /// <param name="availability">Store availability keyed by MenuItemId; a missing row means Available.</param>
    public static IImmutableList<HomeFeaturedItem> SelectForStore(
        IEnumerable<FeaturedPlacement> placements,
        IEnumerable<MenuItem> menuItems,
        IReadOnlyDictionary<string, StoreAvailability>? availability,
        string storeId,
        DateTimeOffset now)
    {
        var items = ToLookup(menuItems);
        var tiles = ImmutableList.CreateBuilder<HomeFeaturedItem>();
        // HOME-FR-001: store-specific and chain-wide placements, best first.
        foreach (var placement in Ordered(placements.Where(p => p.StoreId is null || p.StoreId == storeId), now))
        {
            if (!items.TryGetValue(placement.MenuItemId, out var item)) continue; // not on this store's menu
            var row = availability?.GetValueOrDefault(item.Id);
            var status = AvailabilityRules.Effective(row, now);
            // HOME-FR-002: never present a Sold Out or Not Offered item as orderable; hide it and let the next placement backfill.
            if (status is Availability.SoldOut or Availability.NotOffered) continue;

            var (price, isFrom) = PricingRules.FromPrice(item);
            tiles.Add(new HomeFeaturedItem(
                item.Id,
                item.Name,
                FirstPhoto(item),
                price,
                isFrom,
                status,
                status == Availability.AvailableFrom ? row?.AvailableFrom : null,
                IsChainWide: false,
                Position: tiles.Count));
            if (tiles.Count == MaxItems) break; // HOME-FR-001: up to 8
        }
        return tiles.ToImmutable();
    }

    /// <summary>
    /// Tiles with no Pickup Store: chain-wide placements only (StoreId null), active and valid, ordered and deduped as above,
    /// items missing from the catalog dropped, Price and Availability null; at most <see cref="MaxItems"/>.
    /// </summary>
    public static IImmutableList<HomeFeaturedItem> SelectChainWide(
        IEnumerable<FeaturedPlacement> placements,
        IEnumerable<MenuItem> menuItems,
        DateTimeOffset now)
    {
        var items = ToLookup(menuItems);
        // HOME-FR-003: chain-wide content without price or availability when no store is chosen.
        return Ordered(placements.Where(p => p.StoreId is null), now)
            .Where(p => items.ContainsKey(p.MenuItemId))
            .Take(MaxItems)
            .Select((p, i) =>
            {
                var item = items[p.MenuItemId];
                return new HomeFeaturedItem(item.Id, item.Name, FirstPhoto(item), null, false, null, null, IsChainWide: true, Position: i);
            })
            .ToImmutableList();
    }

    /// <summary>Categories shown instead of an empty featured section (spec edge case "No featured items").</summary>
    public const int TopCategoryCount = 4;

    /// <summary>
    /// Edge case "No featured items": the store's first <see cref="TopCategoryCount"/> visible categories in bakery order
    /// (002's <see cref="MenuCatalogRules.VisibleCategories"/>), so Home never shows an empty section.
    /// </summary>
    public static IImmutableList<Category> TopCategories(StoreMenu menu, IReadOnlyDictionary<string, StoreAvailability>? availability, DateOnly today) =>
        MenuCatalogRules.VisibleCategories(menu, availability, today).Take(TopCategoryCount).ToImmutableList();

    /// <summary>Valid, active placements in display order, one per Menu Item. HOME-FR-001.</summary>
    private static IEnumerable<FeaturedPlacement> Ordered(IEnumerable<FeaturedPlacement> placements, DateTimeOffset now) =>
        placements
            .Where(IsValid)
            .Where(p => IsActive(p, now))
            .OrderBy(p => p.Priority)
            .ThenBy(p => p.StoreId is null ? 1 : 0)     // store-specific first at equal priority
            .ThenByDescending(p => p.StartsAt)
            .ThenBy(p => p.Id, StringComparer.Ordinal)  // deterministic
            .DistinctBy(p => p.MenuItemId);

    private static Dictionary<string, MenuItem> ToLookup(IEnumerable<MenuItem> menuItems)
    {
        var lookup = new Dictionary<string, MenuItem>(StringComparer.Ordinal);
        foreach (var item in menuItems) lookup.TryAdd(item.Id, item);
        return lookup;
    }

    private static Uri? FirstPhoto(MenuItem item) =>
        item.PhotoUrls.Select(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) ? uri : null).FirstOrDefault(u => u is not null);
}
