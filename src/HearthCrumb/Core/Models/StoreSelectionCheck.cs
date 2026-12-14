namespace HearthCrumb.Models;

/// <summary>Result of <c>StoreSelectionRules.Check</c>. STORE-FR-006, STORE-FR-007.</summary>
public enum StoreSelectionCheck
{
    Allowed,
    NotAcceptingOrders,
    Inactive,
    RequiresSwitchWarning,
    AlreadySelected,
}
