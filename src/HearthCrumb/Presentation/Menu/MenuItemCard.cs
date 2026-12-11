namespace HearthCrumb.Presentation.Menu;

/// <summary>
/// One product card on the Menu (US-MENU-01 S2, US-MENU-04 S1): price or "from" price, and the effective Availability at the
/// Pickup Store (<see cref="Status"/> is null without a store, US-MENU-01 S4). Key: <see cref="CardKey"/>.
/// </summary>
public sealed partial record MenuItemCard(
    MenuItem MenuItem,
    Money DisplayPrice,
    bool IsFromPrice,
    DateTimeOffset? AvailableFrom,
    bool IsFavorite,
    Models.Availability? Status)
{
    public string Id => MenuItem.Id;

    /// <summary>
    /// List identity for MVUX: item + effective availability. A live status change (US-MENU-04 S5) is then a remove + insert of
    /// the card, the same path as a category switch, instead of an in-place update the ItemsRepeater did not re-render (I2).
    /// </summary>
    [System.ComponentModel.DataAnnotations.Key]
    public string CardKey => $"{MenuItem.Id}|{Status}|{AvailableFrom:O}";

    public string? PhotoUrl => MenuItem.PhotoUrls.FirstOrDefault();
}
