using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Reorder choices. ORDER-FR-015, US-ORDER-05 S3/S4. Implemented by 005.</summary>
public static partial class ReorderRules
{
    /// <summary>The order's store differs from the current Pickup Store (or none is set). ORDER-FR-015.</summary>
    public static bool NeedsStoreChoice(string orderStoreId, string? pickupStoreId) => throw new NotImplementedException();

    /// <summary>The current Cart is non-empty, so the customer chooses Replace or Add (<see cref="ReorderMode"/>). US-ORDER-05 S3.</summary>
    public static bool NeedsMergeChoice(Cart? cart) => throw new NotImplementedException();
}
