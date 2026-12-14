using HearthCrumb.Models;
using HearthCrumb.Rules;

namespace HearthCrumb.Core.Tests.Order;

/// <summary>US-ORDER-01 (WI-ORDER-01b): which payment methods are offered, and what a wallet sheet returned. ORDER-FR-004, research R-01.</summary>
public class PaymentMethodRulesTests
{
    [TestCase(PaymentPlatform.Ios, new[] { PaymentMethodType.ApplePay })]
    [TestCase(PaymentPlatform.Android, new[] { PaymentMethodType.GooglePay })]
    [TestCase(PaymentPlatform.WebAssembly, new[] { PaymentMethodType.GooglePay })]
    [TestCase(PaymentPlatform.Desktop, new PaymentMethodType[0])]
    public void US_ORDER_01_S4_WalletsFollowThePlatform(PaymentPlatform platform, PaymentMethodType[] expected) =>
        PaymentMethodRules.WalletsFor(platform).Should().Equal(expected);

    [Test]
    public void US_ORDER_01_S4_CardIsAlwaysOfferedAfterTheWallets()
    {
        PaymentMethodRules.Offered([]).Should().Equal(PaymentMethodType.Card);
        PaymentMethodRules.Offered([PaymentMethodType.GooglePay]).Should().Equal(PaymentMethodType.GooglePay, PaymentMethodType.Card);
        PaymentMethodRules.Offered([PaymentMethodType.Card, PaymentMethodType.GooglePay, PaymentMethodType.ApplePay, PaymentMethodType.GooglePay])
            .Should().Equal(PaymentMethodType.ApplePay, PaymentMethodType.GooglePay, PaymentMethodType.Card);
    }

    [Test]
    public void US_ORDER_01_S4_UnavailableListsTheWalletsNotOffered()
    {
        PaymentMethodRules.Unavailable([PaymentMethodType.Card]).Should().Equal(PaymentMethodType.ApplePay, PaymentMethodType.GooglePay);
        PaymentMethodRules.Unavailable([PaymentMethodType.GooglePay, PaymentMethodType.Card]).Should().Equal(PaymentMethodType.ApplePay);
        PaymentMethodRules.Unavailable([PaymentMethodType.ApplePay, PaymentMethodType.GooglePay, PaymentMethodType.Card]).Should().BeEmpty();
    }

    [Test]
    public void US_ORDER_01_S4_OnlyApplePayAndGooglePayAreWallets()
    {
        PaymentMethodRules.IsWallet(PaymentMethodType.ApplePay).Should().BeTrue();
        PaymentMethodRules.IsWallet(PaymentMethodType.GooglePay).Should().BeTrue();
        PaymentMethodRules.IsWallet(PaymentMethodType.Card).Should().BeFalse();
    }

    [Test]
    public void US_ORDER_01_S5_TokenMeansTheSheetAuthorized() =>
        PaymentMethodRules.Classify(new PaymentTokenResult(new PaymentToken("tok", PaymentMethodType.ApplePay, null, null), false, null))
            .Should().Be(PaymentSheetOutcome.Tokenized);

    [Test]
    public void US_ORDER_01_S6_DismissedSheetIsACancelNotADecline() =>
        PaymentMethodRules.Classify(new PaymentTokenResult(null, true, "wallet_cancelled")).Should().Be(PaymentSheetOutcome.Cancelled);

    [Test]
    public void US_ORDER_01_S6_SheetErrorIsAFailure() =>
        PaymentMethodRules.Classify(new PaymentTokenResult(null, false, "wallet_unavailable")).Should().Be(PaymentSheetOutcome.Failed);
}
