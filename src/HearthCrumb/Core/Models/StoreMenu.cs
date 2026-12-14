using System.Collections.Immutable;

namespace HearthCrumb.Models;

/// <summary>
/// Menu payload for a store. <see cref="StoreId"/> null = store-agnostic catalog (US-MENU-01 S4).
/// <see cref="UpdatedAt"/> drives the offline "last updated" label. MENU-FR-001, MENU-FR-017.
/// </summary>
public sealed record StoreMenu(
    string? StoreId,
    IImmutableList<Category> Categories,
    IImmutableList<MenuItem> MenuItems,
    DateTimeOffset UpdatedAt);
