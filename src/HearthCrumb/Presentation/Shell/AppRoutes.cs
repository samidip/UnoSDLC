namespace HearthCrumb.Presentation;

/// <summary>
/// Collects the route tree from each area's <c>Register&lt;Area&gt;Routes</c> (F024), so six specs never edit App.xaml.cs.
/// <list type="bullet">
/// <item><see cref="Regions"/>: tab roots nested under <c>Main</c> (Home, Menu, Orders, Account). Their names equal the
/// <c>uen:Region.Name</c> values in MainPage.</item>
/// <item><see cref="Pages"/>: pushed pages, nested under the root as siblings of <c>Main</c>, so they cover the shell on Compact.</item>
/// </list>
/// </summary>
public sealed class AppRoutes
{
    public List<RouteMap> Regions { get; } = [];

    public List<RouteMap> Pages { get; } = [];

    public static void Register(IViewRegistry views, IRouteRegistry routes)
    {
        var app = new AppRoutes();
        views.Register(
            new ViewMap(ViewModel: typeof(ShellModel)),
            new ViewMap<MainPage, MainModel>());

        Home.HomeRoutes.RegisterHomeRoutes(views, app);
        Menu.MenuRoutes.RegisterMenuRoutes(views, app);
        Stores.StoresRoutes.RegisterStoresRoutes(views, app);
        Carts.CartRoutes.RegisterCartRoutes(views, app);
        Orders.OrderRoutes.RegisterOrderRoutes(views, app);
        Account.AccountRoutes.RegisterAccountRoutes(views, app);
#if DEBUG
        Dev.DevRoutes.RegisterDevRoutes(views, app);
#endif

        routes.Register(
            new RouteMap("", View: views.FindByViewModel<ShellModel>(),
                Nested:
                [
                    new RouteMap("Main", View: views.FindByViewModel<MainModel>(), IsDefault: true, Nested: [.. app.Regions]),
                    .. app.Pages,
                ]));
    }
}
