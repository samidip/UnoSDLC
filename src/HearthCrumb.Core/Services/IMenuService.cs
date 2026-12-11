using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Services;

/// <summary>Categories, items and options per store. Owned by specs/002-menu (data-model.md, F013).</summary>
public partial interface IMenuService
{
    /// <summary>The store's menu, or the store-agnostic catalog when <paramref name="storeId"/> is null. MENU-FR-001, MENU-FR-017 (offline cache).</summary>
    ValueTask<StoreMenu> GetMenuAsync(string? storeId, CancellationToken ct);

    /// <summary>One item priced for the store; null = removed.</summary>
    ValueTask<MenuItem?> GetMenuItemAsync(string menuItemId, string? storeId, CancellationToken ct);

    /// <summary>MENU-FR-013.</summary>
    ValueTask<IImmutableList<MenuItem>> SearchAsync(string query, string? storeId, CancellationToken ct);
}
