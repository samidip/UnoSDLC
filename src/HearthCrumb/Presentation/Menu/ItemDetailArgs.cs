namespace HearthCrumb.Presentation.Menu;

/// <summary>
/// Data for the <c>ItemDetail</c> route (002 ui-contract): browse mode (<paramref name="EditLine"/> null, from Menu/Home) or
/// edit mode (a Cart Line from 004; the page returns the edited <see cref="CartLine"/> as its navigation result).
/// US-MENU-02, US-MENU-03.
/// </summary>
public sealed record ItemDetailArgs(string MenuItemId, CartLine? EditLine = null);
