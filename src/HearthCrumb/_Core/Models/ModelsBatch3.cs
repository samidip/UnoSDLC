using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace HearthCrumb.Models
{
    /// <summary>The customer's chosen Pickup Store. STORE-FR-005.</summary>
    public sealed record PickupStoreSelection(string StoreId, DateTimeOffset SelectedAt, PickupStoreSelectionSource Source);

    /// <summary>Where a PickupStoreSelection came from.</summary>
    public enum PickupStoreSelectionSource
    {
        Device,
        Account,
    }

    /// <summary>Why the Pickup Store changed.</summary>
    public enum PickupStoreChangeReason
    {
        UserChoice,
        AccountSync,
        StoreDeactivated,
    }

    /// <summary>Outcome of <c>IPickupStoreService.RestoreAsync</c>.</summary>
    public enum PickupStoreRestoreResult
    {
        Restored,
        NoneSaved,
        StoreDeactivated,
    }

    /// <summary>Cross-spec message, published through <c>IMessenger</c> after the selection is persisted.</summary>
    public sealed record PickupStoreChangedMessage(
        string? PreviousStoreId,
        string? NewStoreId,
        PickupStoreChangeReason Reason,
        DateTimeOffset ChangedAt);

    /// <summary>Thrown by <c>IPickupStoreService.SetPickupStoreAsync</c> when a store cannot be selected. STORE-FR-006.</summary>
    public sealed class StoreNotSelectableException(string storeId, StoreSelectionCheck reason, string? message = null)
        : InvalidOperationException(message ?? $"Store '{storeId}' cannot be selected: {reason}.")
    {
        public string StoreId { get; } = storeId;

        public StoreSelectionCheck Reason { get; } = reason;
    }

    /// <summary>ASAP or a Scheduled pickup slot (glossary: Pickup Time, D-04).</summary>
    public enum PickupTimeKind
    {
        Asap,
        Scheduled,
    }

    /// <summary>When the order will be ready (glossary: Pickup Time). D-04.</summary>
    public sealed record PickupTime(PickupTimeKind Kind, DateTimeOffset? SlotStart, DateTimeOffset EstimatedAt)
    {
        public static PickupTime Asap(DateTimeOffset estimate) => new(PickupTimeKind.Asap, null, estimate);

        public static PickupTime Scheduled(PickupSlot slot) => new(PickupTimeKind.Scheduled, slot.Start, slot.Start);
    }

    /// <summary>Which channels a kind of message may use. US-ACCT-06.</summary>
    public sealed record ChannelSet(bool Push, bool Email, bool Sms);

    /// <summary>Notification and privacy settings. US-ACCT-06 S1–S3.</summary>
    public sealed record Preferences(
        ChannelSet OrderUpdates,
        ChannelSet Marketing,
        bool AnalyticsConsent,
        DateTimeOffset? MarketingConsentAt,
        DateTimeOffset UpdatedAt)
    {
        /// <summary>US-ACCT-06 S1 defaults: order updates on, marketing off, analytics on.</summary>
        public static Preferences Default { get; } = new(
            OrderUpdates: new ChannelSet(Push: true, Email: true, Sms: true),
            Marketing: new ChannelSet(Push: false, Email: false, Sms: false),
            AnalyticsConsent: true,
            MarketingConsentAt: null,
            UpdatedAt: DateTimeOffset.MinValue);
    }

    /// <summary>Cart totals, computed only by <c>CartRules.Summarize</c>. CART-FR-005.</summary>
    public sealed record PriceSummary(
        Money Subtotal,
        Money Discount,
        Money EstimatedTax,
        Money EstimatedTotal,
        int ItemCount,
        int ExcludedLineCount);

    /// <summary>A code that applies a discount to an eligible Cart (glossary: Promo Code, R3). CART-FR-014.</summary>
    public sealed record PromoCode(
        string Code,
        PromoDiscountKind Kind,
        decimal Value,
        Money? MinimumSubtotal,
        IImmutableList<string> EligibleMenuItemIds,
        DateTimeOffset? StartsAt,
        DateTimeOffset? EndsAt,
        bool SingleUsePerMember,
        Money DiscountApplied);

    /// <summary>How a promo discounts. CART-FR-014.</summary>
    public enum PromoDiscountKind
    {
        Percent,
        Amount,
    }

    /// <summary>Why a promo was rejected or removed. CART-FR-014.</summary>
    public enum PromoRejection
    {
        NotFound,
        Expired,
        NotYetActive,
        BelowMinimum,
        NoEligibleItems,
        AlreadyUsed,
        OneCodePerOrder,
    }

    /// <summary>Result of promo validation. CART-FR-014.</summary>
    public sealed record PromoValidationResult(bool IsValid, PromoCode? Promo, PromoRejection? Reason, Money? MinimumSubtotal);

    /// <summary>Itemized, shareable record of a paid order (glossary: Receipt). ORDER-FR-013.</summary>
    public sealed record Receipt(
        string OrderId,
        string OrderNumber,
        DateTimeOffset IssuedAt,
        string StoreName,
        string StoreAddress,
        IImmutableList<OrderLine> Lines,
        Money Subtotal,
        Money Discount,
        Money Tax,
        Money Total,
        PaymentMethodType PaymentMethod,
        string? Last4,
        PickupTime PickupTime,
        Uri DocumentUrl,
        Uri ShareUrl);

    /// <summary>Result of <c>ItemSelectionRules.Toggle</c>. MENU-FR-005, MENU-FR-007.</summary>
    public sealed record SelectionChange(IImmutableList<OptionSelection> Selections, bool MaxReached);

    /// <summary>A latitude/longitude pair. A device position is never serialized to the server (NFR-SEC-05).</summary>
    public sealed record GeoPoint(double Latitude, double Longitude);

    /// <summary>A Hearth &amp; Crumb bakery location (glossary: Store). STORE-FR-001 etc.</summary>
    public sealed partial record Store(
        [property: System.ComponentModel.DataAnnotations.Key] string Id,
        string Name,
        StoreAddress Address,
        GeoPoint Location,
        string Phone,
        string TimeZoneId,
        Uri? PhotoUrl,
        StoreAmenity Amenities,
        IImmutableList<OpeningHours> WeeklyHours,
        IImmutableList<SpecialHours> SpecialHours,
        bool IsAcceptingOrders,
        string? NotAcceptingOrdersReason,
        int AsapEstimateMinutes,
        decimal TaxRate,
        bool IsActive);

    /// <summary>A store's postal address. STORE-FR-001, STORE-FR-008.</summary>
    public sealed record StoreAddress(
        string Line1,
        string? Line2,
        string City,
        string Region,
        string PostalCode,
        string Country = "US")
    {
        /// <summary>Single-line text used for directions (STORE-FR-009) and search matching (STORE-FR-003).</summary>
        public string FormatSingleLine() =>
            string.Join(", ", new[] { Line1, Line2, City, $"{Region} {PostalCode}" }.Where(s => !string.IsNullOrWhiteSpace(s)));
    }

    /// <summary>Store amenities (US-STORE-04 S1). STORE-FR-008.</summary>
    [Flags]
    public enum StoreAmenity
    {
        None = 0,
        Seating = 1,
        WiFi = 2,
        Parking = 4,
        AccessibleEntrance = 8,
    }

    /// <summary>Availability of one Menu Item at one store. MENU-FR-009 .. MENU-FR-012.</summary>
    public sealed record StoreAvailability(
        string MenuItemId,
        string StoreId,
        Availability Status,
        DateTimeOffset? AvailableFrom,
        DateTimeOffset UpdatedAt);

    /// <summary>Menu payload for a store. StoreId null = store-agnostic catalog. MENU-FR-001, MENU-FR-017.</summary>
    public sealed record StoreMenu(
        string? StoreId,
        IImmutableList<Category> Categories,
        IImmutableList<MenuItem> MenuItems,
        DateTimeOffset UpdatedAt);

    /// <summary>Result of <c>IStoreService.GetStoresAsync</c>, cache-first. STORE-FR-011.</summary>
    public sealed record StoreCatalog(IImmutableList<Store> Stores, DateTimeOffset RetrievedAt, bool IsFromCache);

    /// <summary>A store with its distance from a search origin (null when no origin). STORE-FR-001.</summary>
    public sealed record StoreWithDistance(Store Store, double? DistanceMiles);

    /// <summary>How a store search resolved. STORE-FR-001, STORE-FR-003.</summary>
    public enum StoreSearchOutcome
    {
        Nearby,
        PlaceMatches,
        NameMatches,
        NoMatches,
        NoneNearby,
        All,
    }

    /// <summary>Produced by <c>StoreSearchRules</c>. STORE-FR-001, STORE-FR-003.</summary>
    public sealed record StoreSearchResult(
        string? Query,
        GeoPoint? Origin,
        string? OriginLabel,
        StoreSearchOutcome Outcome,
        IImmutableList<StoreWithDistance> Stores);

    /// <summary>Result of <c>StoreSelectionRules.Check</c>. STORE-FR-006, STORE-FR-007.</summary>
    public enum StoreSelectionCheck
    {
        Allowed,
        NotAcceptingOrders,
        Inactive,
        RequiresSwitchWarning,
        AlreadySelected,
    }

    /// <summary>Open state of a store at an instant.</summary>
    public enum StoreOpenState
    {
        Open,
        ClosingSoon,
        Closed,
    }

    /// <summary>Derived (not persisted). Produced by <c>StoreHoursRules.GetStatus</c>. STORE-FR-004, SC-STORE-004.</summary>
    public sealed record StoreStatus(
        StoreOpenState State,
        DateTime? ClosesAtLocal,
        DateTime? NextOpenLocal,
        bool IsSpecialHours,
        string? SpecialHoursReason);

    /// <summary>Derived (not persisted). One row of <c>StoreHoursRules.GetWeek</c>. STORE-FR-008.</summary>
    public sealed record StoreDayHours(
        DateOnly Date,
        DayOfWeek Day,
        TimeOnly? Opens,
        TimeOnly? Closes,
        bool IsToday,
        SpecialHours? Special);
}
