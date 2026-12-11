using System.Collections.Immutable;

namespace HearthCrumb.Models;

/// <summary>Result of <c>IStoreService.GetStoresAsync</c>, cache-first. STORE-FR-011.</summary>
public sealed record StoreCatalog(IImmutableList<Store> Stores, DateTimeOffset RetrievedAt, bool IsFromCache);

/// <summary>A store with its distance from a search origin (null when no origin). STORE-FR-001.</summary>
public sealed record StoreWithDistance(Store Store, double? DistanceMiles);

/// <summary>How a store search resolved. STORE-FR-001, STORE-FR-003.</summary>
public enum StoreSearchOutcome
{
    Nearby,
    PlaceMatches,
    NameMatches,
    NoMatches,
    NoneNearby,
    All,
}

/// <summary>Produced by <c>StoreSearchRules</c>. STORE-FR-001, STORE-FR-003.</summary>
public sealed record StoreSearchResult(
    string? Query,
    GeoPoint? Origin,
    string? OriginLabel,
    StoreSearchOutcome Outcome,
    IImmutableList<StoreWithDistance> Stores);
