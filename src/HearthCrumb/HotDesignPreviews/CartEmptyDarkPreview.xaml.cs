using HearthCrumb.Presentation.Carts;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Cart with no lines, dark theme: FeedView NoneTemplate, Cart.Empty + Browse menu (US-CART-02 S5, NFR-A11Y-05).</summary>
[Preview("Empty · Dark", typeof(CartPage))]
public sealed partial class CartEmptyDarkPreview : Preview
{
    public CartEmptyDarkPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewServices.Cart(PreviewCartMode.Empty);
}
