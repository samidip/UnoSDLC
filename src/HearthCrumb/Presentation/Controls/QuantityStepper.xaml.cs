using System.Globalization;
using System.Windows.Input;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Shared −/value/+ stepper (design-system "QuantityStepper"; used by Cart lines, reusable by ItemDetail). US-CART-01.
/// The buttons run the bound commands with <see cref="CommandParameter"/>; they are disabled at <see cref="Minimum"/> /
/// <see cref="Maximum"/>. Presentation only: the model decides what a change means.
/// </summary>
public sealed partial class QuantityStepper : UserControl
{
    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), typeof(int), 1);
    public static readonly DependencyProperty MinimumProperty = Register(nameof(Minimum), typeof(int), 1);
    public static readonly DependencyProperty MaximumProperty = Register(nameof(Maximum), typeof(int), 24);
    public static readonly DependencyProperty ItemNameProperty = Register(nameof(ItemName), typeof(string), string.Empty);
    public static readonly DependencyProperty AutomationIdPrefixProperty = Register(nameof(AutomationIdPrefix), typeof(string), "QuantityStepper");

    public static readonly DependencyProperty DecreaseCommandProperty =
        DependencyProperty.Register(nameof(DecreaseCommand), typeof(ICommand), typeof(QuantityStepper), new PropertyMetadata(null));

    public static readonly DependencyProperty IncreaseCommandProperty =
        DependencyProperty.Register(nameof(IncreaseCommand), typeof(ICommand), typeof(QuantityStepper), new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(QuantityStepper), new PropertyMetadata(null));

    public QuantityStepper()
    {
        InitializeComponent();
        Render();
    }

    public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    public int Minimum { get => (int)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }

    public int Maximum { get => (int)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }

    /// <summary>Used in the buttons' accessible names ("Increase quantity of Latte").</summary>
    public string ItemName { get => (string)GetValue(ItemNameProperty); set => SetValue(ItemNameProperty, value); }

    /// <summary>Prefix of the child AutomationIds, e.g. <c>Cart.Line.latte</c>.</summary>
    public string AutomationIdPrefix { get => (string)GetValue(AutomationIdPrefixProperty); set => SetValue(AutomationIdPrefixProperty, value); }

    public ICommand? DecreaseCommand { get => (ICommand?)GetValue(DecreaseCommandProperty); set => SetValue(DecreaseCommandProperty, value); }

    public ICommand? IncreaseCommand { get => (ICommand?)GetValue(IncreaseCommandProperty); set => SetValue(IncreaseCommandProperty, value); }

    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }

    private static DependencyProperty Register(string name, Type type, object defaultValue) =>
        DependencyProperty.Register(name, type, typeof(QuantityStepper),
            new PropertyMetadata(defaultValue, (d, _) => ((QuantityStepper)d).Render()));

    private void Render()
    {
        if (ValueText is null) return;
        ValueText.Text = Value.ToString(CultureInfo.CurrentCulture);
        DecreaseButton.IsEnabled = Value > Minimum;
        IncreaseButton.IsEnabled = Value < Maximum;

        var prefix = AutomationIdPrefix;
        AutomationProperties.SetAutomationId(DecreaseButton, prefix + ".Decrease");
        AutomationProperties.SetAutomationId(ValueText, prefix + ".Quantity");
        AutomationProperties.SetAutomationId(IncreaseButton, prefix + ".Increase");
        AutomationProperties.SetName(DecreaseButton, Strings.Format("QuantityStepper.Decrease.Format", ItemName));
        AutomationProperties.SetName(IncreaseButton, Strings.Format("QuantityStepper.Increase.Format", ItemName));
        AutomationProperties.SetName(ValueText, Strings.Format("QuantityStepper.Value.Format", Value));
        if (FrameworkElementAutomationPeer.FromElement(ValueText) is { } peer)
        {
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
}
