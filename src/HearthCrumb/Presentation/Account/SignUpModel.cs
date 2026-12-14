using System.Diagnostics;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation.Account;

/// <summary>Which text fields the customer has typed into (required errors show only after that). US-ACCT-01 S1.</summary>
public sealed record SignUpTouched(bool Name, bool Email, bool Password, bool Terms)
{
    public static SignUpTouched None { get; } = new(false, false, false, false);
}

/// <summary>The computed form: inline errors, strength meter and whether Create account is enabled. US-ACCT-01 S1.</summary>
public sealed record SignUpForm(
    string NameError,
    string EmailError,
    string PasswordError,
    string TermsError,
    PasswordStrength Strength,
    int StrengthLevel,
    string StrengthText,
    string LengthRuleText,
    bool LengthRuleMet,
    bool IsValid);

/// <summary>
/// Model of the <c>SignUp</c> route (006 ui-contract "SignUp", screens/auth.md "SignUp"). US-ACCT-01.
/// S1: name, email, password (≥ 10, strength shown as text + bar) and terms required; verification email sent.
/// S2: Apple or Google, no password (D-08). S3: prefilled from <see cref="SignUpPrefill"/>, order linked (ACCT-FR-003).
/// S4: a registered email offers Sign in / Reset password, nothing else (ACCT-FR-007). S5: marketing consent unchecked
/// and separate from terms (ACCT-FR-004). Telemetry: acct_signup_started / _completed / _failed.
/// </summary>
public partial record SignUpModel
{
    private static readonly Uri TermsUri = new("https://hearthcrumb.example/terms");

    private readonly INavigator _navigator;
    private readonly IAuthService _auth;
    private readonly ILauncherService _launcher;
    private readonly ITelemetry _telemetry;
    private readonly SignUpPrefill _prefill;
    private readonly Stopwatch _sinceOpened = Stopwatch.StartNew();
    private int _busy;
    private Member? _created;

    public SignUpModel(INavigator navigator, IAuthService auth, ILauncherService launcher, ITelemetry telemetry, SignUpPrefill? prefill = null)
    {
        _navigator = navigator;
        _auth = auth;
        _launcher = launcher;
        _telemetry = telemetry;
        _prefill = prefill ?? SignUpPrefill.None;
        Heading = Strings.Get(_prefill.IsFromGuestOrder ? "SignUp.Heading.SaveDetails" : "SignUp.Heading.Join");
        Intro = Strings.Get(_prefill.IsFromGuestOrder ? "SignUp.Intro.SaveDetails" : "SignUp.Intro.Join");
        LinkedOrderNote = !_prefill.IsFromGuestOrder
            ? ""
            : string.IsNullOrEmpty(_prefill.OrderNumber)
                ? Strings.Get("SignUp.LinkedOrderNote.Generic")
                : Strings.Format("SignUp.LinkedOrderNote.Format", _prefill.OrderNumber);
    }

    /// <summary>"Join Hearth &amp; Crumb", or "Save your details" after a guest order (S3).</summary>
    public string Heading { get; }

    public string Intro { get; }

    /// <summary><c>SignUp.LinkedOrderNote</c>: "Your order #A123 will be saved to this account" (S3); empty otherwise.</summary>
    public string LinkedOrderNote { get; }

    public bool IsFromGuestOrder => _prefill.IsFromGuestOrder;

    /// <summary><c>SignUp.Name</c>, prefilled from the order contact (S3).</summary>
    public IState<string> Name => State.Value(this, () => _prefill.Name ?? "")
        .ForEach(async (v, ct) => { if (!string.IsNullOrEmpty(v)) await Touched.UpdateAsync(t => (t ?? SignUpTouched.None) with { Name = true }, ct); });

    /// <summary><c>SignUp.Email</c>, prefilled from the order contact (S3). Editing it clears the EmailUnavailable panel (S4).</summary>
    public IState<string> Email => State.Value(this, () => _prefill.Email ?? "")
        .ForEach(async (v, ct) =>
        {
            if (!string.IsNullOrEmpty(v)) await Touched.UpdateAsync(t => (t ?? SignUpTouched.None) with { Email = true }, ct);
            await EmailUnavailable.UpdateAsync(_ => false, ct);
        });

