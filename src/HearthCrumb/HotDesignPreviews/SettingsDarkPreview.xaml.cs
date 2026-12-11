using HearthCrumb.Presentation.Account;
using Uno.Extensions.Toolkit;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Settings (US-ACCT-06) in the dark theme, Appearance = Dark: checks every ThemeResource on the page (NFR-A11Y-05).</summary>
[Preview("Dark", typeof(SettingsPage))]
public sealed partial class SettingsDarkPreview : Preview
{
    public SettingsDarkPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewServices.Settings(AppTheme.Dark);
}
