using System.Collections.Immutable;

namespace HearthCrumb.Models;

/// <summary>Result of <c>ItemSelectionRules.Toggle</c>: the new selections and whether a multi-select max was hit. MENU-FR-005, MENU-FR-007.</summary>
public sealed record SelectionChange(IImmutableList<OptionSelection> Selections, bool MaxReached);
