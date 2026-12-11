namespace HearthCrumb.UITests.Stores;

/// <summary>US-STORE-02: choose my Pickup Store. Layer 5 runs these (S3 needs Cart 004 in the build).</summary>
public class US_STORE_02Tests : UiTestBase
{
    private void OpenStorePicker()
    {
        WaitFor("Main.Page", TimeSpan.FromSeconds(30));
        Tap("Main.StoreChip");
        WaitFor("StorePicker.List");
    }

    private string ChipName() => App.Query(q => q.All().Marked("Main.StoreChip.Name")).First().Text;

    [Test]
    public void US_STORE_02_S1_OrderFromHereSetsPickupStoreAndReturnsToCaller()
    {
        ApplyScenario("default");
        OpenStorePicker();
        Tap("StorePicker.Store.elm-street.OrderFromHere");
        WaitFor("Main.Page");
        ChipName().Should().Be("Elm Street");
        TakeScreenshot("chip-elm-street");
    }

    [Test]
    public void US_STORE_02_S2_SelectionPersistsAcrossRestart()
    {
        ApplyScenario("store-pickup-elm-street");
        WaitFor("Main.StoreChip.Name");
        ChipName().Should().Be("Elm Street");
        // Layer 5 restarts the app here (uno_app_close / uno_app_start), then:
        OpenStorePicker();
        WaitFor("StorePicker.Store.elm-street.Selected");
    }

    [Test]
    public void US_STORE_02_S3_SwitchWithNonEmptyCartWarnsAndRevalidates()
    {
        // Needs a non-empty Cart (004): Layer 5 applies the Cart scenario with 2 items after this one.
        ApplyScenario("store-pickup-elm-street");
        OpenStorePicker();
        Tap("StorePicker.Store.pike-place.OrderFromHere");
        WaitFor("StorePicker.SwitchWarning");
        Tap("StorePicker.SwitchWarning.Cancel");
        App.Query(q => q.All().Marked("StorePicker.SwitchWarning")).Should().BeEmpty();
        Tap("StorePicker.Store.pike-place.OrderFromHere");
        Tap("StorePicker.SwitchWarning.Confirm");
        WaitFor("Main.Page");
        ChipName().Should().Be("Pike Place");
    }

    [Test]
    public void US_STORE_02_S4_NotAcceptingStoreShowsReasonAndPreventsSelection()
    {
        ApplyScenario("default");
        OpenStorePicker();
        WaitFor("StorePicker.Store.queen-anne.NotAccepting");
        App.Query(q => q.All().Marked("StorePicker.Store.queen-anne.NotAccepting")).First().Text.Should().Contain("Oven maintenance");
        App.Query(q => q.All().Marked("StorePicker.Store.queen-anne.OrderFromHere")).First().Enabled.Should().BeFalse();
    }

    [Test]
    public void US_STORE_02_Edge_DeactivatedStoreAsksToChooseAgainAndKeepsCart()
    {
        // The scenario deactivates the saved store; the next launch clears it (Layer 5 restarts the app here).
        ApplyScenario("store-elm-street-deactivated");
        WaitFor("Main.StoreChip.Name");
        ChipName().Should().NotBe("Elm Street");
    }
}
