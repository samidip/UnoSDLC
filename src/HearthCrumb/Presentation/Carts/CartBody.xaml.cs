namespace HearthCrumb.Presentation.Carts;

/// <summary>
/// Cart notices, header, lines and the remove/undo bars, shared by <see cref="CartPage"/> and <see cref="CartPanel"/>.
/// US-CART-02, US-CART-03, US-CART-04. Layout only: behavior is in <see cref="CartModel"/>.
/// </summary>
public sealed partial class CartBody : UserControl
{
    public static readonly DependencyProperty ContentPaddingProperty =
        DependencyProperty.Register(nameof(ContentPadding), typeof(Thickness), typeof(CartBody), new PropertyMetadata(new Thickness(16)));

    public CartBody() => InitializeComponent();

    /// <summary>Gutter around the scrolling column (page: responsive gutters; panel: 16).</summary>
    public Thickness ContentPadding { get => (Thickness)GetValue(ContentPaddingProperty); set => SetValue(ContentPaddingProperty, value); }
}
