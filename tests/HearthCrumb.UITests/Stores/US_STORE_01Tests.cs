namespace HearthCrumb.UITests.Stores;

/// <summary>
/// US-STORE-01: find stores near me (StorePicker with location). Driven by the STORE mock location scenarios
/// (IMockControl.SetLocation), so they run on Desktop too. Layer 5 runs these.
/// </summary>
public class US_STORE_01Tests : UiTestBase
{
    private void OpenStorePicker(string scenario)
    {
        ApplyScenario("default");
        ApplyScenario(scenario);
        WaitFor("Main.Page", TimeSpan.FromSeconds(30));
        Tap("Main.StoreChip");
        WaitFor("StorePicker.Page");
    }

    private string Text(string automationId)
    {
        WaitFor(automationId);
        return App.Query(q => q.All().Marked(automationId)).First().Text;
    }

    private float Top(string automationId)
    {
        WaitFor(automationId);
        return App.Query(q => q.All().Marked(automationId)).First().Rect.Y;
    }

    private bool IsShown(string automationId) =>
        App.Query(q => q.All().Marked(automationId)).Any(r => r.Rect.Width > 0 && r.Rect.Height > 0);

    [Test]
    public void US_STORE_01_S1_GrantedListsNearestFirstWithNameAddressDistanceStatus()
    {
        OpenStorePicker("store-location-seattle");
        WaitFor("StorePicker.List");
        Text("StorePicker.ResultsNote").Should().Contain("near you");
        Text("StorePicker.Store.elm-street.Name").Should().Be("Elm Street");
        Text("StorePicker.Store.elm-street.Address").Should().Contain("Seattle");
        Text("StorePicker.Store.elm-street.Distance").Should().EndWith("mi");
        WaitFor("StorePicker.Store.elm-street.Status");
        Top("StorePicker.Store.elm-street").Should().BeLessThan(Top("StorePicker.Store.pike-place"));
        IsShown("StorePicker.LocationPrompt").Should().BeFalse();
        TakeScreenshot("near-me-seattle");
    }

    [Test]
    public void US_STORE_01_S2_NotDeterminedShowsPrePromptBeforeSystemPromptWithSearchInstead()
    {
        OpenStorePicker("store-location-not-asked");
        WaitFor("StorePicker.LocationPrompt");
        WaitFor("StorePicker.LocationPrompt.SearchInstead");
        TakeScreenshot("pre-prompt");

        Tap("StorePicker.LocationPrompt.UseLocation");
        WaitFor("StorePicker.Store.elm-street.Distance");
        Text("StorePicker.ResultsNote").Should().Contain("near you");
        IsShown("StorePicker.LocationPrompt").Should().BeFalse();
    }

    [Test]
    public void US_STORE_01_S2_SearchInsteadGoesToManualSearchWithoutPrompting()
    {
        OpenStorePicker("store-location-not-asked");
        Tap("StorePicker.LocationPrompt.SearchInstead");
        WaitFor("StorePicker.UseLocationLink");
        IsShown("StorePicker.LocationPrompt").Should().BeFalse();
        IsShown("StorePicker.Store.elm-street.Distance").Should().BeFalse();
    }

    [Test]
    public void US_STORE_01_S3_DeniedGoesStraightToManualSearchWithoutAsking()
    {
        OpenStorePicker("store-location-denied");
        WaitFor("StorePicker.List");
        IsShown("StorePicker.LocationPrompt").Should().BeFalse();
        IsShown("StorePicker.UseLocationLink").Should().BeFalse();

        Tap("StorePicker.SearchBox");
        App.ClearText();
        App.EnterText("98101");
        Tap("StorePicker.SearchButton");
        WaitFor("StorePicker.Store.elm-street.Distance");
        Text("StorePicker.ResultsNote").Should().Contain("Seattle, WA 98101");
        TakeScreenshot("denied-manual-98101");
    }

    [Test]
    public void US_STORE_01_S3_DeniedAtSystemPromptIsNotAskedAgainThisSession()
    {
        OpenStorePicker("store-location-not-asked-will-deny");
        Tap("StorePicker.LocationPrompt.UseLocation");
        WaitFor("StorePicker.List");
        IsShown("StorePicker.UseLocationLink").Should().BeFalse();

        App.Back();
        Tap("Main.StoreChip");
        WaitFor("StorePicker.List");
        IsShown("StorePicker.LocationPrompt").Should().BeFalse();
    }

    [Test]
    public void US_STORE_01_S4_StoreClosingWithin30MinShowsClosingSoon()
    {
        OpenStorePicker("store-location-closing-soon");
        Text("StorePicker.Store.university-district.Status").Should().Contain("Closing soon");
        TakeScreenshot("closing-soon");
    }

    [Test]
    public void US_STORE_01_Edge_ServicesOffShowsHowToEnable()
    {
        OpenStorePicker("store-location-services-off");
        WaitFor("StorePicker.LocationHelp");
        WaitFor("StorePicker.LocationHelp.OpenSettings");
        WaitFor("StorePicker.List");
        TakeScreenshot("services-off");
    }

    [Test]
    public void US_STORE_01_Edge_FarFromStoresShowsNoStoresNearby()
    {
        OpenStorePicker("store-location-far-away");
        Text("StorePicker.ResultsNote").Should().Contain("No stores nearby");
        Top("StorePicker.Store.ballard").Should().BeLessThan(Top("StorePicker.Store.bellevue"));
    }

    [Test]
    public void US_STORE_01_Edge_OfflineShowsLastUpdated()
    {
        OpenStorePicker("store-location-offline");
        WaitFor("StorePicker.Offline");
        Text("StorePicker.ResultsNote").Should().Contain("last known location");
        WaitFor("StorePicker.Store.elm-street.Distance");
        TakeScreenshot("offline-near-me");
    }
}
