using System.Collections.Immutable;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Deterministic menu from Seed/menu.json (US-MENU-01, US-MENU-02). Store menus are the catalog with the store's prices
/// (D-05: <c>pike-place</c> charges +$0.25 on Drinks). Successful reads are cached under <c>menu:{storeId|catalog}</c>;
/// offline returns the cached copy (MENU-FR-017).
/// </summary>
public sealed class MockMenuService(MockControl control, IOfflineCache cache, IClock clock) : IMenuService
{
    private const string Area = "MENU";

    /// <summary>Per-store price overrides: store id → category id → delta (D-05, "price differs by store" edge case).</summary>
    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, decimal>> StorePriceDeltas =
        new Dictionary<string, IReadOnlyDictionary<string, decimal>>
        {
            ["pike-place"] = new Dictionary<string, decimal> { ["drinks"] = 0.25m },
        };

    public async ValueTask<StoreMenu> GetMenuAsync(string? storeId, CancellationToken ct)
    {
        var key = CacheKey(storeId);
        try
        {
            await control.SimulateRequestAsync(Area, ct);
        }
        catch (MockFailureException) when (control.IsOffline)
        {
            // MENU-FR-017: cached menu offline.
            var cached = await cache.GetAsync<StoreMenu>(key, ct);
            if (cached is not null) return cached.Value;
            throw;
        }

        var menu = Build(storeId);
        await cache.SetAsync(key, menu, ct);
        return menu;
    }

    public async ValueTask<MenuItem?> GetMenuItemAsync(string menuItemId, string? storeId, CancellationToken ct)
    {
        var menu = await GetMenuAsync(storeId, ct);
        return menu.MenuItems.FirstOrDefault(i => i.Id == menuItemId);
    }

    public async ValueTask<IImmutableList<MenuItem>> SearchAsync(string query, string? storeId, CancellationToken ct)
    {
        var menu = await GetMenuAsync(storeId, ct);
        return MenuFilterRules.Search(menu.MenuItems, query); // search UI is I6
    }

    public static string CacheKey(string? storeId) => $"menu:{storeId ?? "catalog"}";

    private StoreMenu Build(string? storeId)
    {
        var seed = SeedLoader.Load<StoreMenu>("menu.json");
        var removed = control.RemovedMenuItems;
        IEnumerable<MenuItem> items = seed.MenuItems.Where(i => !removed.Contains(i.Id));
        if (storeId is not null && StorePriceDeltas.TryGetValue(storeId, out var deltas))
        {
            items = items.Select(i => deltas.TryGetValue(i.CategoryId, out var d) ? i with { BasePrice = i.BasePrice + Money.Usd(d) } : i);
        }
        return seed with { StoreId = storeId, MenuItems = items.ToImmutableList(), UpdatedAt = clock.Now };
    }
}
