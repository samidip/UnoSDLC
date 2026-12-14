using HearthCrumb.Data.Mock;
using HearthCrumb.Models;

namespace HearthCrumb.Data.Tests.Order;

/// <summary>
/// US-ORDER-01 (WI-ORDER-01b): Apple Pay and Google Pay in the mock processor: availability per platform (research R-01),
/// DevPanel overrides, a dismissed sheet, a declined wallet charge, idempotent wallet submit. ORDER-FR-004, ORDER-FR-005.
/// </summary>
public class MockWalletPaymentTests : OrderFixture
{
    private static PaymentRequest Request => new(Money.Usd(11.41m), "Elm Street", "Order");

    [Test]
    public async Task US_ORDER_01_S4_DesktopOffersCardOnlyByDefault() =>
        (await Payments.GetAvailableMethodsAsync(default)).Should().Equal(PaymentMethodType.Card);

    [TestCase(PaymentPlatform.Ios, PaymentMethodType.ApplePay)]
    [TestCase(PaymentPlatform.Android, PaymentMethodType.GooglePay)]
    [TestCase(PaymentPlatform.WebAssembly, PaymentMethodType.GooglePay)]
    public async Task US_ORDER_01_S4_WalletOfferedOnSupportedPlatform(PaymentPlatform platform, PaymentMethodType wallet)
    {
        var payments = new MockPaymentService(Control, new PaymentDevice(platform));
        (await payments.GetAvailableMethodsAsync(default)).Should().Equal(wallet, PaymentMethodType.Card);
    }

    [Test]
    public async Task US_ORDER_01_S4_DevPanelCanOfferBothWalletsOrNone()
    {
        await Control.ApplyScenarioAsync("order-wallets-all");
        (await Payments.GetAvailableMethodsAsync(default))
            .Should().Equal(PaymentMethodType.ApplePay, PaymentMethodType.GooglePay, PaymentMethodType.Card);

        var android = new MockPaymentService(Control, new PaymentDevice(PaymentPlatform.Android));
        await Control.ApplyScenarioAsync("order-wallets-none");
        (await android.GetAvailableMethodsAsync(default)).Should().Equal(PaymentMethodType.Card);
    }

    [Test]
    public async Task US_ORDER_01_S4_DeviceResetReturnsToThePlatformDefault()
    {
        Control.SetAvailableWallets([PaymentMethodType.ApplePay, PaymentMethodType.GooglePay]);
        await Control.ResetDeviceStateAsync();
        (await Payments.GetAvailableMethodsAsync(default)).Should().Equal(PaymentMethodType.Card);
    }

    [Test]
    public async Task US_ORDER_01_S4_UnavailableWalletIsRefusedWithoutAToken()
    {
        var result = await Payments.TokenizeAsync(PaymentMethodType.ApplePay, Request, default);
        result.Token.Should().BeNull();
        result.Cancelled.Should().BeFalse();
        result.ErrorCode.Should().Be("wallet_unavailable");
    }

    [TestCase(PaymentMethodType.ApplePay, "tok_mock_applepay")]
    [TestCase(PaymentMethodType.GooglePay, "tok_mock_googlepay")]
    public async Task US_ORDER_01_S5_WalletPaymentCreatesOrderPaidByThatWallet(PaymentMethodType wallet, string expectedToken)
    {
        await Control.ApplyScenarioAsync("order-wallets-all");
        var quote = await QuoteAsync();
        var token = await Payments.TokenizeAsync(wallet, Request, default);
        token.Token!.Token.Should().Be(expectedToken);
        token.Token.ToString().Should().NotContain("tok_mock", "ToString redacts the token (NFR-SEC-01)");

        var result = await Checkout.SubmitAsync(Submission(quote, token.Token), Guid.NewGuid(), default);

        result.State.Should().Be(AttemptState.Succeeded);
        result.Order!.Payment.Method.Should().Be(wallet);
        result.Order.Total.Should().Be(quote.Total);
        BackOffice.ChargeCount.Should().Be(1);
    }

    [Test]
    public async Task US_ORDER_01_S6_DismissedWalletSheetIsCancelledAndChargesNothing()
    {
        await Control.ApplyScenarioAsync("order-wallet-cancel-next");

        var first = await Payments.TokenizeAsync(PaymentMethodType.GooglePay, Request, default);
        first.Cancelled.Should().BeTrue();
        first.Token.Should().BeNull();
        first.ErrorCode.Should().Be("wallet_cancelled");
        BackOffice.ChargeCount.Should().Be(0);

        // One-shot: the next sheet authorizes.
        (await Payments.TokenizeAsync(PaymentMethodType.GooglePay, Request, default)).Token.Should().NotBeNull();
    }

    [Test]
    public async Task US_ORDER_01_S6_CardIsNeverCancelledByTheWalletControl()
    {
        Control.CancelNextWalletPayment();
        (await Payments.TokenizeAsync(PaymentMethodType.Card, Request, default)).Token.Should().NotBeNull();
        Control.CancelNextWallet.Should().BeTrue("the pending cancel is kept for the next wallet sheet");
    }

    [Test]
    public async Task US_ORDER_01_S6_DeclinedWalletChargeReturnsReasonAndCreatesNoOrder()
    {
        await Control.ApplyScenarioAsync("order-wallet-decline-next");
        var quote = await QuoteAsync();
        var token = await Payments.TokenizeAsync(PaymentMethodType.ApplePay, Request, default);

        var result = await Checkout.SubmitAsync(Submission(quote, token.Token!), Guid.NewGuid(), default);

        result.State.Should().Be(AttemptState.Declined);
        result.DeclineReason.Should().Be("card_declined");
        result.Order.Should().BeNull();
        BackOffice.ChargeCount.Should().Be(0);

        // Retry with a new key (CheckoutRules.NextAttempt) and the same wallet: exactly one charge.
        var retry = await Checkout.SubmitAsync(Submission(quote, (await Payments.TokenizeAsync(PaymentMethodType.ApplePay, Request, default)).Token!),
            Guid.NewGuid(), default);
        retry.State.Should().Be(AttemptState.Succeeded);
        BackOffice.ChargeCount.Should().Be(1);
    }

    [Test]
    public async Task US_ORDER_01_S7_WalletSubmitTwiceWithOneKeyCreatesOneOrder()
    {
        await Control.ApplyScenarioAsync("order-wallets-all");
        var quote = await QuoteAsync();
        var token = (await Payments.TokenizeAsync(PaymentMethodType.GooglePay, Request, default)).Token!;
        var key = Guid.NewGuid();

        var first = await Checkout.SubmitAsync(Submission(quote, token), key, default);
        var second = await Checkout.SubmitAsync(Submission(quote, token), key, default);

        second.Replayed.Should().BeTrue();
        second.Order!.OrderId.Should().Be(first.Order!.OrderId);
        BackOffice.ChargeCount.Should().Be(1);
    }

    private static OrderSubmission Submission(CheckoutQuote quote, PaymentToken token) =>
        new(quote.QuoteId, new CustomerContact("Rosa Alvarez", "rosa@example.com", "+12065550187"),
            PickupTime.Asap(quote.AsapEstimate), FulfillmentMethod.Pickup, null, token);
}
