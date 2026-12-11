using Microsoft.UI.Xaml.Data;

namespace HearthCrumb.Presentation.Orders;

/// <summary>
/// Visibility converters for the Order pages (bool / non-empty → Visible). Set <see cref="Invert"/> for the opposite.
/// US-ORDER-01, US-ORDER-02.
/// </summary>
public sealed partial class VisibleWhenConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var visible = value switch
        {
            null => false,
            bool b => b,
            string s => !string.IsNullOrWhiteSpace(s),
            _ => true,
        };
        return visible ^ Invert ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

/// <summary>Negates a bool (e.g. IsEnabled while submitting).</summary>
public sealed partial class NotConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) => value is not true;

    public object ConvertBack(object value, Type targetType, object parameter, string language) => value is not true;
}
