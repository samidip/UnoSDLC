namespace HearthCrumb.UITests.Order;

/// <summary>Order UI test helpers: a seeded Cart at Elm Street at 7:45 AM, then Checkout. US-ORDER-01, US-ORDER-02.</summary>
public abstract class OrderUiTestBase : UiTestBase
{
    /// <summary>Applies scenarios in order inside one DevPanel visit, freezing the clock at 7:45 AM so Elm Street is open.</summary>
    protected void Seed(params string[] scenarios)
    {
        SelectRegion("Account");
        for (var i = 0; i < 7; i++) Tap("Account.Version");
        foreach (var name in scenarios) Tap($"DevPanel.Scenario.{name}");
        Tap("DevPanel.SetNow.Morning");
        App.Back();
    }

    /// <summary>Cart (004 "cart-with-items") → Checkout.</summary>
    protected void OpenCheckout(params string[] extraScenarios)
    {
        Seed(["cart-with-items", .. extraScenarios]);
        Tap("CartBadge.Button");
        Tap("Cart.Checkout");
        WaitFor("Checkout.PlaceOrder", TimeSpan.FromSeconds(15));
    }

    protected void EnterGuestContact(string name = "Rosa Alvarez", string email = "rosa.alvarez@example.com", string phone = "(206) 555-0187")
    {
        App.EnterText(q => q.All().Marked("Checkout.Contact.Name"), name);
        App.EnterText(q => q.All().Marked("Checkout.Contact.Email"), email);
        App.EnterText(q => q.All().Marked("Checkout.Contact.Phone"), phone);
    }

    protected string TextOf(string automationId)
    {
        WaitFor(automationId);
        return App.Query(q => q.All().Marked(automationId)).First().Text;
    }
}
