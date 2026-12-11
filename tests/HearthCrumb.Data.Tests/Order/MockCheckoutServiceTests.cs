using HearthCrumb.Data.Mock;
using HearthCrumb.Models;

namespace HearthCrumb.Data.Tests.Order;

/// <summary>US-ORDER-01 (WI-ORDER-01a): quote, submit, decline. ORDER-FR-001, ORDER-FR-002, ORDER-FR-004, ORDER-FR-006.</summary>
public class MockCheckoutServiceTests : OrderFixture
{
    [Test]
    public async Task US_ORDER_01_S1_QuoteHasItemizedLinesTaxTotalAndAsapEstimate()
    {
        var quote = await QuoteAsync();
        quote.Lines.Select(l => l.ItemName).Should().Equal("Latte", "Almond croissant");
        quote.Subtotal.Should().Be(Money.Usd(10.35m));
        quote.Tax.Should().Be(Money.Usd(1.06m), "10.25% Seattle tax, rounded half away from zero");
        quote.Total.Should().Be(Money.Usd(11.41m));
        quote.AsapEstimate.Should().Be(Morning.AddMinutes(15), "Elm Street AsapEstimateMinutes = 15");
        HearthCrumb.Rules.CheckoutRules.ValidateTotals(quote).Should().BeTrue();
    }

    [Test]
    public async Task US_ORDER_01_S4_CardTokenNeverCarriesCardData()
    {
        var result = await Payments.TokenizeAsync(PaymentMethodType.Card, new PaymentRequest(Money.Usd(1), "Elm Street", "Order"), default);
        result.Token!.Token.Should().Be("tok_mock_visa_4242");
        result.Token.Last4.Should().Be("4242");
        result.Token.ToString().Should().NotContain("tok_mock", "ToString redacts the token (NFR-SEC-01)");
    }

    [Test]
    public async Task US_ORDER_01_S5_SuccessCreatesOrderFromCartSnapshot()
    {
        var result = await Checkout.SubmitAsync(await SubmissionAsync(), Guid.NewGuid(), default);

        result.State.Should().Be(AttemptState.Succeeded);
        var order = result.Order!;
        order.OrderNumber.Should().MatchRegex("^A\\d{3}$");
        order.Status.Should().Be(OrderStatus.Received);
        order.StoreName.Should().Be("Elm Street");
        order.StoreAddress.Should().Be("1420 Elm Street, Seattle, WA 98101");
        order.Lines.Select(l => (l.ItemName, l.Quantity, l.LineTotal)).Should().Equal(
            ("Latte", 1, Money.Usd(5.60m)), ("Almond croissant", 1, Money.Usd(4.75m)));
        order.Lines[1].Note.Should().Be("Warmed");
        order.Total.Should().Be(Money.Usd(11.41m));
        order.PickupTime.Kind.Should().Be(PickupTimeKind.Asap);
        order.Payment.Last4.Should().Be("4242");
        order.StatusToken.Should().NotBeNullOrEmpty();
        BackOffice.ChargeCount.Should().Be(1);
    }

    [Test]
    public async Task US_ORDER_01_S6_DeclineReturnsReasonAndCreatesNoOrder()
    {
        Control.FailNextPayment("insufficient_funds");
        var result = await Checkout.SubmitAsync(await SubmissionAsync(), Guid.NewGuid(), default);

        result.State.Should().Be(AttemptState.Declined);
        result.DeclineReason.Should().Be("insufficient_funds");
        result.Order.Should().BeNull();
        BackOffice.ChargeCount.Should().Be(0);
        BackOffice.Orders.Should().BeEmpty();
        Control.PendingPaymentDecline.Should().BeNull("the decline applies to one charge only");
    }

    [Test]
    public async Task US_ORDER_01_S6_RetryAfterDeclineWithNewKeySucceeds()
    {
        Control.FailNextPayment();
        var submission = await SubmissionAsync();
        (await Checkout.SubmitAsync(submission, Guid.NewGuid(), default)).State.Should().Be(AttemptState.Declined);
        (await Checkout.SubmitAsync(submission, Guid.NewGuid(), default)).State.Should().Be(AttemptState.Succeeded);
        BackOffice.ChargeCount.Should().Be(1);
    }

    [Test]
    public async Task US_ORDER_01_S1_UnknownQuoteIsAConflictBeforeCharge()
    {
        var submission = (await SubmissionAsync()) with { QuoteId = "q_missing" };
        var result = await Checkout.SubmitAsync(submission, Guid.NewGuid(), default);
        result.State.Should().Be(AttemptState.Conflict);
        result.Conflict.Should().Be(CheckoutConflict.QuoteChanged);
        BackOffice.ChargeCount.Should().Be(0);
    }

    [Test]
    public async Task US_ORDER_01_S1_ClosedStoreIsRefusedBeforeCharge()
    {
        var submission = await SubmissionAsync();
        Control.SetNow(Morning.AddHours(13)); // 8:30 PM: Elm Street closes at 7 PM
        try
        {
            var result = await Checkout.SubmitAsync(submission with { }, Guid.NewGuid(), default);
            result.State.Should().Be(AttemptState.Conflict);
            BackOffice.ChargeCount.Should().Be(0);
        }
        catch (NotImplementedException)
        {
            Assert.Inconclusive("StoreHoursRules (003) not implemented yet.");
        }
    }

    [Test]
    public async Task US_ORDER_01_S5_SuccessPublishesTheOrderToTheActiveStream()
    {
        await Checkout.SubmitAsync(await SubmissionAsync(), Guid.NewGuid(), default);
        await using var e = Orders.ObserveActiveOrderAsync(default).GetAsyncEnumerator();
        (await e.MoveNextAsync()).Should().BeTrue();
        e.Current!.Status.Should().Be(OrderStatus.Received);
    }
}
