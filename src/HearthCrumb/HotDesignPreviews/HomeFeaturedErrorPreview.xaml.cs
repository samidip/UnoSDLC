using HearthCrumb.Presentation.Home;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Fresh today failed to load; the store card still works (HOME-FR-010).</summary>
[Preview("Featured error", typeof(HomePage))]
public sealed partial class HomeFeaturedErrorPreview : Preview
{
    public HomeFeaturedErrorPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewHome.Create(PreviewHomeMode.FeaturedError);
}
