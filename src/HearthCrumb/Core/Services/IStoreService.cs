using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>Stores list and search, hours, special hours, accepting-orders. Owned by specs/003-stores (data-model.md, F013).</summary>
public partial interface IStoreService
{
    /// <summary>Active stores, cache-first; refreshes when online. STORE-FR-011.</summary>
    ValueTask<StoreCatalog> GetStoresAsync(CancellationToken ct);

    /// <summary>One store by id, including inactive stores; null when unknown.</summary>
    ValueTask<Store?> GetStoreAsync(string storeId, CancellationToken ct);

    /// <summary>ZIP, city or name search (<c>/stores/search</c>); local fallback when offline. STORE-FR-003.</summary>
    ValueTask<StoreSearchResult> SearchAsync(string query, CancellationToken ct);
}
