namespace HearthCrumb.Presentation.Home;

/// <summary>
/// Route registration for the Home area (F024, 001 ui-contract): <c>Home</c> is the default route of the Home region in
/// <c>Main</c>, reachable by the Web deep link <c>/Main/Home</c> without sign-in. One ViewMap for the model (I2 lesson DV-13).
/// US-HOME-01.
/// </summary>
internal static class HomeRoutes
{
    public static void RegisterHomeRoutes(IViewRegistry views, AppRoutes app)
    {
        views.Register(new ViewMap<HomePage, HomeModel>());
        app.Regions.Add(new RouteMap("Home", View: views.FindByViewModel<HomeModel>(), IsDefault: true));
    }
}
