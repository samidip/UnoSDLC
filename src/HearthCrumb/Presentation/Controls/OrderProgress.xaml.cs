using System.Globalization;
using HearthCrumb.Rules;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Order Status stepper: Received → Preparing → Ready for pickup → Picked up, each with a label and a state text.
/// AutomationIds <c>&lt;AutomationPrefix&gt;.&lt;Status&gt;</c> (default <c>OrderStatus.Step</c>). US-ORDER-02 S1. ORDER-FR-007.
/// </summary>
public sealed partial class OrderProgress : UserControl
{
    public static readonly DependencyProperty OrderProperty =
        DependencyProperty.Register(nameof(Order), typeof(Order), typeof(OrderProgress),
            new PropertyMetadata(null, (d, _) => ((OrderProgress)d).Render()));

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(OrderProgress),
            new PropertyMetadata(Orientation.Vertical, (d, _) => ((OrderProgress)d).Render()));

    public static readonly DependencyProperty AutomationPrefixProperty =
        DependencyProperty.Register(nameof(AutomationPrefix), typeof(string), typeof(OrderProgress),
            new PropertyMetadata("OrderStatus.Step", (d, _) => ((OrderProgress)d).Render()));

    public OrderProgress()
    {
        InitializeComponent();
        Render();
    }

    public Order? Order { get => (Order?)GetValue(OrderProperty); set => SetValue(OrderProperty, value); }

    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }

    public string AutomationPrefix { get => (string)GetValue(AutomationPrefixProperty); set => SetValue(AutomationPrefixProperty, value); }

    private void Render()
    {
        StepsLayout.Orientation = Orientation;
        if (Order is not { } order)
        {
            Steps.ItemsSource = null;
            return;
        }

        var steps = OrderStatusRules.Steps(order.Fulfillment);
        var horizontal = Orientation == Orientation.Horizontal;
        var current = (Style)Application.Current.Resources["TitleMedium"];
        var other = (Style)Application.Current.Resources["BodyLarge"];
        Steps.ItemsSource = steps.Select((step, i) =>
        {
            var state = OrderStatusRules.GetStepState(order.Status, step, order.Fulfillment);
            var at = order.History.LastOrDefault(h => h.Status == step)?.At;
            // PCR-01: step times on the store's clock, never the device's
            var time = at is { } stepAt ? HearthCrumb.Presentation.Orders.OrderText.Time(stepAt, order.StoreTimeZoneId) : "";
            var stateText = state switch
            {
                StepState.Done => at is null ? Strings.Get("OrderProgress.Done") : Strings.Format("OrderProgress.DoneAt.Format", time),
                StepState.Current => at is null ? Strings.Get("OrderProgress.Now") : Strings.Format("OrderProgress.NowSince.Format", time),
                _ => Strings.Get("OrderProgress.NotYet"),
            };
            var label = Strings.Get($"Order.Status.{step}");
            var filled = state != StepState.Upcoming;
            return new OrderProgressStep(
                $"{AutomationPrefix}.{step}",
                Strings.Format("OrderProgress.AutomationName.Format", i + 1, steps.Count, label, stateText),
                (i + 1).ToString(CultureInfo.CurrentCulture),
                label,
                stateText,
                state == StepState.Current ? current : other,
                filled ? Visibility.Visible : Visibility.Collapsed,
                filled ? Visibility.Collapsed : Visibility.Visible,
                horizontal ? 160 : 0);
        }).ToList();
    }
}

/// <summary>One rendered step of <see cref="OrderProgress"/>.</summary>
public sealed record OrderProgressStep(
    string AutomationId,
    string AutomationName,
    string Number,
    string Label,
    string StateText,
    Style LabelStyle,
    Visibility FilledVisibility,
    Visibility OutlineVisibility,
    double MinWidth);
