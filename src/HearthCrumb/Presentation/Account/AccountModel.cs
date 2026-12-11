namespace HearthCrumb.Presentation.Account;

/// <summary>I0 placeholder model for the Account route. Replaced by specs/006-customer-account; keep TapVersion (F035).</summary>
public partial record AccountModel(INavigator Navigator)
{
#if DEBUG
    private const int TapsToOpenDevPanel = 7;
    private int _versionTaps;
#endif

    public string Version { get; } = AppVersion();

    private static string AppVersion()
    {
        try
        {
            var v = Windows.ApplicationModel.Package.Current.Id.Version;
            return $"{v.Major}.{v.Minor}.{v.Build}";
        }
        catch (Exception)
        {
            return typeof(AccountModel).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
        }
    }

    /// <summary>F035: the hidden DevPanel entry. Seven taps on the version label, Debug builds only.</summary>
    public async ValueTask TapVersion(CancellationToken ct)
    {
#if DEBUG
        if (Interlocked.Increment(ref _versionTaps) < TapsToOpenDevPanel) return;
        _versionTaps = 0;
        await Navigator.NavigateRouteAsync(this, "DevPanel", cancellation: ct);
#else
        await ValueTask.CompletedTask;
#endif
    }
}
