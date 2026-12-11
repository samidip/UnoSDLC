using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace HearthCrumb.Models;

/// <summary>
/// A choice on a Menu Item (glossary: Option Group), e.g. Size or Milk. Key: <see cref="Id"/>. MENU-FR-005.
/// Invariants: <c>IsRequired ⇔ MinSelections ≥ 1</c>; <c>0 ≤ Min ≤ Max</c>; <c>Max ≥ 1</c>; ≥ 1 option;
/// count(IsDefault) ≤ Max.
/// </summary>
/// <param name="Id">Unique within the item, e.g. <c>latte-size</c>.</param>
public sealed partial record OptionGroup(
    [property: System.ComponentModel.DataAnnotations.Key] string Id,
    string Name,
    bool IsRequired,
    int MinSelections,
    int MaxSelections,
    IImmutableList<Option> Options)
{
    /// <summary><c>MaxSelections == 1</c>. MENU-FR-005.</summary>
    [JsonIgnore]
    public bool IsSingleSelect => MaxSelections == 1;
}

/// <summary>
/// One choice within an <see cref="OptionGroup"/> (glossary: Option). Key: <see cref="Id"/>. MENU-FR-005, MENU-FR-006.
/// Note: <c>Uno.Extensions.Option</c> also exists; alias in files that import both namespaces.
/// </summary>
/// <param name="Id">Globally unique, e.g. <c>latte-milk-oat</c>.</param>
/// <param name="PriceModifier">≥ 0 (USD).</param>
/// <param name="IsDefault">Pre-selected on open (US-MENU-03 S4).</param>
/// <param name="IsAvailable">Unavailable options are shown disabled with the text "Unavailable".</param>
public sealed partial record Option(
    [property: System.ComponentModel.DataAnnotations.Key] string Id,
    string Name,
    Money PriceModifier,
    bool IsDefault = false,
    bool IsAvailable = true);
