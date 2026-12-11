namespace HearthCrumb.Presentation.Carts;

/// <summary>
/// Route registration for the Cart area (F024, 004 ui-contract §1). US-CART-01, US-CART-02.
/// <list type="bullet">
/// <item><c>Cart</c>: pushed page (sibling of <c>Main</c>) at every width; <c>CartBadge</c> and "View cart" open it.</item>
/// <item><c>CartPanel</c> (US-CART-02 S6, task T040): not a route. MenuPage hosts the control in <c>Menu.CartPanel</c> (Expanded only).</item>
/// </list>
/// </summary>
internal static class CartRoutes
{
    /// <summary>Registers the <c>Cart</c> page route.</summary>
    public static void RegisterCartRoutes(IViewRegistry views, AppRoutes app)
    {
        // Integration I2: map to the generated bindable CartViewModel (with ViewMap<…, CartModel> navigation could inject
        // the raw CartModel: feeds rendered as "StateImpl" and model methods were not commands, so Cart.Checkout did nothing).
        // The Expanded side panel is NOT a nested route under Menu: a default nested route there left the previous tab's
        // page visible after returning from a pushed page. CartPanel hosts itself in MenuPage instead (see CartPanel.xaml.cs).
        var page = new ViewMap<CartPage, CartViewModel>();
        views.Register(page);
        app.Pages.Add(new RouteMap("Cart", View: page));
    }
}
