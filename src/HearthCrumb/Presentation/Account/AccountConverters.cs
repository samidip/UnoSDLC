using Microsoft.UI.Xaml.Data;

namespace HearthCrumb.Presentation.Account;

/// <summary>
/// Visibility for Account pages: bool true or a non-empty string → Visible (<see cref="Invert"/> flips it).
/// US-ACCT-01 (inline errors, panels).
/// </summary>
public sealed partial class AccountVisibleWhenConverter : IValueConverter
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

/// <summary>Negates a bool (fields disabled while creating the account). US-ACCT-01.</summary>
public sealed partial class AccountNotConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) => value is not true;

    public object ConvertBack(object value, Type targetType, object parameter, string language) => value is not true;
}
