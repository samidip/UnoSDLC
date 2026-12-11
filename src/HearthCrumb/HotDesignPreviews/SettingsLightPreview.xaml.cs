using HearthCrumb.Presentation.Account;
using Uno.Extensions.Toolkit;
using Uno.UI.HotDesign;

namespace HearthCrumb.HotDesignPreviews;

/// <summary>Settings (US-ACCT-06) in the light theme, Appearance = Light (Settings-Compact.png).</summary>
[Preview("Light", typeof(SettingsPage))]
public sealed partial class SettingsLightPreview : Preview
{
    public SettingsLightPreview() => InitializeComponent();

    protected override object? LoadDataContext() => PreviewServices.Settings(AppTheme.Light);
}
