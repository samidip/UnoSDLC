using Uno.Toolkit.UI.Simple;
using Windows.Storage;

namespace HearthCrumb.Infrastructure.Platform;

/// <summary>The Uno theme the app's controls are styled with.</summary>
public enum DesignSystem
{
    /// <summary>The default: Uno's Simple theme (controls, Inter type) with the Hearth &amp; Crumb palette (App.xaml). Uno Platform Studio supports only this one.</summary>
    Simple,

    /// <summary>Material with the Hearth &amp; Crumb palette and fonts, loaded only when chosen in Settings.</summary>
    Material,
}

/// <summary>
/// Picks the app's theme at startup: Uno's Simple theme (App.xaml, the default) or Material, as last chosen in Settings and
/// remembered on the device. Both themes share the semantic style keys (FilledButtonStyle, BodyMedium, BottomTabBarItemStyle…),
/// so pages need no changes. The swap happens only before the UI exists: changing the theme under built controls leaves them
/// half-styled, so Settings restarts the app instead (App.SwitchDesignSystemAsync).
/// Material is looked up by name, never as a compile-time type: Uno Platform Studio builds don't have it. Without it the app stays on Simple.
/// </summary>
public static class DesignSystemSwitcher
{
    private const string SettingKey = "hc.designSystem";

    /// <summary>The generated brand palette (Layer 3 tokens), shared with Simple in App.xaml.</summary>
    private const string BrandPaletteSource = "ms-appx:///Themes/ColorPaletteOverride.xaml";

    /// <summary>The generated brand fonts (Layer 3 tokens), used only with Material.</summary>
    private const string MaterialFontsSource = "ms-appx:///Themes/MaterialFontsOverride.xaml";

    /// <summary>
    /// The app's own dictionaries after the theme, without SimpleOverrides.xaml. They are re-created after a swap so their
    /// BasedOn styles bind to Material.
    /// </summary>
    private static readonly string[] ThemeDependentSources =
    [
        "ms-appx:///Themes/HearthCrumbBrushes.xaml",
        "ms-appx:///Themes/HearthCrumbStyles.xaml",
        "ms-appx:///Themes/FeedViewTemplates.xaml",
    ];

    /// <summary>The theme this run of the app uses.</summary>
    public static DesignSystem Current { get; private set; } = DesignSystem.Simple;

    /// <summary>The choice saved on this device, Simple when none was saved. It applies from the next launch.</summary>
    public static DesignSystem Saved
    {
        get
        {
            try
            {
                return ApplicationData.Current.LocalSettings.Values.TryGetValue(SettingKey, out var value)
                    && Enum.TryParse<DesignSystem>(value as string, out var saved) ? saved : DesignSystem.Simple;
            }
            catch (Exception)
            {
                return DesignSystem.Simple;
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
        if (Saved == DesignSystem.Material)
        {
            UseMaterial(app);
        }
    }

    /// <summary>
    /// Replaces App.xaml's Simple theme with Material, when this build has it.
    /// </summary>
    private static void UseMaterial(Application app)
    {
        var merged = app.Resources.MergedDictionaries;
        var index = -1;
        for (var i = 0; i < merged.Count; i++)
        {
            if (merged[i] is SimpleToolkitTheme)
            {
                index = i;
                break;
            }
        }

        // A literal name, so trimming keeps the type in builds that have it.
        var materialType = Type.GetType("Uno.Toolkit.UI.Material.MaterialToolkitTheme, Uno.Toolkit.WinUI.Material");
        if (index < 0 || materialType is null || Activator.CreateInstance(materialType) is not Uno.Themes.BaseTheme material)
        {
            return;
        }

        material.Colors = new Uno.Themes.ThemeColors { OverrideSource = BrandPaletteSource };
        material.FontOverrideSource = MaterialFontsSource;
        merged[index] = material;

        // Everything after the theme in App.xaml is SimpleOverrides.xaml (dropped: Simple only) and ThemeDependentSources:
        // re-create those so styles BasedOn theme keys (HeadlineSmall, FilledCardContentControlStyle…) bind to Material's versions.
        for (var i = merged.Count - 1; i > index; i--)
        {
            merged.RemoveAt(i);
        }

        foreach (var source in ThemeDependentSources)
        {
            merged.Add(new ResourceDictionary { Source = new Uri(source) });
        }

        Current = DesignSystem.Material;
    }
}
