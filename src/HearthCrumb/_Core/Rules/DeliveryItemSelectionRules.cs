using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Delivery address validation (R3, gated PD-08). ORDER-FR-018. Implemented by 005.</summary>
public static partial class DeliveryRules
{
}

/// <summary>Option selection and quantity on ItemDetail (US-MENU-03). MENU-FR-005, MENU-FR-007, MENU-FR-008.</summary>
public static partial class ItemSelectionRules
{
    /// <summary>D-06. Same value as CartLimits.MaxPerLine default.</summary>
    public const int MaxQuantityPerLine = 24;

    /// <summary>Selections pre-filled from Option.IsDefault (US-MENU-03 S4). MENU-FR-005.</summary>
    public static IImmutableList<OptionSelection> Defaults(MenuItem item)
    {
        return item.OptionGroups
            .Select(g => new OptionSelection(g.Id, g.Options.Where(o => o.IsDefault && o.IsAvailable).Take(g.MaxSelections).Select(o => o.Id)))
            .Where(s => s.OptionIds.Count > 0)
            .ToImmutableList();
    }

    /// <summary>Keeps only selections that still exist and are available on the item. MENU-FR-005.</summary>
    public static IImmutableList<OptionSelection> Sanitize(MenuItem item, IEnumerable<OptionSelection> selections)
    {
        var byGroup = selections.GroupBy(s => s.OptionGroupId, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.SelectMany(s => s.OptionIds).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
        return item.OptionGroups
            .Select(g => new OptionSelection(g.Id, byGroup.TryGetValue(g.Id, out var ids)
                ? g.Options.Where(o => o.IsAvailable && ids.Contains(o.Id)).Take(g.MaxSelections).Select(o => o.Id)
                : []))
            .Where(s => s.OptionIds.Count > 0)
            .ToImmutableList();
    }

    /// <summary>Selected option ids of one group (empty when none).</summary>
    public static IImmutableList<string> Selected(IEnumerable<OptionSelection> selections, string groupId) =>
        selections.FirstOrDefault(s => s.OptionGroupId == groupId)?.OptionIds ?? ImmutableList<string>.Empty;

    /// <summary>Single-select replaces; multi-select toggles and refuses a choice beyond Max. MENU-FR-005, MENU-FR-007.</summary>
    public static SelectionChange Toggle(MenuItem item, IImmutableList<OptionSelection> selections, string groupId, string optionId)
    {
        var group = item.OptionGroups.FirstOrDefault(g => g.Id == groupId);
        var option = group?.Options.FirstOrDefault(o => o.Id == optionId);
        if (group is null || option is null || !option.IsAvailable) return new SelectionChange(selections, false);

        var current = Selected(selections, groupId);
        IImmutableList<string> next;
        if (group.IsSingleSelect)
        {
            next = ImmutableList.Create(optionId);
        }
        else if (current.Contains(optionId))
        {
            next = current.Remove(optionId);
        }
        else if (current.Count >= group.MaxSelections)
        {
            return new SelectionChange(selections, true);
        }
        else
        {
            next = current.Add(optionId);
        }

        var order = item.OptionGroups.Select(g => g.Id).ToList();
        var others = selections.Where(s => s.OptionGroupId != groupId);
        var updated = (next.Count == 0 ? others : others.Append(new OptionSelection(groupId, next)))
            .OrderBy(s => order.IndexOf(s.OptionGroupId))
            .ToImmutableList();
        var maxReached = !group.IsSingleSelect && next.Count >= group.MaxSelections;
        return new SelectionChange(updated, maxReached);
    }

    /// <summary>Unavailable options are disabled; in a multi-select group at its maximum the unselected options are disabled.</summary>
    public static bool IsOptionEnabled(MenuItem item, IImmutableList<OptionSelection> selections, string groupId, string optionId)
    {
        var group = item.OptionGroups.FirstOrDefault(g => g.Id == groupId);
        var option = group?.Options.FirstOrDefault(o => o.Id == optionId);
        if (group is null || option is null || !option.IsAvailable) return false;
        if (group.IsSingleSelect) return true;
        var current = Selected(selections, groupId);
        return current.Contains(optionId) || current.Count < group.MaxSelections;
    }

    /// <summary>True when a multi-select group holds its maximum. MENU-FR-005.</summary>
    public static bool IsAtMaximum(OptionGroup group, IEnumerable<OptionSelection> selections) =>
        !group.IsSingleSelect && Selected(selections, group.Id).Count >= group.MaxSelections;

    /// <summary>Required groups with fewer than MinSelections chosen (US-MENU-03 S1). MENU-FR-007.</summary>
    public static IImmutableList<OptionGroup> UnsatisfiedRequiredGroups(MenuItem item, IImmutableList<OptionSelection> selections) =>
        item.OptionGroups
            .Where(g => g.MinSelections > 0 && Selected(selections, g.Id).Count(id => g.Options.Any(o => o.Id == id && o.IsAvailable)) < g.MinSelections)
            .ToImmutableList();

    /// <summary>All required groups satisfied and quantity within 1..24. MENU-FR-007, MENU-FR-008.</summary>
    public static bool CanAdd(MenuItem item, IImmutableList<OptionSelection> selections, int quantity) =>
        quantity is >= 1 and <= MaxQuantityPerLine && UnsatisfiedRequiredGroups(item, selections).Count == 0;

    /// <summary>The chosen options as 004 Cart Line snapshots, in Option Group order. MENU-FR-005, MENU-FR-006.</summary>
    public static IImmutableList<CartLineOption> ToCartLineOptions(MenuItem item, IEnumerable<OptionSelection> selections)
    {
        var list = selections.ToList();
        return item.OptionGroups
            .SelectMany(g => g.Options
                .Where(o => Selected(list, g.Id).Contains(o.Id))
                .Select(o => new CartLineOption(g.Id, o.Id, o.Name, o.PriceModifier)))
            .ToImmutableList();
    }

    /// <summary>Cart Line options back to selections (edit mode). MENU-FR-005.</summary>
    public static IImmutableList<OptionSelection> FromCartLineOptions(IEnumerable<CartLineOption> options) =>
        options.GroupBy(o => o.OptionGroupId, StringComparer.Ordinal)
            .Select(g => new OptionSelection(g.Key, g.Select(o => o.OptionId)))
            .ToImmutableList();

    /// <summary>Clamps to 1..MaxQuantityPerLine; Limited when clamped. MENU-FR-007, D-06.</summary>
    public static (int Value, bool Limited) ClampQuantity(int quantity) =>
        quantity < 1 ? (1, false) : quantity > MaxQuantityPerLine ? (MaxQuantityPerLine, true) : (quantity, false);
}
