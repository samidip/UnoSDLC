using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Menu Item pricing (US-MENU-01 card price, US-MENU-02 detail price). MENU-FR-002, MENU-FR-006. Implemented by 002.</summary>
public static partial class PricingRules
{
    /// <summary>Base + cheapest required modifiers; <c>IsFrom</c> when any modifier &gt; 0 ("from $4.25"). MENU-FR-002.</summary>
    public static (Money Price, bool IsFrom) FromPrice(MenuItem item)
    {
        // MENU-FR-002: the lowest price a valid configuration can have.
        var price = item.BasePrice;
        foreach (var group in item.OptionGroups.Where(g => g.MinSelections > 0))
        {
            var cheapest = group.Options.Where(o => o.IsAvailable).Select(o => o.PriceModifier).OrderBy(m => m.Amount).Take(group.MinSelections);
            price = cheapest.Aggregate(price, (acc, m) => acc + m);
        }
        var isFrom = item.OptionGroups.SelectMany(g => g.Options).Any(o => o.PriceModifier.Amount > 0);
        return (price.Round(), isFrom);
    }

    /// <summary>Base price + selected option modifiers. MENU-FR-006.</summary>
    public static Money UnitPrice(MenuItem item, IEnumerable<OptionSelection> selections)
    {
        // MENU-FR-006: unknown ids are ignored (stale selections never add a price).
        var options = item.OptionGroups.ToDictionary(g => g.Id, g => g.Options.ToDictionary(o => o.Id, StringComparer.Ordinal), StringComparer.Ordinal);
        var price = item.BasePrice;
        foreach (var s in selections)
        {
            if (!options.TryGetValue(s.OptionGroupId, out var group)) continue;
            foreach (var id in s.OptionIds)
                if (group.TryGetValue(id, out var option)) price += option.PriceModifier;
        }
        return price.Round();
    }

    /// <summary>Unit price × quantity. MENU-FR-006.</summary>
    public static Money Total(MenuItem item, IEnumerable<OptionSelection> selections, int quantity) =>
        (UnitPrice(item, selections) * quantity).Round(); // MENU-FR-006
}
