namespace HearthCrumb.Presentation.Account;

/// <summary>
/// Route registration for the Account area (F024, 006 ui-contract "Route summary"). Account is the tab root;
/// Settings (US-ACCT-06) and SignUp (US-ACCT-01) are pushed pages. Later stories append SignIn, ResetPassword, PrivacyData….
/// </summary>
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

        // US-ACCT-01: SignUp, with an optional SignUpPrefill (005 "Save your details", ACCT-FR-003). Callers:
        // NavigateRouteAsync(sender, "SignUp", data: new SignUpPrefill(...)) or NavigateDataAsync(sender, prefill).
        // Returns to the caller with the new Member (NavigateBackWithResultAsync). Mapped to the generated SignUpViewModel (DV-13).
        var signUp = new DataViewMap<SignUpPage, SignUpViewModel, SignUpPrefill>();
        views.Register(signUp);
        app.Pages.Add(new RouteMap("SignUp", View: signUp));
    }
}
