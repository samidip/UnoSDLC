namespace HearthCrumb.UITests.Stores;

/// <summary>US-STORE-03: find a store without sharing location (StorePicker manual search). Layer 5 runs these.</summary>
public class US_STORE_03Tests : UiTestBase
{
    private void OpenStorePicker()
    {
        ApplyScenario("default");
        WaitFor("Main.Page", TimeSpan.FromSeconds(30));
        Tap("Main.StoreChip");
        WaitFor("StorePicker.Page");
        WaitFor("StorePicker.List");
    }

    private void SearchFor(string text)
    {
        Tap("StorePicker.SearchBox");
        App.ClearText();
        App.EnterText(text);
        Tap("StorePicker.SearchButton");
    }

    private float Top(string automationId)
    {
        WaitFor(automationId);
        return App.Query(q => q.All().Marked(automationId)).First().Rect.Y;
    }

    [Test]
    public void US_STORE_03_S1_ZipSearchListsStoresByDistanceFromPlace()
    {
        OpenStorePicker();
        SearchFor("98101");
        WaitFor("StorePicker.Store.elm-street.Distance");
        App.Query(q => q.All().Marked("StorePicker.ResultsNote")).First().Text.Should().Contain("98101");
        Top("StorePicker.Store.elm-street").Should().BeLessThan(Top("StorePicker.Store.ballard"));
        TakeScreenshot("zip-98101");
    }

    [Test]
    public void US_STORE_03_S1_NameSearchListsNameMatchFirst()
    {
        OpenStorePicker();
        SearchFor("Ballard");
        WaitFor("StorePicker.Store.ballard");
        App.Query(q => q.All().Marked("StorePicker.Store.elm-street")).Should().BeEmpty();
    }

    [Test]
    public void US_STORE_03_S2_NoMatchesListsAllAlphabeticallyWithNote()
    {
        OpenStorePicker();
        SearchFor("zzzz");
        WaitFor("StorePicker.Store.ballard");
        App.Query(q => q.All().Marked("StorePicker.ResultsNote")).First().Text.Should().Contain("zzzz");
        Top("StorePicker.Store.ballard").Should().BeLessThan(Top("StorePicker.Store.bellevue"));
        TakeScreenshot("no-matches");
    }

    [Test]
    public void US_STORE_03_S3_SeeAllStoresListsEveryStore()
    {
        OpenStorePicker();
        SearchFor("Ballard");
        Tap("StorePicker.SeeAll");
        WaitFor("StorePicker.Store.ballard");
        WaitFor("StorePicker.Store.bellevue");
        App.Query(q => q.All().Marked("StorePicker.ResultsNote")).First().Text.Should().Contain("12");
    }

    [Test]
    public void US_STORE_03_Edge_ErrorShowsRetry()
    {
        ApplyScenario("store-load-fails");
        Tap("Main.StoreChip");
        WaitFor("StorePicker.Error");
        Tap("ErrorState.Retry");
        WaitFor("StorePicker.List");
    }
}
