using HearthCrumb.Presentation.Home;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Pickup Store open, dark theme (NFR-A11Y-05).</summary>
[Preview("Open · Dark", typeof(HomePage))]
public sealed partial class HomeOpenDarkPreview : Preview
{
    public HomeOpenDarkPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewHome.Create(PreviewHomeMode.Open);
}
