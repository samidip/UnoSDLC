using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using HearthCrumb.Rules;

namespace HearthCrumb.Models
{
    /// <summary>Location permission state reported by <c>ILocationService</c>. STORE-FR-002.</summary>
    public enum LocationPermission
    {
        NotDetermined,
        Granted,
        Denied,
        ServicesOff,
        Unsupported,
    }

    /// <summary>Dietary and allergen filters on the Menu. MENU-FR-013, MENU-FR-014, MENU-FR-015.</summary>
    public sealed record MenuFilter(
        IImmutableSet<DietaryTag> DietaryTags,
        IImmutableSet<Allergen> ExcludedAllergens,
        bool FromPreferences = false)
    {
        public static MenuFilter Empty { get; } = new(ImmutableHashSet<DietaryTag>.Empty, ImmutableHashSet<Allergen>.Empty);

        /// <summary>Badge count (US-MENU-06 S3).</summary>
        [JsonIgnore]
        public int ActiveCount => DietaryTags.Count + ExcludedAllergens.Count;
    }

    /// <summary>A product a customer can order (glossary: Menu Item). Key: Id. MENU-FR-002, MENU-FR-003, MENU-FR-005.</summary>
    public sealed partial record MenuItem(
        [property: System.ComponentModel.DataAnnotations.Key] string Id,
        string CategoryId,
        string Name,
        string ShortDescription,
        string Description,
        IImmutableList<string> PhotoUrls,
        Money BasePrice,
        IImmutableList<string> Ingredients,
        IImmutableSet<Allergen> Allergens,
        IImmutableSet<Allergen> MayContain,
        IImmutableSet<DietaryTag> DietaryTags,
        int CaloriesPerServing,
        IImmutableList<OptionGroup> OptionGroups,
        int SortOrder);

    /// <summary>Regular hours for one weekday. Both times null = closed all day. STORE-FR-004, STORE-FR-008.</summary>
    public sealed record OpeningHours(DayOfWeek Day, TimeOnly? Opens, TimeOnly? Closes);

    /// <summary>Store-local hours that override weekly hours on Date only. STORE-FR-004, STORE-FR-008.</summary>
    public sealed record SpecialHours(DateOnly Date, bool IsClosed, TimeOnly? Opens, TimeOnly? Closes, string Reason);

    /// <summary>A choice on a Menu Item (glossary: Option Group), e.g. Size or Milk. MENU-FR-005.</summary>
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

    /// <summary>One choice within an OptionGroup (glossary: Option). MENU-FR-005, MENU-FR-006.</summary>
    public sealed partial record Option(
        [property: System.ComponentModel.DataAnnotations.Key] string Id,
        string Name,
        Money PriceModifier,
        bool IsDefault = false,
        bool IsAvailable = true);

    /// <summary>The chosen Options for one Option Group (hand-off from 002 ItemDetail).</summary>
    public sealed record OptionSelection
    {
        [JsonConstructor]
        public OptionSelection(string OptionGroupId, IImmutableList<string> OptionIds)
        {
            this.OptionGroupId = OptionGroupId;
            this.OptionIds = OptionIds.OrderBy(id => id, StringComparer.Ordinal).ToImmutableList();
        }

        public OptionSelection(string optionGroupId, params IEnumerable<string> optionIds)
            : this(optionGroupId, optionIds.ToImmutableList())
        {
        }

        public string OptionGroupId { get; init; }

        public IImmutableList<string> OptionIds { get; init; }

        public bool Equals(OptionSelection? other) =>
            other is not null && OptionGroupId == other.OptionGroupId && OptionIds.SequenceEqual(other.OptionIds);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(OptionGroupId);
            foreach (var id in OptionIds) hash.Add(id);
            return hash.ToHashCode();
        }

