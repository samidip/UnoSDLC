using HearthCrumb.Presentation.Home;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Pickup Store closed: next opening and Schedule pickup (US-HOME-02 S4).</summary>
[Preview("Closed", typeof(HomePage))]
public sealed partial class HomeClosedPreview : Preview
{
    public HomeClosedPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewHome.Create(PreviewHomeMode.Closed);
}
