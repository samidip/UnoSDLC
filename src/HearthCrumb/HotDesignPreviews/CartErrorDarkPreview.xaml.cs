using HearthCrumb.Presentation.Carts;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Cart that failed to load, dark theme: FeedView ErrorTemplate, Cart.Error + Cart.Retry (NFR-A11Y-05).</summary>
[Preview("Error · Dark", typeof(CartPage))]
public sealed partial class CartErrorDarkPreview : Preview
{
    public CartErrorDarkPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewServices.Cart(PreviewCartMode.Error);
}
