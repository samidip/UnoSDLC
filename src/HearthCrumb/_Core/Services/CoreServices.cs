using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Services
{
    public partial interface IAccountService
    {
    }

    public partial interface IAuthService
    {
    }

    /// <summary>Per-store availability, refreshed at least every 60 s.</summary>
    public partial interface IAvailabilityService
    {
        ValueTask<IImmutableList<StoreAvailability>> GetAvailabilityAsync(string storeId, CancellationToken ct);

        /// <summary>Emits the store's availability on every refresh while observed. MENU-FR-010.</summary>
        IAsyncEnumerable<IImmutableList<StoreAvailability>> ObserveAvailability(string storeId, CancellationToken ct);
    }

    /// <summary>The device's Cart: single source of truth (research R1).</summary>
    public partial interface ICartService
    {
        ValueTask<Cart?> GetCartAsync(CancellationToken ct);

        ValueTask<CartLimits> GetLimitsAsync(CancellationToken ct);

        ValueTask<CartMutationResult> AddLineAsync(AddToCartRequest request, CancellationToken ct);

        ValueTask<CartMutationResult> SetQuantityAsync(Guid lineId, int quantity, CancellationToken ct);

        ValueTask<CartMutationResult> ReplaceLineAsync(Guid lineId, CartLine edited, CancellationToken ct);

        ValueTask<CartMutationResult> RemoveLineAsync(Guid lineId, CancellationToken ct);

        ValueTask<CartMutationResult> RestoreLineAsync(CartLine line, int index, CancellationToken ct);

        ValueTask<CartMutationResult> SetNoteAsync(Guid lineId, string? note, CancellationToken ct);

        ValueTask<CartRevalidationResult> RevalidateAsync(RevalidationTrigger trigger, CancellationToken ct);

        ValueTask<CartMergeResult> MergeOnSignInAsync(CancellationToken ct);

        ValueTask OnSignedOutAsync(CancellationToken ct);

        ValueTask<PromoValidationResult> ApplyPromoAsync(string code, CancellationToken ct);

        ValueTask<Cart> RemovePromoAsync(CancellationToken ct);

        ValueTask<Cart> DismissNoticeAsync(Guid noticeId, CancellationToken ct);

        ValueTask ClearAsync(CancellationToken ct);
    }

    /// <summary>Quote, pickup slots, submit with an idempotency key.</summary>
    public partial interface ICheckoutService
    {
        Task<CheckoutQuote> GetQuoteAsync(CheckoutDraft draft, CancellationToken ct);

        Task<IImmutableList<PickupSlot>> GetPickupSlotsAsync(string storeId, DateOnly date, CancellationToken ct);

        Task<SubmitResult> SubmitAsync(OrderSubmission submission, Guid idempotencyKey, CancellationToken ct);

        Task<SubmitResult> ResolveAttemptAsync(Guid idempotencyKey, CancellationToken ct);

        Task<DeliveryQuote> GetDeliveryQuoteAsync(string storeId, DeliveryDetails address, CancellationToken ct);
    }

    public partial interface IContentService
    {
    }

    public partial interface IFavoritesService
    {
    }

    public partial interface IIdentityService
    {
    }

    /// <summary>OS handoffs: maps, dialer, browser, clipboard (platform seam, F032, F044).</summary>
    public partial interface ILauncherService
    {
        bool CanCall { get; }

        ValueTask<bool> OpenUriAsync(Uri uri, CancellationToken ct = default);

        ValueTask CopyToClipboardAsync(string text, CancellationToken ct = default);
    }

    /// <summary>Location permission state and current position (platform seam, FCR-02).</summary>
    public partial interface ILocationService
    {
        bool DeniedThisSession { get; }

        GeoPoint? LastKnownPosition { get; }

        ValueTask<LocationPermission> CheckPermissionAsync(CancellationToken ct);

        ValueTask<LocationPermission> RequestPermissionAsync(CancellationToken ct);

        ValueTask<GeoPoint?> GetCurrentPositionAsync(CancellationToken ct);
    }

    public partial interface ILoyaltyService
    {
    }

    /// <summary>Categories, items and options per store.</summary>
    public partial interface IMenuService
    {
        ValueTask<StoreMenu> GetMenuAsync(string? storeId, CancellationToken ct);

        ValueTask<MenuItem?> GetMenuItemAsync(string menuItemId, string? storeId, CancellationToken ct);

        ValueTask<IImmutableList<MenuItem>> SearchAsync(string query, string? storeId, CancellationToken ct);
    }

    /// <summary>Push registration (platform seam, PD-10).</summary>
    public partial interface INotificationService
    {
        Task<NotificationPermission> GetPermissionAsync();

        Task<NotificationPermission> RequestPermissionAsync();

        Task<PushRegistration?> RegisterAsync(CancellationToken ct);

        event EventHandler<OrderLink> NotificationOpened;
    }

    /// <summary>Status stream, history, cancel, reorder.</summary>
    public partial interface IOrderService
    {
        IAsyncEnumerable<Order> ObserveOrderAsync(string orderId, TimeSpan interval, CancellationToken ct);

        Task<Order> GetOrderAsync(string orderId, CancellationToken ct);

        Task<Order> GetOrderByLinkAsync(string statusToken, CancellationToken ct);

        IAsyncEnumerable<Order?> ObserveActiveOrderAsync(CancellationToken ct);

        Task<OrderPage> GetOrdersAsync(string? cursor, int limit, CancellationToken ct);

        Task<Order?> GetLatestOrderAsync(CancellationToken ct);

        Task<CancelResult> CancelAsync(string orderId, CancellationToken ct);

        Task<ReorderPlan> GetReorderPlanAsync(string orderId, string storeId, CancellationToken ct);

        Task<Receipt> GetReceiptAsync(string orderId, CancellationToken ct);

        Task ResendConfirmationAsync(string orderId, string email, CancellationToken ct);

        Task ClaimGuestOrdersAsync(CancellationToken ct);

        Task RegisterPushDeviceAsync(PushRegistration registration, CancellationToken ct);
    }

    /// <summary>Tokenizes payment via the processor sheet (platform seam).</summary>
    public partial interface IPaymentService
    {
        Task<IImmutableList<PaymentMethodType>> GetAvailableMethodsAsync(CancellationToken ct);

        Task<PaymentTokenResult> TokenizeAsync(PaymentMethodType method, PaymentRequest request, CancellationToken ct);
    }

    /// <summary>Gets and sets the current Pickup Store and broadcasts the change.</summary>
    public partial interface IPickupStoreService
    {
        PickupStoreSelection? Current { get; }

        ValueTask<Store?> GetPickupStoreAsync(CancellationToken ct);

        ValueTask<PickupStoreRestoreResult> RestoreAsync(CancellationToken ct);

        ValueTask SetPickupStoreAsync(Store store, CancellationToken ct);
    }

    /// <summary>Promo validation (R3).</summary>
    public partial interface IPromoService
    {
        ValueTask<PromoValidationResult> ValidateAsync(string code, Cart cart, CancellationToken ct);
    }

    /// <summary>Share sheet on mobile; save or print on Desktop and Web (platform seam).</summary>
    public partial interface IShareService
    {
        ValueTask ShareLinkAsync(Uri link, string title, CancellationToken ct = default);

        ValueTask SaveOrPrintAsync(string fileName, string contentType, byte[] content, CancellationToken ct = default);
    }

    /// <summary>Stores list and search, hours, special hours, accepting-orders.</summary>
    public partial interface IStoreService
    {
        ValueTask<StoreCatalog> GetStoresAsync(CancellationToken ct);

        ValueTask<Store?> GetStoreAsync(string storeId, CancellationToken ct);

        ValueTask<StoreSearchResult> SearchAsync(string query, CancellationToken ct);
    }
}
