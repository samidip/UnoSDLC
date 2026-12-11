using Uno.Toolkit.UI.Material;
using Uno.Toolkit.UI.Simple;
using Windows.Storage;

namespace HearthCrumb.Infrastructure.Platform;

/// <summary>The Uno theme the app's controls are styled with.</summary>
public enum DesignSystem
{
    /// <summary>The shipping design: Material with the Hearth &amp; Crumb palette and fonts (App.xaml).</summary>
    Material,

    /// <summary>Uno's Simple theme (controls, Inter type) with the Hearth &amp; Crumb palette, for work in Uno Platform Studio.</summary>
    Simple,
}

/// <summary>
/// Picks the app's theme at startup: Material (App.xaml, the default) or Uno's Simple theme, as last chosen in Settings and
/// remembered on the device. Both themes share the semantic style keys (FilledButtonStyle, BodyMedium, BottomTabBarItemStyle…),
/// so pages need no changes. The swap happens only before the UI exists: changing the theme under built controls leaves them
/// half-styled, so Settings restarts the app instead (App.SwitchDesignSystemAsync).
/// </summary>
public static class DesignSystemSwitcher
{
    private const string SettingKey = "hc.designSystem";

    /// <summary>The generated brand palette (Layer 3 tokens), shared with Material in App.xaml.</summary>
    private const string BrandPaletteSource = "ms-appx:///Themes/ColorPaletteOverride.xaml";

    /// <summary>Merged only with Simple, right after its theme dictionary.</summary>
    private const string SimpleOverridesSource = "ms-appx:///Themes/SimpleOverrides.xaml";

    /// <summary>The app's own dictionaries after the theme. They are re-created after a swap so their BasedOn styles bind to the new theme.</summary>
    private static readonly string[] ThemeDependentSources =
    [
        "ms-appx:///Themes/HearthCrumbBrushes.xaml",
        "ms-appx:///Themes/HearthCrumbStyles.xaml",
        "ms-appx:///Themes/FeedViewTemplates.xaml",
    ];

    /// <summary>The theme this run of the app uses.</summary>
    public static DesignSystem Current { get; private set; } = DesignSystem.Material;

    /// <summary>The choice saved on this device, Material when none was saved. It applies from the next launch.</summary>
    public static DesignSystem Saved
    {
        get
        {
            try
            {
                return ApplicationData.Current.LocalSettings.Values.TryGetValue(SettingKey, out var value)
                    && Enum.TryParse<DesignSystem>(value as string, out var saved) ? saved : DesignSystem.Material;
            }
            catch (Exception)
            {
                return DesignSystem.Material;
            }
        }
    }

    public static void Save(DesignSystem designSystem)
    {
        try
        {
            ApplicationData.Current.LocalSettings.Values[SettingKey] = designSystem.ToString();
        }
        catch (Exception)
        {
            // Settings storage is unavailable (e.g. a design-time host): nothing to remember.
        }
    }

    /// <summary>Applies the saved choice. Call from the App constructor, after InitializeComponent and before any page loads.</summary>
    public static void ApplySaved(Application app)
    {
        if (Saved != DesignSystem.Simple)
        {
            return;
        }

        var merged = app.Resources.MergedDictionaries;
        var index = -1;
        for (var i = 0; i < merged.Count; i++)
        {
            if (merged[i] is MaterialToolkitTheme)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return;
        }

        // Simple's controls and Inter type with the Hearth & Crumb palette: Simple reads the same colour keys as Material,
        // so the generated Layer 3 palette applies as is.
        merged[index] = new SimpleToolkitTheme { Colors = new Uno.Themes.ThemeColors { OverrideSource = BrandPaletteSource } };

        // Everything after the theme in App.xaml is ThemeDependentSources: re-create it so styles BasedOn theme keys
        // (HeadlineSmall, FilledCardContentControlStyle…) bind to Simple's versions.
        for (var i = merged.Count - 1; i > index; i--)
        {
            merged.RemoveAt(i);
        }

        merged.Add(new ResourceDictionary { Source = new Uri(SimpleOverridesSource) });
        foreach (var source in ThemeDependentSources)
        {
            merged.Add(new ResourceDictionary { Source = new Uri(source) });
        }

        Current = DesignSystem.Simple;
    }
}
