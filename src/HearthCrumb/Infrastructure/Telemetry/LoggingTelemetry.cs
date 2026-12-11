using HearthCrumb.Telemetry;

namespace HearthCrumb.Infrastructure.Telemetry;

/// <summary>
/// F031: writes events to the log, only while analytics consent is granted (NFR-OBS-03). Layer 7 replaces the sink
/// with the production telemetry pipeline; the event names in TelemetryEvents are the contract.
/// </summary>
public sealed class LoggingTelemetry(IAnalyticsConsent consent, ILogger<LoggingTelemetry> logger) : ITelemetry
{
    public void Track(string eventName, IReadOnlyDictionary<string, object?>? properties = null)
    {
        if (!consent.IsGranted) return;
        logger.LogInformation("telemetry {Event} {@Properties}", eventName, properties);
    }

    public void TrackError(string eventName, Exception exception, IReadOnlyDictionary<string, object?>? properties = null)
    {
        // Errors are always logged for diagnostics; only the analytics event depends on consent.
        logger.LogError(exception, "telemetry {Event} {@Properties}", eventName, properties);
    }
}

/// <summary>In-memory consent, on by default (PD-13, DD-08). 006 persists it with the member's preferences.</summary>
public sealed class AnalyticsConsent : IAnalyticsConsent
{
    private volatile bool _granted = true;

    public bool IsGranted => _granted;

    public void Set(bool granted) => _granted = granted;
}
