using System.Windows.Input;
using Microsoft.UI.Xaml.Automation;
using Uno.Extensions.Navigation.UI;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// The Pickup Store chip (ui-contract "Shared control: StoreChip", US-STORE-02). Presentation-only: no service lookups.
/// Hosts set <see cref="HostRoute"/>; AutomationIds become &lt;HostRoute&gt;.StoreChip and &lt;HostRoute&gt;.StoreChip.Name.
/// When a host binds <see cref="Command"/> (e.g. a model method calling <c>NavigateRouteForResultAsync&lt;Store&gt;("StorePicker")</c>)
/// the chip invokes it; otherwise it opens StorePicker through <c>uen:Navigation.Request</c>.
/// </summary>
public sealed partial class StoreChip : UserControl
{
    public static readonly DependencyProperty StoreNameProperty =
        DependencyProperty.Register(nameof(StoreName), typeof(string), typeof(StoreChip),
            new PropertyMetadata(null, (d, _) => ((StoreChip)d).Render()));

    public static readonly DependencyProperty StatusTextProperty =
        DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(StoreChip),
            new PropertyMetadata(null, (d, _) => ((StoreChip)d).Render()));

    public static readonly DependencyProperty NeedsAttentionProperty =
        DependencyProperty.Register(nameof(NeedsAttention), typeof(bool), typeof(StoreChip),
            new PropertyMetadata(false, (d, _) => ((StoreChip)d).Render()));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(StoreChip),
            new PropertyMetadata(null, (d, _) => ((StoreChip)d).ApplyCommand()));

    public static readonly DependencyProperty HostRouteProperty =
        DependencyProperty.Register(nameof(HostRoute), typeof(string), typeof(StoreChip),
            new PropertyMetadata("Main", (d, _) => ((StoreChip)d).Render()));

    public static readonly DependencyProperty MaxNameWidthProperty =
        DependencyProperty.Register(nameof(MaxNameWidth), typeof(double), typeof(StoreChip), new PropertyMetadata(110d));

    public StoreChip()
    {
        InitializeComponent();
        Render();
    }

    /// <summary>Current Pickup Store name. Null → "Choose store".</summary>
    public string? StoreName { get => (string?)GetValue(StoreNameProperty); set => SetValue(StoreNameProperty, value); }

    /// <summary>Short status from StoreStatusText (e.g. "Open until 7pm"); announced, not drawn.</summary>
    public string? StatusText { get => (string?)GetValue(StatusTextProperty); set => SetValue(StatusTextProperty, value); }

    /// <summary>True when the saved store was deactivated: shows "Your store is unavailable: choose again" with a warning icon.</summary>
    public bool NeedsAttention { get => (bool)GetValue(NeedsAttentionProperty); set => SetValue(NeedsAttentionProperty, value); }

    /// <summary>Invoked on tap, click, Enter or Space. Replaces the built-in navigation when set.</summary>
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }

    public string HostRoute { get => (string)GetValue(HostRouteProperty); set => SetValue(HostRouteProperty, value); }

    public double MaxNameWidth { get => (double)GetValue(MaxNameWidthProperty); set => SetValue(MaxNameWidthProperty, value); }

    private void ApplyCommand()
    {
        ChipButton.Command = Command;
        // A host command owns the navigation (it may want the Store result); the built-in request would navigate twice.
        if (Command is not null) ChipButton.ClearValue(Navigation.RequestProperty);
        else Navigation.SetRequest(ChipButton, "StorePicker");
    }

    private void Render()
    {
        var name = NeedsAttention
            ? Strings.Get("StoreChip.NeedsAttention")
            : string.IsNullOrEmpty(StoreName) ? Strings.Get("StoreChip.NoStore") : StoreName;
        NameText.Text = name;
        ChipIcon.Glyph = NeedsAttention ? "" : "";
        AutomationProperties.SetAutomationId(ChipButton, $"{HostRoute}.StoreChip");
        AutomationProperties.SetAutomationId(NameText, $"{HostRoute}.StoreChip.Name");
        // a11y: "Pickup store: Elm Street, Open until 7pm. Change store"
        AutomationProperties.SetName(ChipButton, string.IsNullOrEmpty(StatusText) || NeedsAttention
            ? Strings.Format("StoreChip.AutomationName.Format", name)
            : Strings.Format("StoreChip.AutomationNameWithStatus.Format", name, StatusText));
    }
}
