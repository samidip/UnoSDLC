namespace HearthCrumb.UITests.Menu;

/// <summary>Menu (002) UI test helpers: open the Menu, open an item, read text by AutomationId.</summary>
public abstract class MenuTestBase : UiTestBase
{
    protected void OpenMenu()
    {
        SelectRegion("Menu");
        WaitFor("Menu.Page");
    }

    protected void SelectCategory(string categoryId) => Tap($"Menu.Category.{categoryId}");

    protected void OpenItem(string categoryId, string menuItemId)
    {
        OpenMenu();
        SelectCategory(categoryId);
        Tap($"Menu.Item.{menuItemId}");
        WaitFor("ItemDetail.Page");
    }

    protected string TextOf(string automationId)
    {
        WaitFor(automationId);
        return App.Query(q => q.All().Marked(automationId)).First().Text;
    }

    protected bool IsVisible(string automationId) =>
        App.Query(q => q.All().Marked(automationId)).Any(r => r.Rect.Width > 0 && r.Rect.Height > 0);

    protected bool IsCompact => IsVisible("Main.TabBar");
}
