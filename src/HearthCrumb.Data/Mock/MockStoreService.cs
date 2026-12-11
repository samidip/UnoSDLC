using System.Collections.Immutable;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Seeded store catalog and search (stores.json + places.json, with <see cref="IMockControl"/> overrides).
/// US-STORE-03 (search without location), US-STORE-02 (store lookups for the Pickup Store). STORE-FR-003, STORE-FR-011.
/// </summary>
public sealed class MockStoreService(MockControl control, IOfflineCache cache, IClock clock) : IStoreService
{
    public const string Area = "STORE";

    /// <summary>Offline cache key for the catalog (plan: Storage).</summary>
    public const string CacheKey = "stores";

    public async ValueTask<StoreCatalog> GetStoresAsync(CancellationToken ct)
    {
        // STORE-FR-011: cache-first when offline, with the time it was saved
        var (all, retrievedAt, fromCache) = await LoadAllAsync(ct);
        return new StoreCatalog(all.Where(s => s.IsActive).ToImmutableList(), retrievedAt, fromCache);
    }

    public async ValueTask<Store?> GetStoreAsync(string storeId, CancellationToken ct)
    {
        var (all, _, _) = await LoadAllAsync(ct);
        return all.FirstOrDefault(s => s.Id == storeId);
    }

    public async ValueTask<StoreSearchResult> SearchAsync(string query, CancellationToken ct)
    {
        // STORE-FR-003: place (ZIP/city) → distance from it; else name matches; else all, A to Z
        var (all, _, fromCache) = await LoadAllAsync(ct);
        var trimmed = query.Trim();
        if (fromCache) return StoreSearchRules.MatchLocally(all, trimmed);

        var places = SeedLoader.Load<IReadOnlyDictionary<string, GeoPoint>>("places.json");
        var place = places.FirstOrDefault(p => string.Equals(p.Key, trimmed, StringComparison.OrdinalIgnoreCase)
                                            || string.Equals(p.Key, trimmed.Split(',')[0].Trim(), StringComparison.OrdinalIgnoreCase));
        var origin = place.Key is null ? null : place.Value;
        var nameIds = all.Where(s => s.IsActive && s.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase)).Select(s => s.Id).ToList();

        var result = StoreSearchRules.Merge(all, trimmed, origin, nameIds);
        return place.Key is null ? result : result with { OriginLabel = PlaceLabel(place.Key, all) };
    }

    private async ValueTask<(IImmutableList<Store> All, DateTimeOffset RetrievedAt, bool FromCache)> LoadAllAsync(CancellationToken ct)
    {
        try
        {
            await control.SimulateRequestAsync(Area, ct);
        }
        catch (MockFailureException) when (control.IsOffline)
        {
            var cached = await cache.GetAsync<ImmutableList<Store>>(CacheKey, ct);
            if (cached is null) throw;
            return (cached.Value, cached.LastUpdated, true);
        }

        var all = ApplyOverrides(SeedLoader.Load<IImmutableList<Store>>("stores.json"), control.StoreOverrides);
        await cache.SetAsync(CacheKey, all, ct);
        return (all, clock.Now, false);
    }

    private static ImmutableList<Store> ApplyOverrides(IImmutableList<Store> seed, IReadOnlyDictionary<string, MockStoreOverride> overrides) =>
        seed.Select(s => overrides.TryGetValue(s.Id, out var o)
                ? s with
                {
                    IsAcceptingOrders = o.IsAcceptingOrders ?? s.IsAcceptingOrders,
                    NotAcceptingOrdersReason = o.IsAcceptingOrders is null ? s.NotAcceptingOrdersReason : o.NotAcceptingOrdersReason,
                    IsActive = o.IsActive ?? s.IsActive,
                }
                : s)
            .ToImmutableList();

    /// <summary>"Seattle, WA 98101" for a ZIP (from the stores in it), else the place name as searched.</summary>
    private static string PlaceLabel(string placeKey, IEnumerable<Store> stores)
    {
        if (!StoreSearchRules.IsZip(placeKey)) return placeKey;
        var inZip = stores.FirstOrDefault(s => s.Address.PostalCode == placeKey);
        return inZip is null ? placeKey : $"{inZip.Address.City}, {inZip.Address.Region} {placeKey}";
    }
}
