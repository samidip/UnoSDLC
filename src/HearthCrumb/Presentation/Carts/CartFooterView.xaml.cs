namespace HearthCrumb.Presentation.Carts;

/// <summary>Totals and checkout, shared by <see cref="CartPage"/> and <see cref="CartPanel"/>. US-CART-02 S1, US-CART-04 S1. Layout only.</summary>
public sealed partial class CartFooterView : UserControl
{
    public static readonly DependencyProperty ContentPaddingProperty =
        DependencyProperty.Register(nameof(ContentPadding), typeof(Thickness), typeof(CartFooterView), new PropertyMetadata(new Thickness(16)));

    public CartFooterView() => InitializeComponent();

    public Thickness ContentPadding { get => (Thickness)GetValue(ContentPaddingProperty); set => SetValue(ContentPaddingProperty, value); }
}
