using HearthCrumb.Presentation.Controls;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation.Account;

/// <summary>
/// Model of the <c>Account</c> hub (006 ui-contract "Account", screens/auth.md "Account hub").
/// US-ACCT-01: Guests see "Create account" (<c>Account.SignUp</c>); a Member sees the header (name, email) and, while the
/// email is unverified, the verification banner with Resend (ACCT-FR-002). US-ACCT-06: the Settings row for everyone.
/// F035: seven taps on the version label open the DevPanel (Debug builds).
/// Sign in, sign out and the Member sections (Profile, Favorites, PrivacyData…) arrive with the later account stories.
/// </summary>
public partial record AccountModel(INavigator Navigator, IAuthService Auth, ITelemetry Telemetry)
{
#if DEBUG
    private const int TapsToOpenDevPanel = 7;
    private int _versionTaps;
#endif

    public string Version { get; } = AppVersion();

    /// <summary>The signed-in Member, live; no value (None) for a Guest, which shows the Guest card.</summary>
    public IFeed<Member> Member => Feed.AsyncEnumerable(Observe);

    /// <summary>"We sent a new link…" after <c>Account.VerifyBanner.Resend</c>.</summary>
    public IState<string> ResendStatus => State.Value(this, () => "");

    /// <summary><c>Account.SignUp</c>: the SignUp route with no prefill (telemetry source "account").</summary>
    public async ValueTask CreateAccount(CancellationToken ct) =>
        await Navigator.NavigateRouteAsync(this, "SignUp", data: SignUpPrefill.None, cancellation: ct);

    /// <summary><c>Account.VerifyBanner.Resend</c> (ACCT-FR-002).</summary>
    public async ValueTask ResendVerification(CancellationToken ct)
    {
        try
        {
            await Auth.ResendVerificationAsync(ct);
            Telemetry.Track(TelemetryEvents.AcctVerificationResent);
            await ResendStatus.UpdateAsync(_ => Strings.Get("Account.VerifyBanner.Sent"), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await ResendStatus.UpdateAsync(_ => Strings.Get("Account.VerifyBanner.Failed"), ct);
        }
    }

    private async IAsyncEnumerable<Member> Observe([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        await foreach (var member in Auth.ObserveMemberAsync(ct))
        {
            yield return member!; // null = Guest: MVUX shows the None template
        }
    }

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
