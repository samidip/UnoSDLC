using Microsoft.UI.Xaml.Data;

namespace HearthCrumb.Presentation.Home;

/// <summary>bool → Visibility; <see cref="Invert"/> shows on false. US-HOME-01 (choose-store prompt, offline banner).</summary>
public sealed partial class HomeBoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, string language) =>
        (value is true) ^ Invert ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

/// <summary>Builds an AutomationId from an entity id: ConverterParameter <c>Home.TopCategories.Item.</c> + <c>pastries</c>. US-HOME-01.</summary>
public sealed partial class HomeAutomationKeyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) => $"{parameter}{value}";

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}
