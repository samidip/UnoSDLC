using Microsoft.UI.Xaml.Automation;

namespace HearthCrumb.Presentation.Controls;

/// <summary>Offline notice with "Last updated &lt;time&gt;" (F027, NFR-REL-01). Hosts bind Visibility to their offline state.</summary>
public sealed partial class OfflineBanner : UserControl
{
    public static readonly DependencyProperty LastUpdatedProperty =
        DependencyProperty.Register(nameof(LastUpdated), typeof(DateTimeOffset?), typeof(OfflineBanner),
            new PropertyMetadata(null, (d, _) => ((OfflineBanner)d).Render()));

    public OfflineBanner()
    {
        InitializeComponent();
        Render();
    }

    public DateTimeOffset? LastUpdated { get => (DateTimeOffset?)GetValue(LastUpdatedProperty); set => SetValue(LastUpdatedProperty, value); }

    private void Render()
    {
        LastUpdatedText.Text = LastUpdated is { } at
            ? Strings.Format("OfflineBanner.LastUpdated.Format", at.LocalDateTime.ToString("t", System.Globalization.CultureInfo.CurrentCulture))
            : Strings.Get("OfflineBanner.NoData");
    }
}
