namespace HearthCrumb.Models;

/// <summary>
/// Availability of one Menu Item at one store. An item with no row for the store is treated as Available.
/// <see cref="AvailableFrom"/> is non-null iff <see cref="Status"/> is <see cref="Availability.AvailableFrom"/>.
/// The app never writes it. MENU-FR-009, MENU-FR-010, MENU-FR-011, MENU-FR-012.
/// </summary>
public sealed record StoreAvailability(
    string MenuItemId,
    string StoreId,
    Availability Status,
    DateTimeOffset? AvailableFrom,
    DateTimeOffset UpdatedAt);
