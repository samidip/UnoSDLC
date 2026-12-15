using HearthCrumb.Infrastructure.Platform;
using HearthCrumb.Abstractions;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;
using HearthCrumb.Presentation.Controls;
using Uno.Extensions.Toolkit;

namespace HearthCrumb.Presentation.Account;

/// <summary>
/// Model of the <c>Settings</c> route ("Notifications &amp; privacy", 006 ui-contract "Settings", screens/profile.md "Settings").
/// US-ACCT-06 S1: separate order-update and marketing toggles (order on, marketing off by default).
/// US-ACCT-06 S2: the analytics toggle takes effect immediately through <see cref="IAnalyticsConsent"/>.
/// US-ACCT-06 S3: Guests keep their settings on the device ("Saved on this device").
/// Appearance (Light / Dark / System, design R2, review CR-03) applies and persists through <see cref="IThemeService"/>.
/// Until 006's <c>IAccountService</c> sync exists, every customer uses the device store (the Guest behavior).
/// </summary>
public partial record SettingsModel
{
    /// <summary><see cref="IOfflineCache"/> key of the device Preferences (US-ACCT-06 S3).</summary>
    public const string CacheKey = "settings/preferences";


    private static readonly Uri PrivacyPolicyUri = new("https://hearthcrumb.example/privacy");

    private readonly IOfflineCache _cache;
    private readonly IAnalyticsConsent _consent;
    private readonly IThemeService _theme;
    private readonly ILauncherService _launcher;
    private readonly ITelemetry _telemetry;
    private readonly IClock _clock;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Task<Preferences>? _loaded;

    public SettingsModel(
        IOfflineCache cache,
        IAnalyticsConsent consent,
        IThemeService theme,
        ILauncherService launcher,
        ITelemetry telemetry,
        IClock clock)
    {
        _cache = cache;
        _consent = consent;
        _theme = theme;
        _launcher = launcher;
        _telemetry = telemetry;
        _clock = clock;
    }

    // Each toggle is its own state (MVUX caches a state per calling member, so they can't share a helper).

    /// <summary><c>Settings.OrderUpdates.Push</c> (US-ACCT-06 S1).</summary>
    public IState<bool> OrderUpdatesPush => State.Async(this, async ct => (await LoadAsync(ct)).OrderUpdates.Push)
        .ForEach(async (on, ct) => await SaveAsync("orderUpdates.push", on, p => p with { OrderUpdates = p.OrderUpdates with { Push = on } }, ct));

    /// <summary><c>Settings.OrderUpdates.Email</c> (US-ACCT-06 S1).</summary>
    public IState<bool> OrderUpdatesEmail => State.Async(this, async ct => (await LoadAsync(ct)).OrderUpdates.Email)
        .ForEach(async (on, ct) => await SaveAsync("orderUpdates.email", on, p => p with { OrderUpdates = p.OrderUpdates with { Email = on } }, ct));

    /// <summary><c>Settings.OrderUpdates.Sms</c> (US-ACCT-06 S1).</summary>
    public IState<bool> OrderUpdatesSms => State.Async(this, async ct => (await LoadAsync(ct)).OrderUpdates.Sms)
        .ForEach(async (on, ct) => await SaveAsync("orderUpdates.sms", on, p => p with { OrderUpdates = p.OrderUpdates with { Sms = on } }, ct));

    /// <summary><c>Settings.Marketing.Push</c> (US-ACCT-06 S1, off by default).</summary>
    public IState<bool> MarketingPush => State.Async(this, async ct => (await LoadAsync(ct)).Marketing.Push)
        .ForEach(async (on, ct) => await SaveAsync("marketing.push", on, p => WithMarketing(p, p.Marketing with { Push = on }), ct));

    /// <summary><c>Settings.Marketing.Email</c> (US-ACCT-06 S1, off by default).</summary>
    public IState<bool> MarketingEmail => State.Async(this, async ct => (await LoadAsync(ct)).Marketing.Email)
        .ForEach(async (on, ct) => await SaveAsync("marketing.email", on, p => WithMarketing(p, p.Marketing with { Email = on }), ct));

    /// <summary><c>Settings.Analytics</c> (US-ACCT-06 S2, PD-13: on by default, always visible). Stops telemetry immediately.</summary>
    public IState<bool> Analytics => State.Async(this, async ct => (await LoadAsync(ct)).AnalyticsConsent)
        .ForEach(async (on, ct) => await SaveAnalyticsAsync(on, ct));

    /// <summary>The Appearance choices, in order (<c>Settings.Theme.Light</c>, <c>.Dark</c>, <c>.System</c>).</summary>
    public IImmutableList<ThemeChoice> ThemeChoices { get; } = ImmutableList.Create(
        new ThemeChoice(AppTheme.Light, Strings.Get("Settings.Theme.Light"), "\uE706"),
        new ThemeChoice(AppTheme.Dark, Strings.Get("Settings.Theme.Dark"), "\uE708"),
        new ThemeChoice(AppTheme.System, Strings.Get("Settings.Theme.System"), "\uE770"));

