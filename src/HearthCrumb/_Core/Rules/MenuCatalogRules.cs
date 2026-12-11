using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Category and item visibility and catalog validation (US-MENU-01). MENU-FR-001, MENU-FR-002, MENU-FR-009.</summary>
public static partial class MenuCatalogRules
{
    /// <summary>Ordered by SortOrder; hides inactive Seasonal and categories with zero visible items. MENU-FR-001, MENU-FR-009.</summary>
    public static IImmutableList<Category> VisibleCategories(StoreMenu menu, IReadOnlyDictionary<string, StoreAvailability>? availability, DateOnly today)
    {
        return menu.Categories
            .Where(c => IsActive(c, today))
            .Where(c => ItemsInCategory(menu, c.Id, availability).Count > 0)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Id, StringComparer.Ordinal)
            .ToImmutableList();
    }

    /// <summary>Visible items in a category, ordered by SortOrder. MENU-FR-002, MENU-FR-009.</summary>
    public static IImmutableList<MenuItem> ItemsInCategory(StoreMenu menu, string categoryId, IReadOnlyDictionary<string, StoreAvailability>? availability)
    {
        return menu.MenuItems
            .Where(i => i.CategoryId == categoryId)
            .Where(i => availability is null || !availability.TryGetValue(i.Id, out var a) || a.Status != Availability.NotOffered)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Id, StringComparer.Ordinal)
            .ToImmutableList();
    }

    /// <summary>Whether a category's active window contains today (Seasonal). MENU-FR-001.</summary>
    public static bool IsActive(Category category, DateOnly today) =>
        (category.ActiveFrom is null || category.ActiveFrom <= today) && (category.ActiveUntil is null || today <= category.ActiveUntil);

    /// <summary>Data errors: tag/allergen consistency, option group invariants. Empty = valid. MENU-FR-004, MENU-FR-005.</summary>
    public static IImmutableList<string> Validate(StoreMenu menu)
    {
        var errors = ImmutableList.CreateBuilder<string>();
        var categoryIds = menu.Categories.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);

        foreach (var dup in menu.Categories.GroupBy(c => c.Id).Where(g => g.Count() > 1)) errors.Add($"category {dup.Key}: duplicate id");
        foreach (var dup in menu.MenuItems.GroupBy(i => i.Id).Where(g => g.Count() > 1)) errors.Add($"item {dup.Key}: duplicate id");
        foreach (var c in menu.Categories.Where(c => c.ActiveFrom > c.ActiveUntil)) errors.Add($"category {c.Id}: ActiveFrom after ActiveUntil");

        var optionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in menu.MenuItems)
        {
            void Error(string message) => errors.Add($"item {item.Id}: {message}");

            if (!categoryIds.Contains(item.CategoryId)) Error($"unknown category {item.CategoryId}");
            if (string.IsNullOrWhiteSpace(item.Name) || item.Name.Length > 80) Error("name must be 1–80 chars");
            if (string.IsNullOrWhiteSpace(item.ShortDescription) || item.ShortDescription.Length > 140) Error("short description must be 1–140 chars");
            if (item.BasePrice.Amount <= 0) Error("base price must be > 0");
            if (item.Ingredients.Count == 0) Error("needs at least one ingredient");
            if (item.CaloriesPerServing < 0) Error("calories must be ≥ 0");

            if (item.Allergens.Overlaps(item.MayContain)) Error("Allergens and MayContain overlap");

            var all = item.Allergens.Union(item.MayContain);
            if (item.DietaryTags.Contains(DietaryTag.NutFree) && (all.Contains(Allergen.TreeNuts) || all.Contains(Allergen.Peanuts))) Error("NutFree but contains or may contain nuts");
            if (item.DietaryTags.Contains(DietaryTag.DairyFree) && item.Allergens.Contains(Allergen.Milk)) Error("DairyFree but contains milk");
            if (item.DietaryTags.Contains(DietaryTag.Vegan) && item.Allergens.Overlaps([Allergen.Milk, Allergen.Eggs, Allergen.Fish, Allergen.Shellfish])) Error("Vegan but contains animal allergens");
            if (item.DietaryTags.Contains(DietaryTag.GlutenFree) && item.Allergens.Contains(Allergen.Wheat)) Error("GlutenFree but contains wheat");

            foreach (var g in item.OptionGroups)
            {
                if (g.IsRequired != g.MinSelections >= 1) Error($"group {g.Id}: IsRequired must equal MinSelections ≥ 1");
                if (g.MinSelections < 0 || g.MinSelections > g.MaxSelections) Error($"group {g.Id}: needs 0 ≤ Min ≤ Max");
                if (g.MaxSelections < 1) Error($"group {g.Id}: Max must be ≥ 1");
                if (g.Options.Count == 0) Error($"group {g.Id}: needs at least one option");
                if (g.Options.Count(o => o.IsDefault) > g.MaxSelections) Error($"group {g.Id}: more defaults than Max");
                foreach (var o in g.Options)
                {
                    if (o.PriceModifier.Amount < 0) Error($"option {o.Id}: negative price modifier");
                    if (!optionIds.Add(o.Id)) Error($"option {o.Id}: duplicate id");
                }
            }
        }
        return errors.ToImmutable();
    }

    /// <summary>What a write from a category selector means. MENU-FR-001.</summary>
    public enum SelectorWrite
    {
        Ignore,
        Restore,
        Choose,
    }

    /// <summary>The category to show: the customer's choice when the store has it, else the first visible category. MENU-FR-001.</summary>
    public static Category? ResolveCategory(IImmutableList<Category> categories, string? chosenId) =>
        categories.FirstOrDefault(c => c.Id == chosenId) ?? categories.FirstOrDefault();

    /// <summary>Classifies a selector write. MENU-FR-001.</summary>
    public static SelectorWrite ClassifySelectorWrite(string? selectedId, string? shownId, string? chosenId) =>
        selectedId is null ? (shownId is null ? SelectorWrite.Ignore : SelectorWrite.Restore)
        : selectedId == shownId || selectedId == chosenId ? SelectorWrite.Ignore
        : SelectorWrite.Choose;

    /// <summary>Same categories in the same order (by value). MENU-FR-001.</summary>
    public static bool SameCategories(IImmutableList<Category> previous, IImmutableList<Category> next) =>
        previous.Count == next.Count && previous.SequenceEqual(next);
}
