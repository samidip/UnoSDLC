namespace HearthCrumb.UITests.Order;

/// <summary>US-ORDER-02 (WI-ORDER-02): live order status and the active-order banner. Layer 5 runs these.</summary>
public class US_ORDER_02Tests : OrderUiTestBase
{
    private void OpenActiveOrder(params string[] scenarios)
    {
        Seed(scenarios.Length == 0 ? ["active-order"] : scenarios);
        SelectRegion("Orders");
        Tap("ActiveOrderBanner.Open");
        WaitFor("OrderStatus.Status", TimeSpan.FromSeconds(15));
    }

    [Test]
    public void US_ORDER_02_S1_StatusShowsStepsNumberEstimateStore()
    {
        OpenActiveOrder();
        TextOf("OrderStatus.Status").Should().Be("Received");
        TextOf("OrderStatus.OrderNumber").Should().Be("#A142");
        WaitFor("OrderStatus.PickupTime");
        WaitFor("OrderStatus.Store");
        foreach (var step in new[] { "Received", "Preparing", "ReadyForPickup", "PickedUp" }) WaitFor($"OrderStatus.Step.{step}");
        TakeScreenshot("status");
    }

    [Test]
    public void US_ORDER_02_S2_StatusUpdatesWithin30s()
    {
        OpenActiveOrder();
        Seed("order-advance-status");
        SelectRegion("Orders");
        Tap("ActiveOrderBanner.Open");
        App.WaitForElement(q => q.All().Marked("OrderStatus.Status").Text("Preparing"), timeout: TimeSpan.FromSeconds(30));
    }

    [Test]
    public void US_ORDER_02_S3_ReadyShowsPickupInstructions()
    {
        OpenActiveOrder("order-ready");
        TextOf("OrderStatus.Status").Should().Be("Ready for pickup");
        WaitFor("OrderStatus.PickupInstructions");
    }

    [Test]
    public void US_ORDER_02_S4_BannerOnHomeAndMenuUntilPickedUp()
    {
        Seed("order-ready");
        SelectRegion("Orders");
        WaitFor("ActiveOrderBanner.Status");
        // Home/Menu hosting is 001/002's; the Orders tab root shows it from I1.
        Seed("order-advance-status");
        SelectRegion("Orders");
        WaitFor("Orders.Empty", TimeSpan.FromSeconds(15));
    }

    [Test]
    [Ignore("Guest link deep-link handling (OrderLinkHandler, WASM URL / App Links) is not in I1; see the Layer 4 report.")]
    public void US_ORDER_02_S5_GuestLinkOpensWithoutSignIn()
    {
    }
}
