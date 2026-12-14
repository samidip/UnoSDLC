using KeyAttribute = System.ComponentModel.DataAnnotations.KeyAttribute;

namespace HearthCrumb.Models;

/// <summary>
/// One "Fresh today" tile on Home (US-HOME-01), produced by <c>FeaturedRules</c> from a Featured Placement, the Menu Item and
/// its Availability at the Pickup Store. Price and Availability are null when no Pickup Store is chosen (HOME-FR-003).
/// HOME-FR-001, HOME-FR-002, HOME-FR-003.
/// </summary>
/// <param name="ImageUrl">First photo of the item; null shows the placeholder.</param>
/// <param name="Price">Store price ("from" price when <paramref name="IsFromPrice"/>); null without a store.</param>
/// <param name="Availability">Effective availability now (never Sold Out or Not Offered: those are hidden); null without a store.</param>
/// <param name="AvailableFrom">Store-local time for <see cref="Models.Availability.AvailableFrom"/>, else null.</param>
/// <param name="IsChainWide">True when no Pickup Store is chosen: chain-wide tiles with no price or availability.</param>
/// <param name="Position">0-based tile position (telemetry <c>home_featured_selected</c>).</param>
public sealed partial record HomeFeaturedItem(
    string MenuItemId,
    string Name,
    Uri? ImageUrl,
    Money? Price,
    bool IsFromPrice,
    Availability? Availability,
    DateTimeOffset? AvailableFrom,
    bool IsChainWide,
    int Position)
{
    /// <summary>
    /// List identity for MVUX: item + what the tile shows. A status or price change is then a remove + insert, which the
    /// ItemsRepeater re-renders (I2 lesson DV-15).
    /// </summary>
    [Key]
    public string TileKey => $"{MenuItemId}|{Availability}|{AvailableFrom:O}|{Price?.Amount}|{IsChainWide}";
}
