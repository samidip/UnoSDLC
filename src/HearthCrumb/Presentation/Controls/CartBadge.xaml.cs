using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Cart button with the item count, the add confirmation and the app-wide Cart notice (004 ui-contract §2). US-CART-01 S1, S3, S4; US-CART-03.
/// Count is bound by the header to <c>MainModel.CartCount</c>. The confirmation is bound to a
/// <see cref="CartBadgeModel"/> created from the badge's region services (wiring only; behavior lives in the model).
/// </summary>
public sealed partial class CartBadge : UserControl
{
    public static readonly DependencyProperty CountProperty =
        DependencyProperty.Register(nameof(Count), typeof(int), typeof(CartBadge),
            new PropertyMetadata(0, (d, _) => ((CartBadge)d).Render()));

    public CartBadge()
    {
        InitializeComponent();
        Render();
        Loaded += OnLoaded;
    }

    public int Count { get => (int)GetValue(CountProperty); set => SetValue(CountProperty, value); }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (ConfirmationPopup.DataContext is not null) return;
        // The Popup's child is outside the visual tree, so it gets its own bindable model from this region's services.
        if (this.FindServiceProvider() is { } services)
        {
            var model = ActivatorUtilities.CreateInstance<CartBadgeViewModel>(services);
            ConfirmationPopup.DataContext = model;
            NoticePopup.DataContext = model;
        }
    }

    private void Render()
    {
        CountBadge.Visibility = Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        var name = Strings.Format("CartBadge.AutomationName.Format", Count);
        AutomationProperties.SetName(BadgeButton, name);
        // US-CART-01 S3: count changes are announced by screen readers (LiveSetting=Polite on the button).
        if (FrameworkElementAutomationPeer.FromElement(BadgeButton) is { } peer)
        {
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
}
