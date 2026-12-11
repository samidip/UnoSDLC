using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;

namespace HearthCrumb.Models;

/// <summary>A product a customer can order (glossary: Menu Item). Key: <see cref="Id"/>. MENU-FR-002, MENU-FR-003, MENU-FR-005.</summary>
/// <param name="Id">Unique kebab-case slug, e.g. <c>butter-croissant</c>.</param>
/// <param name="CategoryId">References <see cref="Category.Id"/>.</param>
/// <param name="Name">≤ 80 chars.</param>
/// <param name="ShortDescription">≤ 140 chars (list card). MENU-FR-002.</param>
/// <param name="PhotoUrls">Empty → placeholder.</param>
/// <param name="BasePrice">&gt; 0; the Pickup Store's price when loaded per store (D-05), else catalog price.</param>
/// <param name="Ingredients">≥ 1.</param>
/// <param name="Allergens">May be empty → "No major allergens declared". MENU-FR-004.</param>
/// <param name="MayContain">Disjoint from <paramref name="Allergens"/>. MENU-FR-004.</param>
/// <param name="DietaryTags">Consistent with allergens (validated by <c>MenuCatalogRules.Validate</c>). MENU-FR-014.</param>
/// <param name="OptionGroups">Ordered; may be empty. MENU-FR-005.</param>
/// <param name="SortOrder">Order within category.</param>
public sealed partial record MenuItem(
    [property: System.ComponentModel.DataAnnotations.Key] string Id,
    string CategoryId,
    string Name,
    string ShortDescription,
    string Description,
    IImmutableList<string> PhotoUrls,
    Money BasePrice,
    IImmutableList<string> Ingredients,
    IImmutableSet<Allergen> Allergens,
    IImmutableSet<Allergen> MayContain,
    IImmutableSet<DietaryTag> DietaryTags,
    int CaloriesPerServing,
    IImmutableList<OptionGroup> OptionGroups,
    int SortOrder);
