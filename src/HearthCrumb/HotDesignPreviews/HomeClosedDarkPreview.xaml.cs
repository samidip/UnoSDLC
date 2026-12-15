using HearthCrumb.Presentation.Home;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Pickup Store closed, dark theme (NFR-A11Y-05).</summary>
[Preview("Closed · Dark", typeof(HomePage))]
public sealed partial class HomeClosedDarkPreview : Preview
{
    public HomeClosedDarkPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewHome.Create(PreviewHomeMode.Closed);
}
