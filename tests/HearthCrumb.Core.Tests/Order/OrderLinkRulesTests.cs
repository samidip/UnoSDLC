using HearthCrumb.Models;
using HearthCrumb.Rules;

namespace HearthCrumb.Core.Tests.Order;

/// <summary>US-ORDER-02 S5: the sign-in-free guest status link. ORDER-FR-009.</summary>
public class OrderLinkRulesTests
{
    private const string Token = "gst_a142_Zx9kQ2mN7pL4vR8tW1yB";

    [Test]
    public void US_ORDER_02_S5_HttpsLinkParsesToToken()
    {
        OrderLinkRules.TryParse(new Uri($"https://app.hearthcrumb.example/order-status?t={Token}"), out var link).Should().BeTrue();
        link.Should().Be(new OrderLink(Token, null));
    }

    [Test]
    public void US_ORDER_02_S5_CustomSchemeLinkParses() =>
        OrderLinkRules.TryParse(new Uri($"hearthcrumb://order-status?t={Token}"), out _).Should().BeTrue();

    [TestCase("https://app.hearthcrumb.example/order-status")]
    [TestCase("https://app.hearthcrumb.example/order-status?t=short")]
    [TestCase("https://evil.example/order-status?t=gst_a142_Zx9kQ2mN7pL4vR8tW1yB")]
    [TestCase("https://app.hearthcrumb.example/orders?t=gst_a142_Zx9kQ2mN7pL4vR8tW1yB")]
    [TestCase("http://app.hearthcrumb.example/order-status?t=gst_a142_Zx9kQ2mN7pL4vR8tW1yB")]
    public void US_ORDER_02_S5_InvalidLinksAreRejected(string uri) =>
        OrderLinkRules.TryParse(new Uri(uri), out _).Should().BeFalse();

    [Test]
    public void US_ORDER_02_S5_BuildStatusUriRoundTrips()
    {
        OrderLinkRules.TryParse(OrderLinkRules.BuildStatusUri(Token), out var link).Should().BeTrue();
        link!.StatusToken.Should().Be(Token);
    }
}
