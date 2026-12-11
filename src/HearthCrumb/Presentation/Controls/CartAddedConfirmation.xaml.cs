namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// In-page add confirmation for pages pushed outside Main (ItemDetail). Same <see cref="CartBadgeModel"/> as the header
/// badge, created from this page's region services so "View cart" navigates from here. US-CART-01 S1, S4 (DV-11).
/// </summary>
public sealed partial class CartAddedConfirmation : UserControl
{
    public CartAddedConfirmation()
    {
        InitializeComponent();
        Loaded += (_, _) => Attach();
    }

    private void Attach()
    {
        if (Confirmation.DataContext is CartBadgeViewModel) return;
        var region = this.FindServiceProvider();
        var services = region ?? App.RootServices;
        var log = App.RootServices?.GetService<ILogger<CartAddedConfirmation>>();
        try
        {
            if (services is null) return;
            // The page's provider exists but does not register INavigator, so the navigator is passed explicitly.
            if ((this.Navigator() ?? App.RootNavigator) is not { } navigator) return;
            Confirmation.DataContext = ActivatorUtilities.CreateInstance<CartBadgeViewModel>(services, navigator);
            log?.LogDebug("CartAddedConfirmation attached (region provider: {HasRegion})", region is not null);
        }
        catch (Exception ex)
        {
            log?.LogError(ex, "CartAddedConfirmation could not attach");
        }
    }
}
