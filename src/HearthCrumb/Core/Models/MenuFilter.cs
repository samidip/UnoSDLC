using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace HearthCrumb.Models;

/// <summary>Dietary and allergen filters on the Menu. MENU-FR-013, MENU-FR-014, MENU-FR-015.</summary>
/// <param name="DietaryTags">AND logic.</param>
/// <param name="ExcludedAllergens">Excludes items whose <c>Allergens ∪ MayContain</c> intersect.</param>
/// <param name="FromPreferences">True when pre-applied from 006 Preferences (US-MENU-06 S4).</param>
public sealed record MenuFilter(
    IImmutableSet<DietaryTag> DietaryTags,
    IImmutableSet<Allergen> ExcludedAllergens,
    bool FromPreferences = false)
{
    public static MenuFilter Empty { get; } = new(ImmutableHashSet<DietaryTag>.Empty, ImmutableHashSet<Allergen>.Empty);

    /// <summary>Badge count (US-MENU-06 S3).</summary>
    [JsonIgnore]
    public int ActiveCount => DietaryTags.Count + ExcludedAllergens.Count;
}