    /// <summary><c>SignUp.Password</c>. Never stored or logged by the app.</summary>
    public IState<string> Password => State.Value(this, () => "")
        .ForEach(async (v, ct) => { if (!string.IsNullOrEmpty(v)) await Touched.UpdateAsync(t => (t ?? SignUpTouched.None) with { Password = true }, ct); });

    /// <summary><c>SignUp.AcceptTerms</c>: required, unchecked at start (S1).</summary>
    public IState<bool> AcceptTerms => State.Value(this, () => false)
        .ForEach(async (v, ct) => await Touched.UpdateAsync(t => (t ?? SignUpTouched.None) with { Terms = true }, ct));

    /// <summary><c>SignUp.MarketingConsent</c>: optional, unchecked by default, separate from terms (S5, ACCT-FR-004).</summary>
    public IState<bool> MarketingConsent => State.Value(this, () => SignUpRules.DefaultMarketingConsent);

    public IState<SignUpTouched> Touched => State.Value(this, () => SignUpTouched.None);

    /// <summary>True while the account is being created: ring on Create account, fields disabled.</summary>
    public IState<bool> IsCreating => State.Value(this, () => false);

    /// <summary><c>SignUp.EmailUnavailable</c> (S4).</summary>
    public IState<bool> EmailUnavailable => State.Value(this, () => false);

    /// <summary><c>SignUp.CheckEmail</c>: the success state of an email sign-up (S1).</summary>
    public IState<bool> CheckEmail => State.Value(this, () => false);

    /// <summary>"Welcome, Sam" on <c>SignUp.CheckEmail</c>.</summary>
    public IState<string> WelcomeTitle => State.Value(this, () => "");

    /// <summary>"We sent a verification link to …" on <c>SignUp.CheckEmail</c>.</summary>
    public IState<string> WelcomeMessage => State.Value(this, () => "");

    /// <summary>Generic failure (network, provider cancelled). Never says whether an email exists (ACCT-FR-007).</summary>
    public IState<string> ErrorMessage => State.Value(this, () => "");

    public IFeed<SignUpForm> Form => Feed.Combine(Name, Email, Password, AcceptTerms, Touched)
        .Select(v => Compute(v.Item1, v.Item2, v.Item3, v.Item4, v.Item5 ?? SignUpTouched.None));

    public IFeed<string> NameError => Form.Select(f => f.NameError);

    public IFeed<string> EmailError => Form.Select(f => f.EmailError);

    public IFeed<string> PasswordError => Form.Select(f => f.PasswordError);

    public IFeed<string> TermsError => Form.Select(f => f.TermsError);

    /// <summary><c>SignUp.PasswordStrength</c> text: "Strength: Fair (2 of 4)" (text, never color alone).</summary>
    public IFeed<string> StrengthText => Form.Select(f => f.StrengthText);

    /// <summary>Filled segments of the meter, 0–4.</summary>
    public IFeed<double> StrengthLevel => Form.Select(f => (double)f.StrengthLevel);

    public IFeed<string> LengthRuleText => Form.Select(f => f.LengthRuleText);

    /// <summary>Check glyph when the 10-character rule is met, an open circle otherwise.</summary>
    public IFeed<string> LengthRuleGlyph => Form.Select(f => f.LengthRuleMet ? "" : "");

    /// <summary>Create account is enabled only when <see cref="SignUpRules.Validate"/> passes and nothing is in flight.</summary>
    public IFeed<bool> CanSubmit => Feed.Combine(Form, IsCreating).Select(v => v.Item1.IsValid && !v.Item2);

