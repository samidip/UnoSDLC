using HearthCrumb.Presentation.Home;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Pickup Store open: hours, ASAP estimate, Start order (US-HOME-02 S1).</summary>
[Preview("Open", typeof(HomePage))]
public sealed partial class HomeOpenPreview : Preview
{
    public HomeOpenPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewHome.Create(PreviewHomeMode.Open);
}
