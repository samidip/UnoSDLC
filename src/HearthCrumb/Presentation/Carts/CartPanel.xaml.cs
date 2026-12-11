namespace HearthCrumb.Presentation.Carts;

/// <summary>
/// The Cart side panel in Menu at Expanded (US-CART-02 S6, task T040, O-5). Same <see cref="CartModel"/> as <see cref="CartPage"/>.
/// Hosted directly by MenuPage (not a nested navigation route, which broke tab switching); like CartAddedConfirmation (DV-11)
/// it creates its own bindable model with the page's navigator, so Edit and Checkout navigate from Menu.
/// </summary>
public sealed partial class CartPanel : UserControl
{
    public CartPanel()
    {
        InitializeComponent();
        Loaded += (_, _) => Attach();
    }

    private void Attach()
    {
        if (DataContext is CartViewModel) return;
        var log = App.RootServices?.GetService<ILogger<CartPanel>>();
        try
        {
            var services = this.FindServiceProvider() ?? App.RootServices;
            if (services is null) return;
            if ((this.Navigator() ?? App.RootNavigator) is not { } navigator) return;
            DataContext = ActivatorUtilities.CreateInstance<CartViewModel>(services, navigator);
        }
        catch (Exception ex)
        {
            log?.LogError(ex, "CartPanel could not attach");
        }
    }
}
