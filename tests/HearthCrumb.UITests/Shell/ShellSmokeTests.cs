namespace HearthCrumb.UITests.Shell;

/// <summary>F036: the app launches into Main with the four regions (Constitution V; AutomationIds Main.Tab.&lt;Region&gt;).</summary>
public class ShellSmokeTests : UiTestBase
{
    private static readonly string[] Regions = ["Home", "Menu", "Orders", "Account"];

    [Test]
    public void Launch_ShowsShell_WithFourRegions()
    {
        WaitFor("Main.Page", TimeSpan.FromSeconds(30));
        WaitFor("Home.Page");
        foreach (var region in Regions)
        {
            App.Query(q => q.All().Marked($"Main.Tab.{region}")).Should().NotBeEmpty($"the {region} tab exists");
            App.Query(q => q.All().Marked($"Main.Nav.{region}")).Should().NotBeEmpty($"the {region} pane item exists");
        }
        TakeScreenshot("shell");
    }

    [Test]
    public void SelectingEachRegion_ShowsItsPage()
    {
        foreach (var region in Regions)
        {
            SelectRegion(region);
            WaitFor($"{region}.Page");
        }
    }

    [Test]
    public void Header_HasStoreChip_AndCartBadge()
    {
        WaitFor("Main.StoreChip");
        WaitFor("CartBadge.Button");
    }

    [Test]
    public void StoreChip_PushesStorePicker_AndBackReturns()
    {
        Tap("Main.StoreChip");
        WaitFor("StorePicker.Page");
        App.Back();
        WaitFor("Main.Page");
    }
}
