namespace HearthCrumb.UITests.Carts;

/// <summary>Shared helpers for the Cart (004) UI tests: open the Cart page and read element text.</summary>
public abstract class CartUiTestBase : UiTestBase
{
    protected string TextOf(string automationId, TimeSpan? timeout = null)
    {
        WaitFor(automationId, timeout);
        return App.Query(q => q.All().Marked(automationId)).First().Text;
    }

    protected bool IsShown(string automationId) =>
        App.Query(q => q.All().Marked(automationId)).Any(r => r.Rect.Width > 0 && r.Rect.Height > 0);

    /// <summary>Applies a Cart scenario, then opens the Cart page from the badge.</summary>
    protected void OpenCart(string scenario)
    {
        ApplyScenario(scenario);
        SelectRegion("Home");
        Tap("CartBadge.Button");
        WaitFor("Cart.Page");
    }
}
