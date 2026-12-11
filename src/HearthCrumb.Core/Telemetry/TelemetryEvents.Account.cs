namespace HearthCrumb.Telemetry;

/// <summary>Telemetry events for specs/006-customer-account. No personal or payment data.</summary>
public static partial class TelemetryEvents
{
    /// <summary>US-ACCT-06 S1/S2. Properties: setting (orderUpdates.push/…/analytics/theme), value.</summary>
    public const string AcctPreferencesUpdated = "acct_preferences_updated";

    /// <summary>US-ACCT-06 S2. Sent only when consent is granted, after it takes effect. Properties: —.</summary>
    public const string AcctAnalyticsConsentGranted = "acct_analytics_consent_granted";
}
