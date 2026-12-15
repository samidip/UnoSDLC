using HearthCrumb.Presentation.Home;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Offline: banner, saved store and Browse saved menu (HOME-FR-011).</summary>
[Preview("Offline", typeof(HomePage))]
public sealed partial class HomeOfflinePreview : Preview
{
    public HomeOfflinePreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewHome.Create(PreviewHomeMode.Offline);
}