    /// <summary><c>SignUp.Submit</c>: email sign-up (S1, S3, S4, S5).</summary>
    public async ValueTask Submit(CancellationToken ct)
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1) return;
        try
        {
            var request = new SignUpRequest(await Name ?? "", await Email ?? "", await Password ?? "",
                await AcceptTerms, await MarketingConsent, _prefill.GuestOrderLinkToken);
            if (SignUpRules.Validate(request).Count > 0) return;
            await BeginAsync("email", ct);
            var result = await RunAsync(() => _auth.SignUpAsync(request, ct), "email", ct);
            if (result is null) return;
            switch (result.Outcome)
            {
                case AuthOutcome.Succeeded when result.Member is { } member:
                    _created = member;
                    await WelcomeTitle.UpdateAsync(_ => Strings.Format("SignUp.CheckEmail.Title.Format", FirstName(member.DisplayName)), ct);
                    await WelcomeMessage.UpdateAsync(_ => Strings.Format("SignUp.CheckEmail.Message.Format", member.Email), ct);
                    await CheckEmail.UpdateAsync(_ => true, ct);
                    break;
                case AuthOutcome.EmailUnavailable:
                    _telemetry.Track(TelemetryEvents.AcctSignupFailed, Props("email", ("reason", "email_unavailable")));
                    await EmailUnavailable.UpdateAsync(_ => true, ct);
                    break;
                default:
                    _telemetry.Track(TelemetryEvents.AcctSignupFailed, Props("email", ("reason", "failed")));
                    await ErrorMessage.UpdateAsync(_ => Strings.Get("SignUp.Error.Generic"), ct);
                    break;
            }
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
    }

    /// <summary><c>SignUp.Apple</c> (S2).</summary>
    public async ValueTask SignUpWithApple(CancellationToken ct) => await ProviderAsync(AuthProvider.Apple, ct);

    /// <summary><c>SignUp.Google</c> (S2).</summary>
    public async ValueTask SignUpWithGoogle(CancellationToken ct) => await ProviderAsync(AuthProvider.Google, ct);

    /// <summary><c>SignUp.CheckEmail.Done</c>: back to where sign-up started, with the new Member as the result.</summary>
    public async ValueTask Done(CancellationToken ct) => await ReturnAsync(ct);

    /// <summary><c>SignUp.TermsLink</c>.</summary>
    public async ValueTask OpenTerms(CancellationToken ct) => await _launcher.OpenUriAsync(TermsUri, ct);

    /// <summary>
    /// <c>SignUp.SignIn</c> and <c>SignUp.EmailUnavailable.SignIn</c> (S4): the <c>SignIn</c> route (sign-in story), with the email.
    /// </summary>
    public async ValueTask GoToSignIn(CancellationToken ct) =>
        await TryNavigateAsync("SignIn", new SignInRequest(Email: await Email), ct);

    /// <summary><c>SignUp.EmailUnavailable.Reset</c> (S4): the <c>ResetPassword</c> route (sign-in story), with the email.</summary>
    public async ValueTask GoToResetPassword(CancellationToken ct) =>
        await TryNavigateAsync("ResetPassword", await Email ?? "", ct);

    private async ValueTask ProviderAsync(AuthProvider provider, CancellationToken ct)
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1) return;
        try
        {
            var method = provider.ToString().ToLowerInvariant();
            await BeginAsync(method, ct);
            var result = await RunAsync(() => _auth.SignUpWithProviderAsync(provider, _prefill, ct), method, ct);
            if (result is null) return;
            if (result.Succeeded)
            {
                _created = result.Member;
                await ReturnAsync(ct); // D-08: no password, no verification step
                return;
            }
            _telemetry.Track(TelemetryEvents.AcctSignupFailed, Props(method, ("reason", "failed")));
            await ErrorMessage.UpdateAsync(_ => Strings.Get("SignUp.Error.Provider"), ct);
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
    }

    private async ValueTask BeginAsync(string method, CancellationToken ct)
    {
        await ErrorMessage.UpdateAsync(_ => "", ct);
        await EmailUnavailable.UpdateAsync(_ => false, ct);
        _telemetry.Track(TelemetryEvents.AcctSignupStarted, Props(method));
    }

    /// <summary>Runs the call with the progress state; a thrown error (offline, server) becomes the generic message.</summary>
    private async ValueTask<AuthResult?> RunAsync(Func<ValueTask<AuthResult>> call, string method, CancellationToken ct)
    {
        await IsCreating.UpdateAsync(_ => true, ct);
        try
        {
            var result = await call();
            if (result.Succeeded)
            {
                _telemetry.Track(TelemetryEvents.AcctSignupCompleted, Props(method, ("duration_ms", _sinceOpened.ElapsedMilliseconds)));
            }
            return result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _telemetry.Track(TelemetryEvents.AcctSignupFailed, Props(method, ("reason", "network")));
            await ErrorMessage.UpdateAsync(_ => Strings.Get("SignUp.Error.Network"), ct);
            return null;
        }
        finally
        {
            await IsCreating.UpdateAsync(_ => false, CancellationToken.None);
        }
    }

    private async ValueTask ReturnAsync(CancellationToken ct)
    {
        if (_created is { } member) await _navigator.NavigateBackWithResultAsync(this, data: member, cancellation: ct);
        else await _navigator.NavigateBackAsync(this, cancellation: ct);
    }

    private async ValueTask TryNavigateAsync(string route, object data, CancellationToken ct)
    {
        // SignIn and ResetPassword come with the sign-in story (later in I3). Until they are registered this does nothing.
        try
        {
            await _navigator.NavigateRouteAsync(this, route, data: data, cancellation: ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await ErrorMessage.UpdateAsync(_ => Strings.Get("SignUp.Error.Generic"), ct);
        }
    }

    private Dictionary<string, object?> Props(string method, params (string Key, object? Value)[] extra)
    {
        var props = new Dictionary<string, object?>
        {
            ["method"] = method,
            ["source"] = _prefill.IsFromGuestOrder ? "guest_order" : "account",
        };
        foreach (var (k, v) in extra) props[k] = v;
        return props;
    }

    private static string FirstName(string name) => name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? name;

    /// <summary>
    /// Inline errors appear for a field once it has been typed into (or prefilled); the terms error appears once the
    /// terms box was touched or every other field is valid (screens/auth.md SignUp-Expanded). US-ACCT-01 S1.
    /// </summary>
    internal static SignUpForm Compute(string? name, string? email, string? password, bool acceptTerms, SignUpTouched touched)
    {
        name ??= "";
        email ??= "";
        password ??= "";
        var request = new SignUpRequest(name, email, password, acceptTerms, false);
        var errors = SignUpRules.Validate(request);

        var nameError = touched.Name || name.Length > 0 ? SignUpRules.NameError(name) : null;
        var emailError = touched.Email || email.Length > 0 ? SignUpRules.EmailError(email) : null;
        var passwordError = touched.Password || password.Length > 0 ? SignUpRules.PasswordError(password, email) : null;
        var othersValid = SignUpRules.NameError(name) is null && SignUpRules.EmailError(email) is null && SignUpRules.PasswordError(password, email) is null;
        var termsError = !acceptTerms && (touched.Terms || othersValid) ? SignUpError.TermsRequired : (SignUpError?)null;

        var strength = PasswordRules.Evaluate(password);
        var level = PasswordRules.MeterLevel(password);
        var strengthText = password.Length == 0
            ? Strings.Get("SignUp.Strength.Empty")
            : Strings.Format("SignUp.Strength.Format", Strings.Get($"SignUp.Strength.{strength}"), level, PasswordRules.MeterSegments);
        var lengthMet = password.Length >= PasswordRules.MinLength;
        var lengthText = Strings.Format(lengthMet ? "SignUp.Rule.Length.Done.Format" : "SignUp.Rule.Length.Todo.Format",
            PasswordRules.MinLength, password.Length);

        return new SignUpForm(Text(nameError), Text(emailError), Text(passwordError), Text(termsError),
            strength, level, strengthText, lengthText, lengthMet, errors.Count == 0);
    }

    private static string Text(SignUpError? error) => error is { } e ? Strings.Get($"SignUp.Error.{e}") : "";
}
