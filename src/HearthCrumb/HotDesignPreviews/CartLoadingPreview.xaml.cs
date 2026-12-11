using HearthCrumb.Presentation.Carts;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Cart while revalidating: FeedView ProgressTemplate, Cart.Progress (home-cart.md States).</summary>
[Preview("Loading", typeof(CartPage))]
public sealed partial class CartLoadingPreview : Preview
{
    public CartLoadingPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewServices.Cart(PreviewCartMode.Loading);
}
