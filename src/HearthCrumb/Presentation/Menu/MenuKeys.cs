using System.Text;
using Strings = HearthCrumb.Presentation.Controls.Strings;

namespace HearthCrumb.Presentation.Menu;

/// <summary>
/// AutomationId keys (kebab-case wire values, e.g. <c>tree-nuts</c>) and localized display names for Allergens and
/// Dietary Tags (resw <c>Allergen.&lt;Value&gt;</c>, <c>DietaryTag.&lt;Value&gt;</c>). US-MENU-02, MENU-FR-004.
/// </summary>
internal static class MenuKeys
{
    public static string Key(Allergen allergen) => Kebab(allergen.ToString());

    public static string Key(Models.DietaryTag tag) => Kebab(tag.ToString());

    public static string Name(Allergen allergen) => Strings.Get($"Allergen.{allergen}");

    public static string Name(Models.DietaryTag tag) => Strings.Get($"DietaryTag.{tag}");

    /// <summary>Store-local clock time with a non-breaking space ("11:00 AM" never splits, visual-qa RC-7).</summary>
    public static string Time(DateTimeOffset at) =>
        at.DateTime.ToString("t", System.Globalization.CultureInfo.CurrentCulture).Replace(' ', ' ');

    private static string Kebab(string pascal)
    {
        var sb = new StringBuilder(pascal.Length + 4);
        for (var i = 0; i < pascal.Length; i++)
        {
            var c = pascal[i];
            if (char.IsUpper(c) && i > 0) sb.Append('-');
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}
