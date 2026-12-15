namespace HearthCrumb.UITests.Home;

/// <summary>
/// US-HOME-02 Start an order in one step (specs/001-home/spec.md, task T027). Scenarios: <c>home-us01-elm-street</c> (open, 9:30 AM),
/// <c>home-us01-no-store</c>, <c>home-us02-closed</c>, <c>home-us02-not-accepting</c>, <c>home-us02-offline</c>, <c>home-us02-store-fails</c>.
/// </summary>
public class US_HOME_02Tests : HomeUiTestBase
{
    [Test]
    public void US_HOME_02_S1_OpenStoreShowsNameStatusAndAsapEstimate()
    {
        GivenScenario("home-us01-elm-street");
        TextOf("Home.Store.Name").Should().Be("Elm Street");
        TextOf("Home.Store.Status").Should().StartWith("Open until 7:00");
        TextOf("Home.Store.Estimate").Should().StartWith("Ready in ~15 min");
        IsVisible("Home.Store.NextOpening").Should().BeFalse();
    }

    [Test]
    public void US_HOME_02_S2_StartOrderOpensMenuForPickupStore()
    {
        GivenScenario("home-us01-elm-street");
        Tap("Home.StartOrder");
        WaitFor("Menu.Page");
    }

    [Test]
    public void US_HOME_02_S3_NoStoreStartOrderRoutesThroughStorePickerToMenu()
    {
        GivenScenario("home-us01-no-store");
        Tap("Home.StartOrder");
        WaitFor("StorePicker.Page");
        Tap("StorePicker.Store.elm-street.OrderFromHere");
        WaitFor("Menu.Page");
    }

    [Test]
    public void US_HOME_02_S4_ClosedStoreShowsNextOpeningAndSchedulePickup()
    {
        GivenScenario("home-us02-closed");
        TextOf("Home.Store.Status").Should().Be("Closed");
        TextOf("Home.Store.NextOpening").Should().StartWith("Opens tomorrow at 7:00");
        IsVisible("Home.Store.Estimate").Should().BeFalse();
        IsVisible("Home.StartOrder").Should().BeTrue();
    }

    [Test]
    public void US_HOME_02_S5_SelectingStoreNameOpensStorePicker()
    {
        GivenScenario("home-us01-elm-street");
        Tap("Home.Store");
        WaitFor("StorePicker.Page");
    }

    [Test]
    public void US_HOME_02_Edge_UnavailableStoreShowsReasonAndChooseAnother()
    {
        GivenScenario("home-us02-not-accepting");
        TextOf("Home.Store.UnavailableReason").Should().Contain("Oven maintenance");
        IsVisible("Home.StartOrder").Should().BeFalse();
        Tap("Home.Store.ChooseAnother");
        WaitFor("StorePicker.Page");
    }

    [Test]
    public void US_HOME_02_Edge_OfflineOffersSavedMenu()
    {
        GivenScenario("home-us02-offline");
        WaitFor("Home.Store.Offline");
        IsVisible("Home.Store.Estimate").Should().BeFalse();
        IsVisible("Home.StartOrder").Should().BeTrue();
    }

    [Test]
    public void US_HOME_02_Edge_StoreFailureKeepsStartOrder()
    {
        GivenScenario("home-us02-store-fails");
        WaitFor("Home.Store.Retry");
        IsVisible("Home.StartOrder").Should().BeTrue();
    }
}
