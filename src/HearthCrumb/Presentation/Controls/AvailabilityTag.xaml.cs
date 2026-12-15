using HearthCrumb.Presentation.Menu;
using Microsoft.UI.Xaml.Automation;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Shared Availability tag (US-MENU-01 cards, US-MENU-02 detail; reused by Cart/Order): Available (or "Available at
/// {store}"), Low Stock "Only a few left", Sold out, "Available from 11:00 AM". Collapsed when <see cref="Status"/> is
/// null (no Pickup Store, US-MENU-01 S4) or Not Offered. MENU-FR-010.
/// </summary>
public sealed partial class AvailabilityTag : UserControl
{
    public static readonly DependencyProperty StatusProperty =
        DependencyProperty.Register(nameof(Status), typeof(object), typeof(AvailabilityTag), new PropertyMetadata(null, Changed));

    public static readonly DependencyProperty AvailableFromProperty =
        DependencyProperty.Register(nameof(AvailableFrom), typeof(object), typeof(AvailabilityTag), new PropertyMetadata(null, Changed));

    public static readonly DependencyProperty StoreNameProperty =
        DependencyProperty.Register(nameof(StoreName), typeof(string), typeof(AvailabilityTag), new PropertyMetadata(null, Changed));

    public static readonly DependencyProperty TextOverrideProperty =
        DependencyProperty.Register(nameof(TextOverride), typeof(string), typeof(AvailabilityTag), new PropertyMetadata(null, Changed));

    public static readonly DependencyProperty TextAutomationIdProperty =
        DependencyProperty.Register(nameof(TextAutomationId), typeof(string), typeof(AvailabilityTag),
            new PropertyMetadata(null, (d, e) => AutomationProperties.SetAutomationId(((AvailabilityTag)d).Label, e.NewValue as string ?? string.Empty)));

    public AvailabilityTag()
    {
        InitializeComponent();
        Update();
    }

    /// <summary>An <see cref="Availability"/> (object so a null binding hides the tag).</summary>
    public object? Status { get => GetValue(StatusProperty); set => SetValue(StatusProperty, value); }

    /// <summary>A <see cref="DateTimeOffset"/>, shown in store-local time for Available From.</summary>
    public object? AvailableFrom { get => GetValue(AvailableFromProperty); set => SetValue(AvailableFromProperty, value); }

    /// <summary>Optional: "Available at Elm Street" on ItemDetail.</summary>
    public string? StoreName { get => (string?)GetValue(StoreNameProperty); set => SetValue(StoreNameProperty, value); }

    /// <summary>Optional: replaces the Availability text, for other statuses in the same style (Home store card "Closed", US-HOME-02).</summary>
    public string? TextOverride { get => (string?)GetValue(TextOverrideProperty); set => SetValue(TextOverrideProperty, value); }

    public string? TextAutomationId { get => (string?)GetValue(TextAutomationIdProperty); set => SetValue(TextAutomationIdProperty, value); }

    /// <summary>The tag text for a status, also used for accessible names of composites.</summary>
    public static string Text(Availability status, DateTimeOffset? availableFrom, string? storeName = null) => status switch
    {
        Availability.LowStock => Strings.Get("AvailabilityTag.LowStock"),
        Availability.SoldOut => Strings.Get("AvailabilityTag.SoldOut"),
        Availability.AvailableFrom when availableFrom is { } at => Strings.Format("AvailabilityTag.AvailableFrom", MenuKeys.Time(at)),
        _ when !string.IsNullOrEmpty(storeName) => Strings.Format("AvailabilityTag.AvailableAt", storeName),
        _ => Strings.Get("AvailabilityTag.Available"),
    };

    private static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((AvailabilityTag)d).Update();

    private void Update()
    {
        if (Status is not Availability status || status == Availability.NotOffered)
        {
            TagBorder.Visibility = Visibility.Collapsed;
            return;
        }
        TagBorder.Visibility = Visibility.Visible;
        var from = AvailableFrom as DateTimeOffset?;
        var state = status == Availability.AvailableFrom && from is null ? Availability.Available : status;
        Label.Text = string.IsNullOrEmpty(TextOverride) ? Text(state, from, StoreName) : TextOverride;
        VisualStateManager.GoToState(this, state + "State", false);
    }
}
