using HearthCrumb.Presentation.Home;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>No Pickup Store: choose-store prompt and chain-wide tiles (US-HOME-02 S3, US-HOME-01 S3).</summary>
[Preview("No store (Guest)", typeof(HomePage))]
public sealed partial class HomeNoStorePreview : Preview
{
    public HomeNoStorePreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewHome.Create(PreviewHomeMode.NoStore);
}
