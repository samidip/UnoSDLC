namespace HearthCrumb.Telemetry;

/// <summary>Telemetry events for specs/006-customer-account. No personal or payment data.</summary>
public static partial class TelemetryEvents
{
    /// <summary>US-ACCT-06 S1/S2. Properties: setting (orderUpdates.push/…/analytics/theme), value.</summary>
    public const string AcctPreferencesUpdated = "acct_preferences_updated";

    /// <summary>US-ACCT-06 S2. Sent only when consent is granted, after it takes effect. Properties: —.</summary>
    public const string AcctAnalyticsConsentGranted = "acct_analytics_consent_granted";
}

/// <summary>US-ACCT-01 sign-up events (006 ui-contract "SignUp", "Account"). No email, name or MemberId (constitution VII).</summary>
public static partial class TelemetryEvents
{
    /// <summary>US-ACCT-01. Properties: method (email|apple|google), source (account|guest_order).</summary>
    public const string AcctSignupStarted = "acct_signup_started";

    /// <summary>US-ACCT-01, SC-ACCT-003 (duration), SC-ACCT-002 numerator (source=guest_order). Properties: method, source, duration_ms.</summary>
    public const string AcctSignupCompleted = "acct_signup_completed";

    /// <summary>US-ACCT-01. Properties: method, reason (email_unavailable|network|failed).</summary>
    public const string AcctSignupFailed = "acct_signup_failed";

    /// <summary>ACCT-FR-002: the Account hub's Resend verification. Properties: —.</summary>
    public const string AcctVerificationResent = "acct_verification_resent";
}
