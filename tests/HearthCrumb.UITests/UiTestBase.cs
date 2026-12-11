
namespace HearthCrumb.UITests;

/// <summary>
/// F047: shared base for every area fixture. Launches once per run, then provides the foundation helpers:
/// <see cref="ApplyScenario"/> (through the DevPanel), <see cref="Tap"/>, <see cref="WaitFor"/>, and screenshots.
/// AutomationIds follow the foundation convention &lt;Route&gt;.&lt;Element&gt;[.&lt;key&gt;].
/// Compact vs Expanded runs: Layer 5 sizes the browser/emulator per run (Uno.UITest cannot resize a live window).
/// </summary>
public class UiTestBase
{
    private IApp? _app;

    static UiTestBase()
    {
        AppInitializer.TestEnvironment.AndroidAppName = Constants.AndroidAppName;
        AppInitializer.TestEnvironment.WebAssemblyDefaultUri = Constants.WebAssemblyDefaultUri;
        AppInitializer.TestEnvironment.iOSAppName = Constants.iOSAppName;
        AppInitializer.TestEnvironment.AndroidAppName = Constants.AndroidAppName;
        AppInitializer.TestEnvironment.iOSDeviceNameOrId = Constants.iOSDeviceNameOrId;
        AppInitializer.TestEnvironment.CurrentPlatform = Constants.CurrentPlatform;
        AppInitializer.TestEnvironment.WebAssemblyBrowser = Constants.WebAssemblyBrowser;

#if DEBUG
        AppInitializer.TestEnvironment.WebAssemblyHeadless = false;
#endif

        // Start the app only once, so the tests runs don't restart it
        // and gain some time for the tests.
        AppInitializer.ColdStartApp();
    }

    protected IApp App
    {
        get => _app!;
        private set
        {
            _app = value;
            Uno.UITest.Helpers.Queries.Helpers.App = value;
        }
    }

    [SetUp]
    public void SetUpTest()
    {
        App = AppInitializer.AttachToApp();
    }

    [TearDown]
    public void TearDownTest()
    {
        TakeScreenshot("teardown");
    }

    public FileInfo TakeScreenshot(string stepName)
    {
        var title = $"{TestContext.CurrentContext.Test.Name}_{stepName}"
            .Replace(" ", "_")
            .Replace(".", "_");

        var fileInfo = App.Screenshot(title);

        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(fileInfo.Name);
        if (fileNameWithoutExt != title && fileInfo.DirectoryName != null)
        {
            var destFileName = Path
                .Combine(fileInfo.DirectoryName, title + Path.GetExtension(fileInfo.Name));

            if (File.Exists(destFileName))
            {
                File.Delete(destFileName);
            }

            File.Move(fileInfo.FullName, destFileName);

            TestContext.AddTestAttachment(destFileName, stepName);

            fileInfo = new FileInfo(destFileName);
        }
        else
        {
            TestContext.AddTestAttachment(fileInfo.FullName, stepName);
        }

        return fileInfo;
    }


    protected void WaitFor(string automationId, TimeSpan? timeout = null) =>
        App.WaitForElement(q => q.All().Marked(automationId), timeout: timeout ?? TimeSpan.FromSeconds(10));

    protected void Tap(string automationId)
    {
        WaitFor(automationId);
        App.Tap(q => q.All().Marked(automationId));
    }

    /// <summary>Selects a top-level region in whichever shell control is showing (TabBar on Compact, NavigationView otherwise).</summary>
    protected void SelectRegion(string region)
    {
        var tab = $"Main.Tab.{region}";
        if (App.Query(q => q.All().Marked(tab)).Any(r => r.Rect.Width > 0)) Tap(tab);
        else Tap($"Main.Nav.{region}");
    }

    /// <summary>Opens the DevPanel (7 taps on Account.Version, F035) and applies a named IMockControl scenario.</summary>
    protected void ApplyScenario(string name)
    {
        SelectRegion("Account");
        for (var i = 0; i < 7; i++) Tap("Account.Version");
        Tap($"DevPanel.Scenario.{name}");
        App.Back();
    }
}
