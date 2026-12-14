namespace HearthCrumb.Telemetry;

/// <summary>Telemetry events for specs/002-menu (from contracts/ui-contract.md). No personal or payment data.</summary>
public static partial class TelemetryEvents
{
    /// <summary>US-MENU-01, NFR-PERF-01. Properties: storeId?, categoryCount, itemCount, loadMs.</summary>
    public const string MenuScreenViewed = "menu_screen_viewed";

    /// <summary>US-MENU-01. Properties: categoryId.</summary>
    public const string MenuCategorySelected = "menu_category_selected";

    /// <summary>SC-MENU-003. Properties: itemCount, droppedFrames (if available).</summary>
    public const string MenuListScrolled = "menu_list_scrolled";

    /// <summary>US-MENU-02. Properties: menuItemId, entry (menu/search/home/cart).</summary>
    public const string MenuItemViewed = "menu_item_viewed";

    /// <summary>SC-MENU-001, SC-MENU-005. Properties: menuItemId, aboveFold (bool).</summary>
    public const string MenuAllergensViewed = "menu_allergens_viewed";

    /// <summary>US-MENU-03. Properties: menuItemId, groupId, maxReached.</summary>
    public const string MenuOptionChanged = "menu_option_changed";

    /// <summary>US-MENU-03 (D-06). Properties: menuItemId.</summary>
    public const string MenuQuantityLimited = "menu_quantity_limited";

    /// <summary>SC-MENU-002, US-MENU-04. Properties: menuItemId, reason (sold-out / available-from / required-options).</summary>
    public const string MenuItemAddBlocked = "menu_item_add_blocked";

    /// <summary>SC-MENU-002. Properties: fromItemId, toItemId.</summary>
    public const string MenuAlternativeSelected = "menu_alternative_selected";

    /// <summary>US-MENU-04 (MENU-FR-012). Properties: menuItemId, earliest.</summary>
    public const string MenuPickupScheduled = "menu_pickup_scheduled";

    /// <summary>SC-MENU-002, MENU-FR-010. Properties: storeId, changedCount, stalenessSec.</summary>
    public const string MenuAvailabilityRefreshed = "menu_availability_refreshed";

    /// <summary>SC-MENU-004. Properties: —.</summary>
    public const string MenuSearchStarted = "menu_search_started";

    /// <summary>SC-MENU-004. Properties: menuItemId, resultRank, elapsedMs since start.</summary>
    public const string MenuSearchResultOpened = "menu_search_result_opened";

    /// <summary>US-MENU-05. Properties: queryLength.</summary>
    public const string MenuSearchEmpty = "menu_search_empty";

    /// <summary>US-MENU-06. Properties: tagCount, allergenCount, fromPreferences.</summary>
    public const string MenuFilterApplied = "menu_filter_applied";

    /// <summary>US-MENU-07. Properties: menuItemId, isFavorite, signedIn.</summary>
    public const string MenuFavoriteToggled = "menu_favorite_toggled";
}
