namespace HearthCrumb.UITests.Menu;

/// <summary>
/// US-MENU-04 See what's available at my store right now (specs/002-menu/spec.md, task T057). Scenarios
/// <c>menu-us04-availability</c> (Elm Street 9:30 AM: butter croissant Sold Out, sourdough Available From 11:00 AM) and
/// <c>menu-us04-sellout-live</c> (cinnamon roll sells out 15 s after applying).
/// </summary>
public class US_MENU_04Tests : MenuTestBase
{
    [Test]
    public void US_MENU_04_S1_StatusShownPerItem()
    {
        ApplyScenario("menu-us04-availability");
        OpenMenu();
        SelectCategory("pastries");
        TextOf("Menu.ItemAvailability.butter-croissant").Should().Be("Sold out");
        TextOf("Menu.ItemAvailability.cinnamon-roll").Should().Be("Only a few left");
        TextOf("Menu.ItemAvailability.almond-croissant").Should().Be("Available");
        SelectCategory("breads");
        TextOf("Menu.ItemAvailability.sourdough-loaf").Should().Be("Available from 11:00 AM");
    }

    [Test]
    public void US_MENU_04_S2_SoldOutBlockedWithAlternative()
    {
        ApplyScenario("menu-us04-availability");
        OpenItem("pastries", "butter-croissant");

        TextOf("ItemDetail.SoldOutNotice").Should().Be("Sold out at Elm Street today.");
        App.Query(q => q.All().Marked("ItemDetail.AddToCart")).First().Enabled.Should().BeFalse();
        WaitFor("ItemDetail.Alternative");
        Tap("ItemDetail.AlternativeItem.pain-au-chocolat");
        TextOf("ItemDetail.Name").Should().Be("Pain au chocolat");
        App.Back();
        App.Back();
    }

    [Test]
    public void US_MENU_04_S3_AvailableFromOffersScheduledPickup()
    {
        // PD-12 (R1): no schedule offer yet; the notice explains and Add states the time. ItemDetail.ScheduleDialog is R2 (US-ORDER-03).
        ApplyScenario("menu-us04-availability");
        OpenItem("breads", "sourdough-loaf");

        WaitFor("ItemDetail.AvailableFromNotice");
        TextOf("ItemDetail.AddToCart").Should().Be("Add to cart from 11:00 AM");
        App.Back();
    }

    [Test]
    public void US_MENU_04_S4_NotOfferedHidden()
    {
        ApplyScenario("menu-baseline");
        OpenMenu();
        SelectCategory("cookies-bars");
        App.Query(q => q.All().Marked("Menu.Item.pistachio-macaron")).Should().BeEmpty();
    }

    [Test]
    public void US_MENU_04_S5_StatusUpdatesWithin60s()
    {
        ApplyScenario("menu-us04-sellout-live");
        OpenMenu();
        SelectCategory("pastries");
        TextOf("Menu.ItemAvailability.cinnamon-roll").Should().Be("Only a few left");
        App.WaitFor(() => TextOf("Menu.ItemAvailability.cinnamon-roll") == "Sold out", timeout: TimeSpan.FromSeconds(60));
    }

    // US_MENU_04_Edge_OfflineStaleNotice: Menu.AvailabilityStaleNotice appears with DevPanel "Offline" on (MockControl.SetOffline);
    // the DevPanel toggle has no UITest helper yet (Layer 5).
}
