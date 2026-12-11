using Microsoft.UI.Xaml.Automation;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Active-order banner (F027, CR-04) for the Orders tab root, Home and Menu. Bind <see cref="Order"/>; the banner is
/// visible only while it is active and opens OrderStatus. US-ORDER-02 S4. ORDER-FR-008.
/// </summary>
public sealed partial class ActiveOrderBanner : UserControl
{
    public static readonly DependencyProperty OrderProperty =
        DependencyProperty.Register(nameof(Order), typeof(Order), typeof(ActiveOrderBanner),
            new PropertyMetadata(null, (d, _) => ((ActiveOrderBanner)d).Render()));

    public static readonly DependencyProperty LinkProperty =
        DependencyProperty.Register(nameof(Link), typeof(OrderLink), typeof(ActiveOrderBanner), new PropertyMetadata(null));

    public ActiveOrderBanner()
    {
        InitializeComponent();
        Render();
    }

    /// <summary>The order to show; null or inactive hides the banner.</summary>
    public Order? Order { get => (Order?)GetValue(OrderProperty); set => SetValue(OrderProperty, value); }

    /// <summary>Navigation data for OrderStatus (read-only for hosts).</summary>
    public OrderLink? Link { get => (OrderLink?)GetValue(LinkProperty); private set => SetValue(LinkProperty, value); }

    private void Render()
    {
        var order = Order;
        RootPanel.Visibility = order is { IsActive: true } ? Visibility.Visible : Visibility.Collapsed;
        if (order is null) return;

        var status = Strings.Get($"Order.Status.{order.Status}");
        TitleText.Text = Strings.Format("ActiveOrderBanner.Title.Format", order.OrderNumber, status);
        var when = order.Status == OrderStatus.ReadyForPickup
            ? Strings.Get("ActiveOrderBanner.ReadyNow")
            : Strings.Format("Order.ReadyAbout.Format", HearthCrumb.Presentation.Orders.OrderText.Time(order.EstimatedReadyAt, order.StoreTimeZoneId));
        SubtitleText.Text = Strings.Format("ActiveOrderBanner.Subtitle.Format", when, order.StoreName);
        StatusIcon.Glyph = order.Status == OrderStatus.ReadyForPickup ? "" : order.Status == OrderStatus.Preparing ? "" : "";
        Link = new OrderLink(null, order.OrderId);
        AutomationProperties.SetName(OpenButton, Strings.Format("ActiveOrderBanner.AutomationName.Format", TitleText.Text, SubtitleText.Text));
    }
}
