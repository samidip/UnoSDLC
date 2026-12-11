namespace HearthCrumb.Telemetry;

/// <summary>Product telemetry seam (Constitution VII). Implementations must honor IAnalyticsConsent (NFR-OBS-03).</summary>
public interface ITelemetry
{
    void Track(string eventName, IReadOnlyDictionary<string, object?>? properties = null);

    void TrackError(string eventName, Exception exception, IReadOnlyDictionary<string, object?>? properties = null);
}

/// <summary>Analytics consent flag. Set by 006 Settings; on by default per PD-13 / DD-08.</summary>
public interface IAnalyticsConsent
{
    bool IsGranted { get; }

    void Set(bool granted);
}
