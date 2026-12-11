using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Whether a store can become the Pickup Store. STORE-FR-006, STORE-FR-007. Implemented by 003 for US-STORE-02.</summary>
public static partial class StoreSelectionRules
{
    /// <summary>
    /// Inactive / NotAcceptingOrders block; a different store with <paramref name="cartLineCount"/> &gt; 0 →
    /// RequiresSwitchWarning; same store → AlreadySelected. STORE-FR-006, STORE-FR-007.
    /// </summary>
    public static StoreSelectionCheck Check(Store store, string? currentStoreId, int cartLineCount)
    {
        // STORE-FR-006: blocked stores can never be chosen; the reason is Store.NotAcceptingOrdersReason
        if (!store.IsActive) return StoreSelectionCheck.Inactive;
        if (!store.IsAcceptingOrders) return StoreSelectionCheck.NotAcceptingOrders;
        if (string.Equals(currentStoreId, store.Id, StringComparison.Ordinal)) return StoreSelectionCheck.AlreadySelected;

        // STORE-FR-007: switching with a non-empty Cart warns first (first selection never warns)
        return currentStoreId is not null && cartLineCount > 0
            ? StoreSelectionCheck.RequiresSwitchWarning
            : StoreSelectionCheck.Allowed;
    }

    /// <summary>True for the checks that prevent selection (STORE-FR-006).</summary>
    public static bool IsBlocked(StoreSelectionCheck check) =>
        check is StoreSelectionCheck.Inactive or StoreSelectionCheck.NotAcceptingOrders;
}
