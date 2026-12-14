namespace HearthCrumb.UITests.Order;

/// <summary>
/// US-ORDER-01: Guest checkout for ASAP pickup with a card (WI-ORDER-01a) or Apple Pay / Google Pay (WI-ORDER-01b).
/// Desktop offers card only by default (research R-01); the "order-wallet*" DevPanel scenarios force the wallets. Layer 5 runs these.
/// </summary>
public class US_ORDER_01Tests : OrderUiTestBase
{
    [Test]
    public void US_ORDER_01_S1_CheckoutShowsStoreTimeContactPaymentTotal()
    {
        OpenCheckout();
        TextOf("Checkout.Store").Should().NotBeNull();
        WaitFor("Checkout.AsapEstimate");
        WaitFor("Checkout.PickupTime.Asap");
        WaitFor("Checkout.PickupTime.Schedule"); // shown disabled in R1 (PD-12)
        WaitFor("Checkout.Contact.Name");
        WaitFor("Checkout.PaymentMethod.Card");
        WaitFor("Checkout.Subtotal");
        WaitFor("Checkout.Tax");
        TextOf("Checkout.Total").Should().StartWith("$");
        TakeScreenshot("checkout");
    }

    [Test]
    public void US_ORDER_01_S2_GuestContactRequiredAndValidated()
    {
        OpenCheckout();
        EnterGuestContact(phone: "(206) 555-01");
        Tap("Checkout.PlaceOrder");
        TextOf("Checkout.Contact.Phone.Error").Should().Contain("10-digit");
        App.Query(q => q.All().Marked("OrderConfirmation.Page")).Should().BeEmpty();
    }

    [Test]
    public void US_ORDER_01_S4_SupportedPaymentMethodsOffered()
    {
        OpenCheckout();
        WaitFor("Checkout.PaymentMethod.Card");
        WaitFor("Checkout.CardHost");
    }

    [Test]
    public void US_ORDER_01_S4_WalletsOfferedWhenAvailable()
    {
        OpenCheckout("order-wallets-all");
        WaitFor("Checkout.PaymentMethod.ApplePay");
        WaitFor("Checkout.PaymentMethod.GooglePay");
        WaitFor("Checkout.PaymentMethod.Card");
        TakeScreenshot("checkout-wallets");
    }

    [Test]
    public void US_ORDER_01_S4_NoWalletShowsCardOnly()
    {
        OpenCheckout("order-wallets-none");
        WaitFor("Checkout.PaymentMethod.Card");
        App.Query(q => q.All().Marked("Checkout.PaymentMethod.ApplePay")).Should().BeEmpty();
        App.Query(q => q.All().Marked("Checkout.PaymentMethod.GooglePay")).Should().BeEmpty();
    }

    [Test]
    public void US_ORDER_01_S5_SuccessShowsConfirmation()
    {
        OpenCheckout();
        EnterGuestContact();
        Tap("Checkout.PlaceOrder");
        WaitFor("OrderConfirmation.OrderNumber", TimeSpan.FromSeconds(15));
        TextOf("OrderConfirmation.OrderNumber").Should().MatchRegex("^#A\\d+$");
        WaitFor("OrderConfirmation.Total");
        WaitFor("OrderConfirmation.PickupTime");
        WaitFor("OrderConfirmation.StoreAddress");
        WaitFor("OrderConfirmation.TrackOrder");
        TakeScreenshot("confirmation");
    }

    [TestCase("Checkout.PaymentMethod.ApplePay")]
    [TestCase("Checkout.PaymentMethod.GooglePay")]
    public void US_ORDER_01_S5_WalletSuccessShowsConfirmation(string walletButton)
    {
        OpenCheckout("order-wallets-all");
        EnterGuestContact();
        Tap(walletButton);
        WaitFor("OrderConfirmation.OrderNumber", TimeSpan.FromSeconds(15));
        TextOf("OrderConfirmation.OrderNumber").Should().MatchRegex("^#A\\d+$");
        WaitFor("OrderConfirmation.TrackOrder");
    }

    [Test]
    public void US_ORDER_01_S2_WalletStillRequiresGuestContact()
    {
        OpenCheckout("order-wallets-all");
        Tap("Checkout.PaymentMethod.GooglePay");
        WaitFor("Checkout.Contact.Name.Error");
        App.Query(q => q.All().Marked("OrderConfirmation.Page")).Should().BeEmpty();
    }

    [Test]
    public void US_ORDER_01_S6_WalletDeclineShowsReasonAndKeepsCart()
    {
        OpenCheckout("order-wallet-decline-next");
        EnterGuestContact();
        Tap("Checkout.PaymentMethod.ApplePay");
        TextOf("Checkout.Error").Should().Contain("Apple Pay");
        WaitFor("Checkout.ChooseOtherMethod");
        WaitFor("Checkout.PaymentMethod.ApplePay"); // the wallet stays offered
        Tap("Checkout.Retry"); // retries with Apple Pay
        WaitFor("OrderConfirmation.OrderNumber", TimeSpan.FromSeconds(15));
    }

    [Test]
    public void US_ORDER_01_S6_DismissedWalletSheetKeepsCheckout()
    {
        OpenCheckout("order-wallet-cancel-next");
        EnterGuestContact();
        Tap("Checkout.PaymentMethod.GooglePay");
        WaitFor("Checkout.PlaceOrder");
        App.Query(q => q.All().Marked("Checkout.Error")).Should().BeEmpty();
        App.Query(q => q.All().Marked("OrderConfirmation.Page")).Should().BeEmpty();
        Tap("Checkout.PaymentMethod.GooglePay");
        WaitFor("OrderConfirmation.OrderNumber", TimeSpan.FromSeconds(15));
    }

    [Test]
    public void US_ORDER_01_S6_DeclineShowsReasonAndKeepsCart()
    {
        OpenCheckout("order-decline-next-payment");
        EnterGuestContact();
        Tap("Checkout.PlaceOrder");
        TextOf("Checkout.Error").Should().NotBeNull();
        WaitFor("Checkout.Retry");
        WaitFor("Checkout.ChooseOtherMethod");
        Tap("Checkout.Retry");
        WaitFor("OrderConfirmation.OrderNumber", TimeSpan.FromSeconds(15));
    }

    [Test]
    public void US_ORDER_01_S7_DoubleSubmitCreatesOneOrder()
    {
        OpenCheckout("order-drop-next-submit");
        EnterGuestContact();
        App.Tap(q => q.All().Marked("Checkout.PlaceOrder"));
        App.Tap(q => q.All().Marked("Checkout.PlaceOrder"));
        // The lost response is resolved by idempotency key: one confirmation, one Order.
        WaitFor("OrderConfirmation.OrderNumber", TimeSpan.FromSeconds(15));
        App.Back();
        SelectRegion("Orders");
        App.Query(q => q.All().Marked("ActiveOrderBanner.Open")).Should().HaveCount(1);
    }
}
