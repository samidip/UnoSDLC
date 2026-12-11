using HearthCrumb.Rules;
using Strings = HearthCrumb.Presentation.Controls.Strings;

namespace HearthCrumb.Presentation.Menu;

/// <summary>
/// One Option Group on ItemDetail (US-MENU-03): header with Required / Optional / "Up to 3" badge, the "Choose one to continue"
/// hint while a required group is unsatisfied (S1), the "Maximum reached" message of a full multi-select group (S3), and its
/// options. Key: <see cref="Id"/>; value equality includes the options, so only a changed group is re-rendered.
/// MENU-FR-005, MENU-FR-007.
/// </summary>
public sealed partial record OptionGroupView(
    string Id,
    string Name,
    bool IsRequired,
    string Badge,
    bool ShowRequiredHint,
    string? LimitMessage,
    IImmutableList<OptionView> Options)
{
    public bool Equals(OptionGroupView? other) =>
        other is not null && Id == other.Id && Name == other.Name && IsRequired == other.IsRequired && Badge == other.Badge
        && ShowRequiredHint == other.ShowRequiredHint && LimitMessage == other.LimitMessage && Options.SequenceEqual(other.Options);

    public override int GetHashCode() => HashCode.Combine(Id, ShowRequiredHint, LimitMessage, Options.Count);

    /// <summary>Builds the groups for the current selections. MENU-FR-005, MENU-FR-006, MENU-FR-007.</summary>
    public static IImmutableList<OptionGroupView> Build(MenuItem item, IImmutableList<OptionSelection> selections)
    {
        var unsatisfied = ItemSelectionRules.UnsatisfiedRequiredGroups(item, selections).Select(g => g.Id).ToHashSet(StringComparer.Ordinal);
        return item.OptionGroups.Select(g =>
        {
            var selected = ItemSelectionRules.Selected(selections, g.Id);
            var badge = g.IsRequired
                ? Strings.Get("ItemDetail.OptionRequired")
                : g.IsSingleSelect ? Strings.Get("ItemDetail.OptionOptional") : Strings.Format("ItemDetail.OptionUpToFormat", g.MaxSelections);
            var limit = ItemSelectionRules.IsAtMaximum(g, selections)
                ? Strings.Format("ItemDetail.OptionGroupLimitFormat", g.MaxSelections, g.Name.ToLower(System.Globalization.CultureInfo.CurrentCulture))
                : null;
            var options = g.Options.Select(o => OptionView.Create(item, g, o, selected.Contains(o.Id), ItemSelectionRules.IsOptionEnabled(item, selections, g.Id, o.Id)))
                .ToImmutableList();
            return new OptionGroupView(g.Id, g.Name, g.IsRequired, badge, unsatisfied.Contains(g.Id), limit, options);
        }).ToImmutableList();
    }
}

/// <summary>
/// One Option: RadioButton in a single-select group, CheckBox in a multi-select group, labelled with its modifier
/// ("+$0.75" / "Included", or "Unavailable"). Key: <see cref="Id"/>. MENU-FR-005, MENU-FR-006.
/// </summary>
public sealed partial record OptionView(
    string GroupId,
    string Id,
    string Name,
    string Modifier,
    bool IsSingle,
    bool IsSelected,
    bool IsEnabled,
    string AccessibleName)
{
    internal static OptionView Create(MenuItem item, OptionGroup group, Models.Option option, bool isSelected, bool isEnabled)
    {
        var modifier = !option.IsAvailable
            ? Strings.Get("ItemDetail.OptionUnavailable")
            : option.PriceModifier.Amount > 0
                ? Strings.Format("ItemDetail.OptionPriceFormat", option.PriceModifier.Format())
                : Strings.Get("ItemDetail.OptionIncluded");
        return new OptionView(group.Id, option.Id, option.Name, modifier, group.IsSingleSelect, isSelected, isEnabled, $"{option.Name}, {modifier}");
    }
}
