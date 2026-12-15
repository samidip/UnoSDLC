using HearthCrumb.Presentation.Home;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Every section loading (HOME-FR-010).</summary>
[Preview("Loading", typeof(HomePage))]
public sealed partial class HomeLoadingPreview : Preview
{
    public HomeLoadingPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewHome.Create(PreviewHomeMode.Loading);
}
