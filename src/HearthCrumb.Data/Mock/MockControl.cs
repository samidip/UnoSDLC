using HearthCrumb.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Mock;

/// <summary>Foundation members of the mock control. Area members live in MockControl.&lt;Area&gt;.cs.</summary>
/// <remarks>
/// The offline cache is resolved lazily: OfflineCache needs IClock, and in Mock mode IClock is MockClock, which needs
/// this control. Taking IOfflineCache in the constructor would be a DI cycle.
/// </remarks>
public sealed partial class MockControl(IServiceProvider services, IEnumerable<MockScenario> scenarios) : IMockControl
{
    public const string AnyArea = "*";

    private readonly HashSet<string> _failNext = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _gate = new();

    public event EventHandler? Changed;

    public DateTimeOffset? NowOverride { get; private set; }

    public bool IsOffline { get; private set; }

    public TimeSpan Latency { get; private set; }

    public string? SignedInMemberId { get; private set; }

    public IReadOnlyList<MockScenario> Scenarios { get; } =
        [new MockScenario("default", AnyArea, "Fresh install: no overrides, no device state", (c, ct) => c.ResetDeviceStateAsync(ct)), .. scenarios];

    public void SetNow(DateTimeOffset? now) => Update(() => NowOverride = now);

    public void SetOffline(bool offline) => Update(() => IsOffline = offline);

    public void FailNextRequest(string area) => Update(() => _failNext.Add(area));

    public void SetLatency(TimeSpan latency) => Update(() => Latency = latency < TimeSpan.Zero ? TimeSpan.Zero : latency);

    public void SignInAs(string? memberId) => Update(() => SignedInMemberId = memberId);

    public async ValueTask ResetDeviceStateAsync(CancellationToken ct = default)
    {
        await services.GetRequiredService<IOfflineCache>().ClearAsync(ct);
        Update(() =>
        {
            NowOverride = null;
            IsOffline = false;
            Latency = TimeSpan.Zero;
            SignedInMemberId = null;
            _failNext.Clear();
            ResetAreas();
        });
    }

    public async ValueTask ApplyScenarioAsync(string name, CancellationToken ct = default)
    {
        var scenario = Scenarios.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"Unknown mock scenario '{name}'", nameof(name));
        await scenario.Apply(this, ct);
    }

    /// <summary>
    /// Call at the start of every mock service request: applies latency, then throws for offline
    /// or a pending FailNextRequest in <paramref name="area"/>.
    /// </summary>
    public async ValueTask SimulateRequestAsync(string area, CancellationToken ct = default)
    {
        if (Latency > TimeSpan.Zero) await Task.Delay(Latency, ct);
        if (IsOffline) throw new MockFailureException("Offline (mock)");
        bool fail;
        lock (_gate)
        {
            fail = _failNext.Remove(area) || _failNext.Remove(AnyArea);
        }
        if (fail) throw new MockFailureException($"Simulated failure in {area} (mock)");
    }

    /// <summary>Areas reset their own overrides here (implement <c>partial void Reset&lt;Area&gt;()</c>).</summary>
    private void ResetAreas()
    {
        ResetHome();
        ResetMenu();
        ResetStores();
        ResetCart();
        ResetOrder();
        ResetAccount();
    }

    partial void ResetHome();
    partial void ResetMenu();
    partial void ResetStores();
    partial void ResetCart();
    partial void ResetOrder();
    partial void ResetAccount();

    /// <summary>Applies a change and raises <see cref="Changed"/>. Area members use this too.</summary>
    internal void Update(Action change)
    {
        lock (_gate)
        {
            change();
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
