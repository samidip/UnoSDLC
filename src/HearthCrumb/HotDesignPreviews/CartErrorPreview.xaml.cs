using HearthCrumb.Presentation.Carts;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Cart that failed to load: FeedView ErrorTemplate, Cart.Error + Cart.Retry (HomeCart-States row 1 frame 4).</summary>
[Preview("Error", typeof(CartPage))]
public sealed partial class CartErrorPreview : Preview
{
    public CartErrorPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewServices.Cart(PreviewCartMode.Error);
}
