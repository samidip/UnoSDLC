namespace HearthCrumb.Presentation.Account;

/// <summary>Route registration for the Account area (F024). The owning spec adds its views and routes here.</summary>
internal static class AccountRoutes
{
    public static void RegisterAccountRoutes(IViewRegistry views, AppRoutes app)
    {
        views.Register(new ViewMap<AccountPage, AccountModel>());
        app.Regions.Add(new RouteMap("Account", View: views.FindByViewModel<AccountModel>()));

        // US-ACCT-06: Settings is a pushed page at every width until the Expanded AccountDetail region (R-09) is built.
        // Mapped to the generated bindable SettingsViewModel (DV-13).
        var settings = new ViewMap<SettingsPage, SettingsViewModel>();
        views.Register(settings);
        app.Pages.Add(new RouteMap("Settings", View: settings));
    }
}
