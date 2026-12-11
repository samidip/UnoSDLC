namespace HearthCrumb.Presentation.Dev;

/// <summary>DevPanel route (F034). Registered in Debug builds only.</summary>
internal static class DevRoutes
{
    public static void RegisterDevRoutes(IViewRegistry views, AppRoutes app)
    {
        views.Register(new ViewMap<DevPanelPage, DevPanelModel>());
        app.Pages.Add(new RouteMap("DevPanel", View: views.FindByViewModel<DevPanelModel>()));
    }
}