    /// <summary>
    /// <c>Settings.Theme</c>: the selected Appearance, applied and persisted by <see cref="IThemeService"/>.
    /// [Value] keeps it a plain <see cref="ThemeChoice"/> so the ChipGroup's SelectedItem two-way binding matches its items (DV-08).
    /// </summary>
    [Value]
    public IState<ThemeChoice> SelectedTheme => State.Value(this, () => ChoiceFor(_theme.Theme))
        .ForEach(async (choice, ct) => await ApplyThemeAsync(choice));

    /// <summary>"Privacy policy" (<c>Settings.PrivacyPolicy</c>): opens the policy in the browser.</summary>
    /// <summary>
    /// <c>Settings.DesignSystem</c>: Uno's Simple theme (on, the default and the only one Uno Platform Studio supports) or Material (off).
    /// A developer tool, not part of US-ACCT-06: shown in Debug builds only.
    /// </summary>
    public IState<bool> SimpleDesignSystem => State.Value(this, () => DesignSystemSwitcher.Saved == DesignSystem.Simple)
        .ForEach(async (simple, ct) =>
        {
            var restarted = await App.SwitchDesignSystemAsync(simple ? DesignSystem.Simple : DesignSystem.Material);
            await DesignSystemPending.SetAsync(!restarted && DesignSystemSwitcher.Saved != DesignSystemSwitcher.Current, ct);
        });

    /// <summary>True when the saved choice waits for the next launch (phones can't restart themselves).</summary>
    public IState<bool> DesignSystemPending => State.Value(this, () => DesignSystemSwitcher.Saved != DesignSystemSwitcher.Current);

    public Visibility DesignSystemVisibility { get; } =
#if DEBUG
        Visibility.Visible;
#else
        Visibility.Collapsed;
#endif

    public async ValueTask OpenPrivacyPolicy(CancellationToken ct) => await _launcher.OpenUriAsync(PrivacyPolicyUri, ct);

    private ThemeChoice ChoiceFor(AppTheme theme) =>
        ThemeChoices.FirstOrDefault(c => c.Theme == theme) ?? ThemeChoices[^1]; // System

    private async Task ApplyThemeAsync(ThemeChoice? choice)
    {
        if (choice is null) return; // the chip group cleared its selection; keep the current theme
        var theme = choice.Theme;
        if (theme == _theme.Theme) return;
        await _theme.SetThemeAsync(theme);
        _telemetry.Track(TelemetryEvents.AcctPreferencesUpdated, new Dictionary<string, object?>
        {
            ["setting"] = "theme",
            ["value"] = theme.ToString(),
        });
    }

    private Preferences WithMarketing(Preferences p, ChannelSet marketing) => p with
    {
        Marketing = marketing with { Sms = false }, // marketing SMS is never offered (ACCT-FR-004)
        MarketingConsentAt = (marketing.Push || marketing.Email) && !(p.Marketing.Push || p.Marketing.Email)
            ? _clock.Now
            : p.MarketingConsentAt,
    };

    private async ValueTask SaveAnalyticsAsync(bool on, CancellationToken ct)
    {
        // US-ACCT-06 S2: revoking stops events before anything else is tracked; granting is tracked only once it applies.
        var wasGranted = _consent.IsGranted;
        _consent.Set(on);
        await SaveAsync("analytics", on, p => p with { AnalyticsConsent = on }, ct);
        if (on && !wasGranted) _telemetry.Track(TelemetryEvents.AcctAnalyticsConsentGranted);
    }

    private Task<Preferences> LoadAsync(CancellationToken ct) => _loaded ??= LoadCoreAsync();

    private async Task<Preferences> LoadCoreAsync()
    {
        var cached = await _cache.GetAsync<Preferences>(CacheKey);
        return cached?.Value ?? Preferences.Default;
    }

    private async ValueTask SaveAsync(string setting, bool value, Func<Preferences, Preferences> change, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var current = await LoadAsync(ct);
            var next = change(current);
            if (next == current) return; // the initial value, not a change
            next = next with { UpdatedAt = _clock.Now };
            await _cache.SetAsync(CacheKey, next, ct);
            _loaded = Task.FromResult(next);
            _telemetry.Track(TelemetryEvents.AcctPreferencesUpdated, new Dictionary<string, object?>
            {
                ["setting"] = setting,
                ["value"] = value,
            });
        }
        finally
        {
            _gate.Release();
        }
    }
}

/// <summary>One Appearance chip: the theme, its label and icon glyph. AutomationId <c>Settings.Theme.&lt;Theme&gt;</c>. US-ACCT-06.</summary>
public sealed record ThemeChoice(AppTheme Theme, string Label, string Glyph);
