namespace HearthCrumb.UITests.Carts;

/// <summary>
/// US-CART-03 "Keep my cart between visits and devices" (CART-FR-007..010). Scenarios: <c>cart-with-items</c> (persistence),
/// <c>cart-remote-change</c>, <c>cart-sign-in-merge</c>, <c>cart-expired</c>. Remote changes arrive by the 5 s poll (SC: within 10 s).
/// </summary>
public class US_CART_03Tests : CartUiTestBase
{
    [Test]
    public void US_CART_03_S1_CartSurvivesLeavingTheCartPage()
    {
        // Restart persistence is covered by MockCartPersistenceTests (Uno.UITest attaches to one app instance).
        OpenCart("cart-with-items");
        App.Back();
        SelectRegion("Menu");
        SelectRegion("Home");
        TextOf("CartBadge.Count").Should().Be("5");
    }

    [Test]
    public void US_CART_03_S2_RemoteChangeArrivesWithin10Seconds()
    {
        OpenCart("cart-remote-change");

        TextOf("Cart.Line.cinnamon-roll.Quantity", TimeSpan.FromSeconds(10)).Should().Be("2");
        TextOf("Cart.SyncStatus").Should().StartWith("Synced across your devices");
    }

    [Test]
    public void US_CART_03_S3_SignInMergesGuestCart()
    {
        ApplyScenario("cart-sign-in-merge");
        SelectRegion("Home");

        WaitFor("CartNoticeHost.Notice"); // "We merged your carts"
        Tap("CartNoticeHost.ViewCart");
        WaitFor("Cart.Page");
        TextOf("Cart.Line.latte.Quantity").Should().Be("3");
        TextOf("Cart.Line.almond-croissant.Quantity").Should().Be("3");
        TextOf("Cart.Line.sourdough-loaf.Quantity").Should().Be("1");
        WaitFor("Cart.Notice.Merged");
    }

    [Test]
    public void US_CART_03_S4_ExpiredCartIsClearedWithNotice()
    {
        OpenCart("cart-expired");

        WaitFor("Cart.Notice.Expired");
        WaitFor("Cart.Empty");
    }
}
