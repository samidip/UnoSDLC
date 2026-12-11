using HearthCrumb.Presentation.Carts;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Cart while revalidating, dark theme: FeedView ProgressTemplate, Cart.Progress (home-cart.md States, NFR-A11Y-05).</summary>
[Preview("Loading · Dark", typeof(CartPage))]
public sealed partial class CartLoadingDarkPreview : Preview
{
    public CartLoadingDarkPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewServices.Cart(PreviewCartMode.Loading);
}
