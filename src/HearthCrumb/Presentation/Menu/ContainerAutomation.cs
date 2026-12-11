using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace HearthCrumb.Presentation.Menu;

/// <summary>
/// Puts an AutomationId on the item container that owns the selection automation pattern (the <c>Chip</c> of a ChipGroup,
/// the <c>ListViewItem</c> of a ListView) from inside the item template, where the item's data is available:
/// <c>local:ContainerAutomation.Id="{Binding Id, Converter=…, ConverterParameter='Menu.Category.'}"</c> on the template root.
/// The id follows the container when it is recycled. Closes I1 open item O-3 (ids sat on the template's TextBlock). US-MENU-01.
/// </summary>
public static class ContainerAutomation
{
    public static readonly DependencyProperty IdProperty =
        DependencyProperty.RegisterAttached("Id", typeof(string), typeof(ContainerAutomation), new PropertyMetadata(null, OnIdChanged));

    public static string? GetId(DependencyObject element) => (string?)element.GetValue(IdProperty);

    public static void SetId(DependencyObject element, string? value) => element.SetValue(IdProperty, value);

    private static void OnIdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;
        element.Loaded -= OnLoaded;
        element.Loaded += OnLoaded;
        Apply(element);
    }

    private static void OnLoaded(object sender, RoutedEventArgs e) => Apply((FrameworkElement)sender);

    private static void Apply(FrameworkElement element)
    {
        if (GetId(element) is not { Length: > 0 } id) return;
        for (DependencyObject? node = VisualTreeHelper.GetParent(element); node is not null; node = VisualTreeHelper.GetParent(node))
        {
            // SelectorItem: ListViewItem/GridViewItem (SelectionItem pattern). ToggleButton: Toolkit Chip (Toggle pattern).
            if (node is SelectorItem or ToggleButton)
            {
                AutomationProperties.SetAutomationId(node, id);
                return;
            }
            if (node is ItemsControl) return; // left the container without finding one
        }
    }
}
