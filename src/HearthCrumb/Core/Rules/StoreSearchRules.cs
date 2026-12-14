using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Store distance, sorting and search merging. STORE-FR-001, STORE-FR-003, STORE-FR-011.
/// US-STORE-01 (near me: <see cref="SortByDistance"/>, <see cref="DisplayDistance"/>) and US-STORE-03 (manual search).
/// </summary>
public static partial class StoreSearchRules
{
    /// <summary>Radius used by <see cref="DistanceMiles"/> (haversine). STORE-FR-001.</summary>
    public const double EarthRadiusMiles = 3958.8;

    /// <summary>Beyond this minimum distance the outcome is <see cref="StoreSearchOutcome.NoneNearby"/> (edge case).</summary>
    public const double NearbyLimitMiles = 50;

    /// <summary>Haversine distance. STORE-FR-001.</summary>
    public static double DistanceMiles(GeoPoint a, GeoPoint b)
    {
        // STORE-FR-001
        static double Rad(double deg) => deg * Math.PI / 180d;
        var dLat = Rad(b.Latitude - a.Latitude);
        var dLon = Rad(b.Longitude - a.Longitude);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(Rad(a.Latitude)) * Math.Cos(Rad(b.Latitude)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * EarthRadiusMiles * Math.Asin(Math.Min(1d, Math.Sqrt(h)));
    }

    /// <summary>Active stores, ascending distance, ties by name; NoneNearby + alphabetical when min &gt; 50 mi. STORE-FR-001.</summary>
    public static StoreSearchResult SortByDistance(IEnumerable<Store> stores, GeoPoint origin)
    {
        // STORE-FR-001
        var withDistance = Active(stores).Select(s => new StoreWithDistance(s, DistanceMiles(origin, s.Location))).ToList();
        if (withDistance.Count == 0 || withDistance.Min(s => s.DistanceMiles!.Value) > NearbyLimitMiles)
        {
            // Edge case: far from every store → "No stores nearby" with the full list, A to Z
            return new StoreSearchResult(null, origin, null, StoreSearchOutcome.NoneNearby, ByName(withDistance).ToImmutableList());
        }

        var sorted = withDistance.OrderBy(s => s.DistanceMiles).ThenBy(s => s.Store.Name, StringComparer.CurrentCultureIgnoreCase);
        return new StoreSearchResult(null, origin, null, StoreSearchOutcome.Nearby, sorted.ToImmutableList());
    }

    /// <summary>Place → distance sort; else name matches (prefix rank, then name); else NoMatches + all. STORE-FR-003.</summary>
    public static StoreSearchResult Merge(IEnumerable<Store> stores, string query, GeoPoint? origin, IReadOnlyCollection<string> nameMatchIds)
    {
        // STORE-FR-003: a searched place sorts by distance from it, like the near-me list (US-STORE-03 S1)
        var list = stores as IReadOnlyCollection<Store> ?? stores.ToList();
        var trimmed = query.Trim();
        if (origin is not null)
        {
            var byDistance = SortByDistance(list, origin);
            var outcome = byDistance.Outcome == StoreSearchOutcome.Nearby ? StoreSearchOutcome.PlaceMatches : byDistance.Outcome;
            return byDistance with { Query = trimmed, Outcome = outcome };
        }

        var ids = nameMatchIds.ToHashSet(StringComparer.Ordinal);
        var named = Active(list).Where(s => ids.Contains(s.Id)).ToList();
        if (named.Count > 0)
        {
            var ranked = named
                .OrderBy(s => s.Name.StartsWith(trimmed, StringComparison.CurrentCultureIgnoreCase) ? 0 : 1)
                .ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(s => new StoreWithDistance(s, null));
            return new StoreSearchResult(trimmed, null, null, StoreSearchOutcome.NameMatches, ranked.ToImmutableList());
        }

        // US-STORE-03 S2: no matches → every store A to Z with a "No stores near <query>" note
        return All(list) with { Query = trimmed, Outcome = StoreSearchOutcome.NoMatches };
    }

    /// <summary>Offline: case-insensitive contains on name, city, postal code, sorted by name. STORE-FR-003, STORE-FR-011.</summary>
    public static StoreSearchResult MatchLocally(IEnumerable<Store> stores, string query)
    {
        // STORE-FR-003, STORE-FR-011: no geocoding offline, so match the text we have
        var list = stores as IReadOnlyCollection<Store> ?? stores.ToList();
        var trimmed = query.Trim();
        var ids = Active(list)
            .Where(s => Contains(s.Name, trimmed) || Contains(s.Address.City, trimmed) || Contains(s.Address.PostalCode, trimmed))
            .Select(s => s.Id)
            .ToList();
        return Merge(list, trimmed, null, ids);
    }

    /// <summary>All active stores, alphabetical ("See all stores", US-STORE-03 S3).</summary>
    public static StoreSearchResult All(IEnumerable<Store> stores) =>
        new(null, null, null, StoreSearchOutcome.All,
            ByName(Active(stores).Select(s => new StoreWithDistance(s, null))).ToImmutableList());

    /// <summary>
    /// The distance as shown: 0.1 mi steps below 10 mi, whole miles from 10 mi (research R3). Returns the rounded value
    /// and the number of decimals to show. US-STORE-01 S1, STORE-FR-001.
    /// </summary>
    public static (double Miles, int Decimals) DisplayDistance(double miles)
    {
        // STORE-FR-001
        var tenths = Math.Round(Math.Max(0d, miles), 1, MidpointRounding.AwayFromZero);
        return tenths < 10d ? (tenths, 1) : (Math.Round(miles, 0, MidpointRounding.AwayFromZero), 0);
    }

    /// <summary>True when the query looks like a 5-digit US ZIP (telemetry queryKind, D-11).</summary>
    public static bool IsZip(string query) => query.Trim() is { Length: 5 } q && q.All(char.IsAsciiDigit);

    private static IEnumerable<Store> Active(IEnumerable<Store> stores) => stores.Where(s => s.IsActive);

    private static IEnumerable<StoreWithDistance> ByName(IEnumerable<StoreWithDistance> stores) =>
        stores.OrderBy(s => s.Store.Name, StringComparer.CurrentCultureIgnoreCase);

    private static bool Contains(string value, string query) =>
        query.Length > 0 && value.Contains(query, StringComparison.CurrentCultureIgnoreCase);
}