        public void Deconstruct(out string optionGroupId, out IImmutableList<string> optionIds) =>
            (optionGroupId, optionIds) = (OptionGroupId, OptionIds);
    }

    /// <summary>A submitted, paid request for items from a Pickup Store (glossary: Order). ORDER-FR-002 etc.</summary>
    public sealed partial record Order(
        [property: System.ComponentModel.DataAnnotations.Key] string OrderId,
        string OrderNumber,
        string StoreId,
        string StoreName,
        string StoreAddress,
        string StorePhone,
        string StoreTimeZoneId,
        CustomerContact Customer,
        string? MemberId,
        FulfillmentMethod Fulfillment,
        PickupTime PickupTime,
        DeliveryDetails? Delivery,
        IImmutableList<OrderLine> Lines,
        Money Subtotal,
        Money Discount,
        Money Tax,
        Money Total,
        Payment Payment,
        OrderStatus Status,
        IImmutableList<OrderStatusEvent> History,
        DateTimeOffset EstimatedReadyAt,
        string? PickupInstructions,
        string? StatusToken,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        Money? DeliveryFee = null)
    {
        /// <summary>Customer may cancel only from Received (D-07). ORDER-FR-016.</summary>
        [JsonIgnore]
        public bool CanCancel => OrderStatusRules.CanCancel(Status);

        /// <summary>Not Picked Up, Cancelled or Delivered. ORDER-FR-008.</summary>
        [JsonIgnore]
        public bool IsActive => Status is not (OrderStatus.PickedUp or OrderStatus.Cancelled or OrderStatus.Delivered);
    }

    /// <summary>Snapshot of a purchased line, created from a CartLine at submit; never mutated.</summary>
    public sealed partial record OrderLine(
        [property: System.ComponentModel.DataAnnotations.Key] string LineId,
        string MenuItemId,
        string ItemName,
        IImmutableList<OrderLineOption> SelectedOptions,
        int Quantity,
        string? Note,
        Money UnitPrice,
        Money LineTotal);

    /// <summary>A chosen option snapshot on an Order Line.</summary>
    public sealed record OrderLineOption(string Name, Money PriceDelta);

    /// <summary>How the customer receives an order (glossary: Fulfillment Method). ORDER-FR-018.</summary>
    public enum FulfillmentMethod
    {
        Pickup,
        Delivery,
    }

    /// <summary>An order history row (US-ORDER-04 S1). ORDER-FR-012.</summary>
    public sealed partial record OrderSummary(
        [property: System.ComponentModel.DataAnnotations.Key] string OrderId,
        string OrderNumber,
        DateTimeOffset CreatedAt,
        string StoreName,
        string StoreTimeZoneId,
        string ItemSummary,
        Money Total,
        OrderStatus Status);

    /// <summary>A page of order history. ORDER-FR-012.</summary>
    public sealed record OrderPage(IImmutableList<OrderSummary> Items, string? NextCursor);

    /// <summary>Result of a customer cancel (US-ORDER-06). ORDER-FR-016, D-07.</summary>
    public sealed record CancelResult(
        bool Cancelled,
        Order Order,
        PaymentOutcome? RefundOutcome,
        string? RefusalReason,
        string StorePhone);

    /// <summary>Whether reordering a past order adds to or replaces the current Cart (US-ORDER-05 S3).</summary>
    public enum ReorderMode
    {
        Replace,
        Add,
    }

    /// <summary>A previous Order's lines re-priced for a store, ready to become Cart Lines. ORDER-FR-015.</summary>
    public sealed record ReorderPlan(
        string StoreId,
        IImmutableList<CartLine> AvailableLines,
        IImmutableList<UnavailableLine> UnavailableLines);

    /// <summary>A previous line that cannot be reordered. ORDER-FR-015.</summary>
    public sealed record UnavailableLine(string ItemName, UnavailableLineReason Reason);

    /// <summary>Why a line cannot be reordered (order-api.yaml).</summary>
    public enum UnavailableLineReason
    {
        SoldOut,
        NotOffered,
        OptionRemoved,
        AvailableFromLater,
    }

    /// <summary>Parsed order deep link (guest status token or order id). ORDER-FR-009.</summary>
    public sealed record OrderLink(string? StatusToken, string? OrderId);

    /// <summary>A device's push registration (US-ORDER-07).</summary>
    public sealed record PushRegistration(string DeviceId, PushPlatform Platform, string Token, bool Enabled);

    /// <summary>Push provider (order-api.yaml).</summary>
    public enum PushPlatform
    {
        Fcm,
        Apns,
        WebPush,
    }

    /// <summary>Notification permission state from <c>INotificationService</c> (US-ORDER-07).</summary>
    public enum NotificationPermission
    {
        NotGranted,
        Granted,
        Denied,
        Unsupported,
    }

    /// <summary>Order lifecycle stage (glossary: Order Status). ORDER-FR-007.</summary>
    public enum OrderStatus
    {
        Received,
        Preparing,
        ReadyForPickup,
        PickedUp,
        Cancelled,
        OutForDelivery,
        Delivered,
    }

    /// <summary>Who produced a status event.</summary>
    public enum StatusEventSource
    {
        System,
        Store,
    }

    /// <summary>One entry in an Order's status history. ORDER-FR-007.</summary>
    public sealed record OrderStatusEvent(OrderStatus Status, DateTimeOffset At, StatusEventSource Source);

    /// <summary>Payment method (D-03). ORDER-FR-004.</summary>
    public enum PaymentMethodType
    {
        Card,
        ApplePay,
        GooglePay,
    }

    /// <summary>Payment or refund outcome.</summary>
    public enum PaymentOutcome
    {
        Authorized,
        Captured,
        Declined,
        Refunded,
        RefundPending,
    }

    /// <summary>The payment on an Order. Never contains PAN, CVC, expiry, or wallet cryptograms (NFR-SEC-01).</summary>
    public sealed record Payment(
        string PaymentId,
        PaymentMethodType Method,
        string? Brand,
        string? Last4,
        Money Amount,
        PaymentOutcome Outcome,
        string ProcessorReference,
        IImmutableList<Refund> Refunds);

    /// <summary>A refund against a Payment (US-ORDER-06).</summary>
    public sealed record Refund(string RefundId, Money Amount, PaymentOutcome Outcome, DateTimeOffset At);

    /// <summary>Single-use processor token. Held in memory only; ToString redacts the token.</summary>
    public sealed record PaymentToken(string Token, PaymentMethodType Method, string? Brand, string? Last4)
    {
        public override string ToString() => $"PaymentToken {{ Method = {Method}, Brand = {Brand}, Last4 = {Last4}, Token = *** }}";
    }

    /// <summary>What the processor sheet is asked to authorize. ORDER-FR-004.</summary>
    public sealed record PaymentRequest(Money Amount, string StoreName, string OrderLabel);

    /// <summary>Result of <c>IPaymentService.TokenizeAsync</c>.</summary>
    public sealed record PaymentTokenResult(PaymentToken? Token, bool Cancelled, string? ErrorCode);

    /// <summary>One queued offline Cart mutation (outbox, research R4), persisted under <c>cart/outbox</c>.</summary>
    public sealed partial record PendingCartOperation(
        [property: System.ComponentModel.DataAnnotations.Key] Guid OperationId,
        CartOperationKind Kind,
        Guid? LineId,
        CartLine? Payload,
        DateTimeOffset BaseUpdatedAt);

    /// <summary>Line operations the outbox replays; one per cart-api.yaml line endpoint.</summary>
    public enum CartOperationKind
    {
        AddLine,
        UpdateLine,
        RemoveLine,
        RestoreLine,
    }

    /// <summary>A 15-minute window during store hours with limited order capacity (glossary: Pickup Slot). D-04, ORDER-FR-010.</summary>
    public sealed record PickupSlot(
        string StoreId,
        DateTimeOffset Start,
        DateTimeOffset End,
        int Capacity,
        int Remaining,
        bool IsSelectable = true,
        SlotUnavailableReason UnavailableReason = SlotUnavailableReason.None);

    /// <summary>Why a slot cannot be selected (US-ORDER-03 S2/S3).</summary>
    public enum SlotUnavailableReason
    {
        None,
        Full,
        Past,
        OutsideHours,
        BeforeItemAvailable,
        BeyondHorizon,
    }
}
