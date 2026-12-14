using HearthCrumb.Models;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// Cart (004) mock controls. US-CART-01: override the D-06 limits so S4 can be reproduced quickly. FCR-CART-2 (tasks T053, T070):
/// <see cref="SetPrice"/> and <see cref="SetOptionAvailability"/> (US-CART-04 S2, S4) and <see cref="SimulateRemoteCartChange"/>
/// (US-CART-03 S2).
/// </summary>
public partial interface IMockControl
{
    /// <summary>Cart limits the mock Cart service uses instead of configuration, or null.</summary>
    CartLimits? CartLimitsOverride { get; }

    /// <summary>Overrides the Cart limits (D-06, US-CART-01 S4); null returns to configuration/defaults.</summary>
    void SetCartLimits(CartLimits? limits);

    /// <summary>
    /// Overrides an item's base price at a store (US-CART-04 S2); null removes the override. Read by Cart revalidation
    /// (<c>MockCartService</c>); the Menu screens show it once 002's mock menu reads <see cref="MockControl.PriceOverrides"/>.
    /// </summary>
    void SetPrice(string storeId, string menuItemId, Money? price);

    /// <summary>Marks an option (e.g. <c>latte-milk-oat</c>) unavailable at a store (US-CART-04 S4); true removes the override.</summary>
    void SetOptionAvailability(string storeId, string optionId, bool isAvailable);

    /// <summary>
    /// Another device changes the Member's server Cart: sets the quantity of the first line of <paramref name="menuItemId"/>
    /// (0 removes it; a missing item is added with its default options). The app picks it up at its next sync poll (≤ 5 s,
    /// US-CART-03 S2).
    /// </summary>
    void SimulateRemoteCartChange(string memberId, string menuItemId, int quantity);
}
