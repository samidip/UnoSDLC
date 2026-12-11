namespace HearthCrumb.Presentation.Menu;

/// <summary>
/// Route registration for the Menu area (F024): <c>Menu</c> tab root (US-MENU-01) and the pushed <c>ItemDetail</c> page
/// with <see cref="ItemDetailArgs"/> data, and a <see cref="CartLine"/> result in edit mode (US-MENU-02, US-MENU-03; callers: Menu, Home 001, Cart 004).
/// </summary>
internal static class MenuRoutes
{
    public static void RegisterMenuRoutes(IViewRegistry views, AppRoutes app)
    {
        views.Register(
            new ViewMap<MenuPage, MenuModel>(),
            new ViewMap<ItemDetailPage, ItemDetailModel>(Data: new DataMap<ItemDetailArgs>(), ResultData: typeof(CartLine)));
        app.Regions.Add(new RouteMap("Menu", View: views.FindByViewModel<MenuModel>()));
        app.Pages.Add(new RouteMap("ItemDetail", View: views.FindByViewModel<ItemDetailModel>()));
    }
}
