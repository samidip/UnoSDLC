namespace HearthCrumb.Models;

/// <summary>Which channels a kind of message may use (006 data-model "Preferences"). US-ACCT-06.</summary>
public sealed record ChannelSet(bool Push, bool Email, bool Sms);

/// <summary>
/// Notification and privacy settings (006 data-model, <c>Models/Preferences.cs</c>). US-ACCT-06 S1–S3.
/// Guests keep them on the device; Members sync them through <c>IAccountService</c> (not built yet).
/// </summary>
/// <param name="OrderUpdates">Received, ready for pickup, changes to an Order. All on by default (US-ACCT-06 S1).</param>
/// <param name="Marketing">Offers and news. All off by default; SMS is never offered (ACCT-FR-004).</param>
/// <param name="AnalyticsConsent">Share usage analytics. On by default (PD-13, research R-08).</param>
/// <param name="MarketingConsentAt">When marketing consent was last granted.</param>
/// <param name="UpdatedAt">Last change, for last-write-wins sync (R-12).</param>
public sealed record Preferences(
    ChannelSet OrderUpdates,
    ChannelSet Marketing,
    bool AnalyticsConsent,
    DateTimeOffset? MarketingConsentAt,
    DateTimeOffset UpdatedAt)
{
    /// <summary>US-ACCT-06 S1 defaults: order updates on, marketing off, analytics on.</summary>
    public static Preferences Default { get; } = new(
        OrderUpdates: new ChannelSet(Push: true, Email: true, Sms: true),
        Marketing: new ChannelSet(Push: false, Email: false, Sms: false),
        AnalyticsConsent: true,
        MarketingConsentAt: null,
        UpdatedAt: DateTimeOffset.MinValue);
}
