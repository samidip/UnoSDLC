using HearthCrumb.Presentation.Carts;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Cart on the app's current (Mock-mode) Cart: FeedView ValueTemplate. Add items in the app first to see lines.</summary>
[Preview("With items", typeof(CartPage))]
public sealed partial class CartValuePreview : Preview
{
    public CartValuePreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewServices.CartFromApp();
}
