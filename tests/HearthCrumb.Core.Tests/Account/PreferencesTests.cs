using System.Text.Json;
using HearthCrumb.Models;

namespace HearthCrumb.Core.Tests.Account;

/// <summary>US-ACCT-06: notification and privacy settings (006 data-model "Preferences").</summary>
public class PreferencesTests
{
    [Test]
    public void US_ACCT_06_S1_DefaultsHaveOrderUpdatesOnAndMarketingOff()
    {
        var p = Preferences.Default;

        p.OrderUpdates.Should().Be(new ChannelSet(Push: true, Email: true, Sms: true));
        p.Marketing.Should().Be(new ChannelSet(Push: false, Email: false, Sms: false));
    }

    [Test]
    public void US_ACCT_06_S2_AnalyticsConsentIsOnByDefault() =>
        Preferences.Default.AnalyticsConsent.Should().BeTrue(); // PD-13, research R-08

    [Test]
    public void US_ACCT_06_S3_DevicePreferencesSurviveARoundTripThroughJson()
    {
        // Guests keep Preferences on the device (IOfflineCache stores JSON), so a restart must restore every choice.
        var changed = Preferences.Default with
        {
            Marketing = new ChannelSet(Push: true, Email: false, Sms: false),
            AnalyticsConsent = false,
            UpdatedAt = new DateTimeOffset(2026, 12, 10, 9, 41, 0, TimeSpan.FromHours(-8)),
        };

        var restored = JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(changed));

        restored.Should().Be(changed);
    }
}
