using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Search and dietary/allergen filters. MENU-FR-013, MENU-FR-014, MENU-FR-015. Implemented by 002.</summary>
public static partial class MenuFilterRules
{
    public const int MinSearchLength = 2;

    /// <summary>Name, descriptions, ingredients; case- and diacritic-insensitive; ranked name-first. MENU-FR-013.</summary>
    public static IImmutableList<MenuItem> Search(IEnumerable<MenuItem> items, string query) => throw new NotImplementedException();

    /// <summary>Tags AND; excludes <c>Allergens ∪ MayContain</c>. MENU-FR-014.</summary>
    public static bool Matches(MenuItem item, MenuFilter filter) => throw new NotImplementedException();

    /// <summary>Filter pre-applied from 006 Preferences (US-MENU-06 S4). MENU-FR-015.</summary>
    public static MenuFilter FromPreferences(IEnumerable<DietaryTag> dietaryTags, IEnumerable<Allergen> excludedAllergens) => throw new NotImplementedException();
}
