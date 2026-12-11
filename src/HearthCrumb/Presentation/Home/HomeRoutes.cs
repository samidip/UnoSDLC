namespace HearthCrumb.Presentation.Home;

/// <summary>Route registration for the Home area (F024). The owning spec adds its views and routes here.</summary>
internal static class HomeRoutes
{
    public static void RegisterHomeRoutes(IViewRegistry views, AppRoutes app)
    {
        views.Register(new ViewMap<HomePage, HomeModel>());
        app.Regions.Add(new RouteMap("Home", View: views.FindByViewModel<HomeModel>(), IsDefault: true));
    }
}
