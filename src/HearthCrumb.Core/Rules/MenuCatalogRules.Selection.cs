using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Category selection on the Menu across store changes (US-MENU-01 S1; I1 open item O-2). MENU-FR-001.</summary>
public static partial class MenuCatalogRules
{
    /// <summary>What a write from a category selector (ChipGroup / ListView two-way binding) means. MENU-FR-001.</summary>
    public enum SelectorWrite
    {
        /// <summary>The selector repeats what the Menu already shows (binding echo, or a fallback being displayed).</summary>
        Ignore,
        /// <summary>The selector dropped its selection (its items refreshed, or the selected chip was unchecked): show the choice again.</summary>
        Restore,
        /// <summary>The customer chose another category.</summary>
        Choose,
    }

    /// <summary>
    /// The category to show: the customer's choice when the store has it, else the first visible category; null when none.
    /// The choice itself is kept, so returning to a store that has it shows it again (US-MENU-01 S1). MENU-FR-001.
    /// </summary>
    public static Category? ResolveCategory(IImmutableList<Category> categories, string? chosenId) =>
        categories.FirstOrDefault(c => c.Id == chosenId) ?? categories.FirstOrDefault(); // MENU-FR-001

    /// <summary>
    /// Classifies a selector write. <paramref name="shownId"/> is the category the Menu currently shows (from
    /// <see cref="ResolveCategory"/>), <paramref name="chosenId"/> the customer's choice. MENU-FR-001.
    /// </summary>
    public static SelectorWrite ClassifySelectorWrite(string? selectedId, string? shownId, string? chosenId) =>
        selectedId is null ? (shownId is null ? SelectorWrite.Ignore : SelectorWrite.Restore)
        : selectedId == shownId || selectedId == chosenId ? SelectorWrite.Ignore
        : SelectorWrite.Choose;

    /// <summary>
    /// Same categories in the same order (by value): the Menu keeps its previous list so the selectors are not rebuilt
    /// (US-MENU-01 S1; I2 lost chip highlight). MENU-FR-001.
    /// </summary>
    public static bool SameCategories(IImmutableList<Category> previous, IImmutableList<Category> next) =>
        previous.Count == next.Count && previous.SequenceEqual(next); // MENU-FR-001
}
