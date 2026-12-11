namespace HearthCrumb.Data.Mock;

/// <summary>
/// Changes the mock world for tests, demos and the DevPanel (F014, F039). Partial per area:
/// each spec adds its members in IMockControl.&lt;Area&gt;.cs and MockControl.&lt;Area&gt;.cs.
/// </summary>
public partial interface IMockControl
{
    /// <summary>Raised after any change, so DevPanel and mock services can refresh.</summary>
    event EventHandler? Changed;

    DateTimeOffset? NowOverride { get; }

    bool IsOffline { get; }

    TimeSpan Latency { get; }

    string? SignedInMemberId { get; }

    IReadOnlyList<MockScenario> Scenarios { get; }

    /// <summary>Freezes the mock clock at <paramref name="now"/>; null returns to real time.</summary>
    void SetNow(DateTimeOffset? now);

    void SetOffline(bool offline);

    /// <summary>The next mock request in <paramref name="area"/> (HOME, MENU, STORE, CART, ORDER, ACCT, or * for any) fails.</summary>
    void FailNextRequest(string area);

    void SetLatency(TimeSpan latency);

    /// <summary>Clears durable device state (offline cache, Pickup Store, Guest Cart) and every override.</summary>
    ValueTask ResetDeviceStateAsync(CancellationToken ct = default);

    /// <summary>Signs in as a seeded member, or signs out with null.</summary>
    void SignInAs(string? memberId);

    ValueTask ApplyScenarioAsync(string name, CancellationToken ct = default);
}

/// <summary>A named world state. Each area registers its scenarios in DI (<c>services.AddSingleton(new MockScenario(...))</c>).</summary>
public sealed record MockScenario(string Name, string Area, string Description, Func<MockControl, CancellationToken, ValueTask> Apply);

/// <summary>Thrown by mock services for a simulated failure.</summary>
public sealed class MockFailureException(string message) : Exception(message);
