namespace HearthCrumb.Models;

/// <summary>Result of every Cart mutation; explains every rejection (US-CART-01 S4). CART-FR-002, CART-FR-003, CART-FR-006, CART-FR-013, CART-FR-015.</summary>
/// <param name="Line">The affected line, when there is one.</param>
public sealed record CartMutationResult(Cart Cart, CartMutationOutcome Outcome, CartLine? Line);

/// <summary>Outcome of a Cart mutation.</summary>
public enum CartMutationOutcome
{
    Added,
    Merged,
    Updated,
    Removed,
    Restored,
    /// <summary>Same request id seen again; ignored. CART-FR-015.</summary>
    Duplicate,
    LineLimitReached,
    CartLimitReached,
    StoreMismatch,
    NoteTooLong,
}
