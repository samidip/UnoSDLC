using HearthCrumb.Data;
using HearthCrumb.Data.Mock;
using Uno.Extensions.Toolkit;

namespace HearthCrumb.Presentation.Dev;

/// <summary>
/// F034 / F048: exposes every IMockControl action so testers, demos and the Uno App MCP can change the mock world by
/// AutomationId (<c>DevPanel.&lt;Action&gt;</c>, area sections <c>DevPanel.&lt;Area&gt;.&lt;Action&gt;</c>).
/// In Api data mode the panel says so and disables itself.
/// </summary>
public partial record DevPanelModel
{
    private readonly IMockControl? _control;
    private readonly IThemeService? _theme;

    public DevPanelModel(IServiceProvider services, IConfiguration config)
    {
        _control = services.GetService<IMockControl>();
        _theme = services.GetService<IThemeService>();
        DataMode = config.GetDataMode().ToString();
        Scenarios = _control?.Scenarios.Select(s => new ScenarioItem(s.Name, s.Area, s.Description)).ToImmutableList()
            ?? ImmutableList<ScenarioItem>.Empty;
    }

    private const string ScenarioStoreTimeZone = "America/Los_Angeles";

    public string DataMode { get; }

    public bool IsMock => _control is not null;

    public IImmutableList<ScenarioItem> Scenarios { get; }

    /// <summary>Human-readable summary of the current overrides. Refreshed after every action.</summary>
    public IState<string> Status => State.Value(this, Describe);

    public IState<bool> Offline => State.Value(this, () => _control?.IsOffline ?? false)
        .ForEach(async (offline, ct) => { _control?.SetOffline(offline); await Refresh(ct); });

    public async ValueTask FreezeMorning(CancellationToken ct) => await SetTime(new TimeOnly(7, 45), ct);

    public async ValueTask FreezeEvening(CancellationToken ct) => await SetTime(new TimeOnly(19, 30), ct);

    public async ValueTask RealTime(CancellationToken ct)
    {
        _control?.SetNow(null);
        await Refresh(ct);
    }

    public async ValueTask FailNext(string area, CancellationToken ct)
    {
        _control?.FailNextRequest(area);
        await Refresh(ct);
    }

    public async ValueTask SetLatency(string seconds, CancellationToken ct)
    {
        _control?.SetLatency(TimeSpan.FromSeconds(double.Parse(seconds, System.Globalization.CultureInfo.InvariantCulture)));
        await Refresh(ct);
    }

    public async ValueTask SignInAsMaya(CancellationToken ct)
    {
        _control?.SignInAs("maya");
        await Refresh(ct);
    }

    public async ValueTask SignOut(CancellationToken ct)
    {
        _control?.SignInAs(null);
        await Refresh(ct);
    }

    public async ValueTask ResetDeviceState(CancellationToken ct)
    {
        if (_control is not null) await _control.ResetDeviceStateAsync(ct);
        // The Appearance choice (US-ACCT-06) is device state too, but IThemeService keeps it outside IOfflineCache.
        if (_theme is not null && _theme.Theme != AppTheme.System) await _theme.SetThemeAsync(AppTheme.System);
        await Offline.UpdateAsync(_ => false, ct);
        await Refresh(ct);
    }

    public async ValueTask ApplyScenario(string name, CancellationToken ct)
    {
        if (_control is not null) await _control.ApplyScenarioAsync(name, ct);
        await Refresh(ct);
    }

    private async ValueTask SetTime(TimeOnly time, CancellationToken ct)
    {
        // Demo times are in the shared scenario store's zone (Elm Street, Seattle), not the device's:
        // "7:45 AM" must mean the bakery is open wherever the tester sits.
        var zone = TimeZoneInfo.FindSystemTimeZoneById(ScenarioStoreTimeZone);
        var storeToday = TimeZoneInfo.ConvertTime(DateTimeOffset.Now, zone);
        var local = new DateTime(storeToday.Year, storeToday.Month, storeToday.Day, time.Hour, time.Minute, 0, DateTimeKind.Unspecified);
        _control?.SetNow(new DateTimeOffset(local, zone.GetUtcOffset(local)));
        await Refresh(ct);
    }

    private ValueTask Refresh(CancellationToken ct) => Status.UpdateAsync(_ => Describe(), ct);

    private string Describe() => _control is null
        ? $"Data mode {DataMode}: mock controls are off."
        : string.Join(" · ",
            $"Data mode {DataMode}",
            _control.NowOverride is { } now ? $"Now {now:ddd HH:mm} (UTC{now:zzz})" : "Real time",
            _control.IsOffline ? "Offline" : "Online",
            $"Latency {_control.Latency.TotalSeconds:0.#} s",
            _control.SignedInMemberId is { } id ? $"Signed in as {id}" : "Guest");
}

public sealed record ScenarioItem(string Name, string Area, string Description)
{
    public string AutomationId => $"DevPanel.Scenario.{Name}";
}
