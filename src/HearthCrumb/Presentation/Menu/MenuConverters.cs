using Microsoft.UI.Xaml.Data;

namespace HearthCrumb.Presentation.Menu;

/// <summary>bool → Visibility; <see cref="Invert"/> shows on false. US-MENU-01, US-MENU-02.</summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, string language) =>
        (value is true) ^ Invert ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        (value is Visibility.Visible) ^ Invert;
}

/// <summary>Non-empty string (or non-null object) → Visible. US-MENU-02.</summary>
public sealed class NotEmptyToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is null || value is string { Length: 0 } ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

/// <summary>Builds an AutomationId from an entity id: ConverterParameter <c>Menu.Category.</c> + <c>pastries</c>. US-MENU-01.</summary>
public sealed class AutomationKeyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) => $"{parameter}{value}";

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

/// <summary>RadioButton template for single-select Option Groups, CheckBox template for multi-select. US-MENU-03, MENU-FR-005.</summary>
public sealed class OptionTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Single { get; set; }

    public DataTemplate? Multi { get; set; }

    protected override DataTemplate? SelectTemplateCore(object item) => item is OptionView { IsSingle: true } ? Single : Multi;

    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}
