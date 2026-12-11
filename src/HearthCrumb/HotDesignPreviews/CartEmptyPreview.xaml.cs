using HearthCrumb.Presentation.Carts;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Cart with no lines: FeedView NoneTemplate, Cart.Empty + Browse menu (US-CART-02 S5, HomeCart-States row 1 frame 3).</summary>
[Preview("Empty", typeof(CartPage))]
public sealed partial class CartEmptyPreview : Preview
{
    public CartEmptyPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewServices.Cart(PreviewCartMode.Empty);
}
