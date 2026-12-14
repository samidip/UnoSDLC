namespace HearthCrumb.Telemetry;

/// <summary>Telemetry events for specs/001-home (contracts/ui-contract.md). Ids and enums only; no names or other personal data.</summary>
public static partial class TelemetryEvents
{
    /// <summary>SC-HOME-001, US-HOME-01: first Value of the featured section. Properties: elapsedMs, hasStore, fromCache.</summary>
    public const string HomeContentShown = "home_content_shown";

    /// <summary>SC-HOME-002, US-HOME-01: featured tile tapped. Properties: menuItemId, position, hasStore.</summary>
    public const string HomeFeaturedSelected = "home_featured_selected";

    /// <summary>SC-HOME-002, WI-HOME-02: Start order activated. Properties: mode (Asap/Scheduled/NoStore).</summary>
    public const string HomeOrderStarted = "home_order_started";

    /// <summary>WI-HOME-02 (and US-HOME-01 S3 prompt): StorePicker opened from Home. Properties: trigger.</summary>
    public const string HomeStorePickerOpened = "home_storepicker_opened";

    /// <summary>SC-HOME-004, WI-HOME-02: store card rendered. Properties: storeId, status (open/closed/unavailable).</summary>
    public const string HomeStoreStatusShown = "home_store_status_shown";

    /// <summary>SC-HOME-003, WI-HOME-03: Order again tapped. Properties: orderId.</summary>
    public const string HomeReorderStarted = "home_reorder_started";

    /// <summary>SC-HOME-003, WI-HOME-03: Cart opened after Reorder. Properties: orderId, linesAdded, linesUnavailable.</summary>
    public const string HomeReorderCompleted = "home_reorder_completed";

    /// <summary>SC-HOME-004, WI-HOME-04: linked announcement tapped. Properties: announcementId, linkType.</summary>
    public const string HomeAnnouncementSelected = "home_announcement_selected";

    /// <summary>WI-HOME-04: announcement dismissed. Properties: announcementId.</summary>
    public const string HomeAnnouncementDismissed = "home_announcement_dismissed";

    /// <summary>WI-HOME-05: rewards snapshot tapped. Properties: none.</summary>
    public const string HomeRewardsSelected = "home_rewards_selected";

    /// <summary>WI-HOME-05: sign-in prompt tapped. Properties: none.</summary>
    public const string HomeSignInSelected = "home_signin_selected";

    /// <summary>HOME-FR-010, NFR-OBS-02: a Home section entered Error. Properties: section, errorType.</summary>
    public const string HomeSectionFailed = "home_section_failed";
}
