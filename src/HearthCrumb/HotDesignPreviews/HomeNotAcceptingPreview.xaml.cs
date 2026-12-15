using HearthCrumb.Presentation.Home;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Pickup Store not taking app orders: reason and Choose another store (US-HOME-02 edge case).</summary>
[Preview("Not accepting orders", typeof(HomePage))]
public sealed partial class HomeNotAcceptingPreview : Preview
{
    public HomeNotAcceptingPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewHome.Create(PreviewHomeMode.NotAccepting);
}
