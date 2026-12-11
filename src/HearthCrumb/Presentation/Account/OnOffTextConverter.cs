using HearthCrumb.Presentation.Controls;
using Microsoft.UI.Xaml.Data;

namespace HearthCrumb.Presentation.Account;

/// <summary>"On" / "Off" under a Settings toggle title, so the state is in text, not only in the switch (Constitution VI). US-ACCT-06.</summary>
public sealed class OnOffTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        Strings.Get(value is true ? "Settings.State.On" : "Settings.State.Off");

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
