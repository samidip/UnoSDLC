namespace HearthCrumb.UITests.Home;

/// <summary>
/// Home (001) UI test helpers (task T003): return to the Home tab, apply a DevPanel scenario and come back, read text and
/// visibility by AutomationId. State comes from the <c>home-us01-*</c> scenarios (Data/ServiceCollectionExtensions.Home.cs).
/// </summary>
public abstract class HomeUiTestBase : UiTestBase
{
    /// <summary>Featured items of the seeded Elm Street scenario, in display order (9:30 AM: butter croissant sold out → hidden).</summary>
    protected static readonly string[] ElmStreetFeatured =
    [
        "gingerbread-cookie", "almond-croissant", "sourdough-loaf", "cinnamon-roll",
        "latte", "flourless-chocolate-cake", "vegan-gf-brownie", "snickerdoodle",
    ];

    /// <summary>Chain-wide featured items (no Pickup Store), in display order.</summary>
    protected static readonly string[] ChainFeatured =
    [
        "almond-croissant", "cinnamon-roll", "sourdough-loaf", "butter-croissant",
        "latte", "flourless-chocolate-cake", "vegan-gf-brownie", "snickerdoodle",
    ];

    protected static string Tile(string menuItemId) => $"Home.Featured.Item.{menuItemId}";

    protected void OpenHome()
    {
        SelectRegion("Home");
        WaitFor("Home.Page");
    }

    /// <summary>Applies a scenario through the DevPanel, then shows Home with its featured section loaded.</summary>
    protected void GivenScenario(string scenario)
    {
        ApplyScenario(scenario);
        OpenHome();
        WaitFor("Home.FeaturedSection");
    }

    protected string TextOf(string automationId)
    {
        WaitFor(automationId);
        return App.Query(q => q.All().Marked(automationId)).First().Text;
    }

    protected bool IsVisible(string automationId) =>
        App.Query(q => q.All().Marked(automationId)).Any(r => r.Rect.Width > 0 && r.Rect.Height > 0);

    protected int VisibleTileCount(IEnumerable<string> candidates) => candidates.Count(id => IsVisible(Tile(id)));
}
