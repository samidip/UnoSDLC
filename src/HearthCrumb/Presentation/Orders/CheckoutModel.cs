using System.Diagnostics;
using HearthCrumb.Abstractions;
using HearthCrumb.Data;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation.Orders;

/// <summary>
/// Checkout for ASAP pickup, Guest + card (WI-ORDER-01a). Starts with Cart revalidation (CART-FR-011) and proceeds only
/// when it can check out; quotes the Cart; validates Guest contact; tokenizes the card (never card data, NFR-SEC-01);
/// submits with an idempotency key persisted before payment (NFR-REL-03); clears the Cart and opens OrderConfirmation.
/// US-ORDER-01. ORDER-FR-001, ORDER-FR-002, ORDER-FR-003, ORDER-FR-004, ORDER-FR-005, ORDER-FR-006, ORDER-FR-019, D-09.
/// </summary>
public partial record CheckoutModel
{
    private readonly INavigator _navigator;
    private readonly ICartService _cart;
    private readonly IStoreService _stores;
    private readonly ICheckoutService _checkout;
    private readonly IPaymentService _payment;
    private readonly IConnectivity _connectivity;
    private readonly IClock _clock;
    private readonly IOfflineCache _cache;
    private readonly ITelemetry _telemetry;
    private readonly Signal _reload = new();
    private readonly Stopwatch _sinceStart = new();
    private int _submitting;
    private bool _startTracked;
    private CheckoutAttempt? _attempt;

    public CheckoutModel(
        INavigator navigator, ICartService cart, IStoreService stores, ICheckoutService checkout, IPaymentService payment,
        IConnectivity connectivity, IClock clock, IOfflineCache cache, ITelemetry telemetry, IConfiguration config)
    {
        _navigator = navigator;
        _cart = cart;
        _stores = stores;
        _checkout = checkout;
        _payment = payment;
        _connectivity = connectivity;
        _clock = clock;
        _cache = cache;
        _telemetry = telemetry;
        CardHostText = Strings.Get(config.GetDataMode() == DataMode.Mock ? "Checkout.CardHost.Mock" : "Checkout.CardHost.Live");
    }

    /// <summary>Revalidated Cart, Pickup Store, ASAP availability and quote. ORDER-FR-001, ORDER-FR-002.</summary>
    public IFeed<CheckoutSession> Session => Feed.Async(LoadAsync, _reload);

    /// <summary>D-09.</summary>
    public IFeed<bool> IsOnline => Feed.AsyncEnumerable(ct => OrderFeeds.ObserveOnline(_connectivity, ct));

    /// <summary>Where the processor's card element is hosted (WebView2 in Api mode, R-01; a test card in Mock mode).</summary>
    public string CardHostText { get; }

    public IState<string> Name => State.Value(this, () => "");

    public IState<string> Email => State.Value(this, () => "");

    public IState<string> Phone => State.Value(this, () => "");

    public IState<string> NameError => State.Value(this, () => "");

    public IState<string> EmailError => State.Value(this, () => "");

    public IState<string> PhoneError => State.Value(this, () => "");

    /// <summary>Decline reason, conflict or network message (US-ORDER-01 S6).</summary>
    public IState<string> ErrorMessage => State.Value(this, () => "");

    /// <summary>True after a decline: shows Try again and Use a different card.</summary>
    public IState<bool> IsDeclined => State.Value(this, () => false);

    public IState<bool> IsSubmitting => State.Value(this, () => false);

    /// <summary>Place order. Disabled while executing; a re-entrancy guard ignores a second tap (R-02). US-ORDER-01 S5–S7.</summary>
    public async ValueTask PlaceOrder(CheckoutSession session, CancellationToken ct)
    {
        if (Interlocked.Exchange(ref _submitting, 1) == 1) return;
        try
        {
            await ErrorMessage.UpdateAsync(_ => "", ct);
            await IsDeclined.UpdateAsync(_ => false, ct);
            if (!session.CanPlaceOrder || session.Quote is not { } quote) return;

            // ORDER-FR-003: Guest contact required and validated
            var contact = new CustomerContact(await Name ?? "", await Email ?? "", await Phone ?? "");
            var validation = CheckoutRules.ValidateContact(contact);
            await NameError.UpdateAsync(_ => FieldError("Name", validation.Name), ct);
            await EmailError.UpdateAsync(_ => FieldError("Email", validation.Email), ct);
            await PhoneError.UpdateAsync(_ => FieldError("Phone", validation.Phone), ct);
            if (!validation.IsValid) return;
            contact = CheckoutRules.Normalize(contact);

            // D-09
            if (!_connectivity.IsOnline)
            {
                await ErrorMessage.UpdateAsync(_ => Strings.Get("Checkout.OfflineNotice.Text"), ct);
                return;
            }

            await IsSubmitting.UpdateAsync(_ => true, ct);

            // ORDER-FR-005: the attempt (idempotency key) is persisted before any payment call
            var cartHash = CheckoutRules.ComputeCartHash(session.Cart);
            var pending = _attempt ?? await PendingAttemptReconciler.LoadAsync(_cache, ct);
            var attempt = pending is { State: not AttemptState.Succeeded } p && p.CartHash == cartHash
                ? p
                : CheckoutRules.BeginAttempt(quote, cartHash, _clock.Now);
            _attempt = attempt;
            await PendingAttemptReconciler.SaveAsync(_cache, attempt, ct);

            // A previous attempt with this key may already have succeeded (lost response): never pay twice.
            var result = await TryResolveAsync(attempt.IdempotencyKey, ct);
            if (result?.State is not (AttemptState.Succeeded or AttemptState.InProgress))
            {
                // ORDER-FR-004, NFR-SEC-01: only a single-use token, never card data
                var token = await _payment.TokenizeAsync(PaymentMethodType.Card,
                    new PaymentRequest(quote.Total, session.StoreName, Strings.Format("Checkout.PaymentLabel.Format", session.StoreName)), ct);
                if (token.Cancelled) return;
                if (token.Token is null)
                {
                    await ShowDeclineAsync(token.ErrorCode, ct);
                    return;
                }

                var submission = new OrderSubmission(quote.QuoteId, contact, PickupTime.Asap(quote.AsapEstimate), FulfillmentMethod.Pickup, null, token.Token);
                try
                {
                    result = await _checkout.SubmitAsync(submission, attempt.IdempotencyKey, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    // NFR-REL-03: unknown outcome → ask the back-office about this key
                    result = await TryResolveAsync(attempt.IdempotencyKey, ct);
                }
            }

            await HandleResultAsync(session, attempt, result, ct);
        }
        finally
        {
            await IsSubmitting.UpdateAsync(_ => false, CancellationToken.None);
            Interlocked.Exchange(ref _submitting, 0);
        }
    }

    /// <summary>"Use a different card": clears the decline so the card element can be re-entered. US-ORDER-01 S6.</summary>
    public async ValueTask ChooseOtherMethod(CancellationToken ct)
    {
        await ErrorMessage.UpdateAsync(_ => "", ct);
        await IsDeclined.UpdateAsync(_ => false, ct);
    }

    /// <summary>Cart cannot be checked out (CART-FR-011): back to the Cart to fix it.</summary>
    public async ValueTask BackToCart(CancellationToken ct) => await _navigator.NavigateBackAsync(this, cancellation: ct);

    private async ValueTask<CheckoutSession> LoadAsync(CancellationToken ct)
    {
        // CART-FR-011, ORDER-FR-001: revalidate at checkout start; proceed only when it can check out
        var revalidation = await _cart.RevalidateAsync(RevalidationTrigger.CheckoutStart, ct);
        var cart = revalidation.Cart;
        var store = await _stores.GetStoreAsync(cart.StoreId, ct) ?? throw new InvalidOperationException($"Unknown store {cart.StoreId}");
        var asap = CheckAsap(store);
        CheckoutQuote? quote = null;
        if (revalidation.CanCheckout)
        {
            var draft = new CheckoutDraft(store.Id, cart.CartId, FulfillmentMethod.Pickup,
                PickupTime.Asap(PickupSlotRules.EarliestAsap(_clock.Now, store.AsapEstimateMinutes)), null, PaymentMethodType.Card, null);
            quote = await _checkout.GetQuoteAsync(draft, ct);
        }

        if (!_startTracked)
        {
            _startTracked = true;
            _sinceStart.Restart();
            _telemetry.Track(TelemetryEvents.OrderCheckoutStarted, new Dictionary<string, object?>
            {
                ["storeId"] = store.Id,
                ["isGuest"] = cart.Owner is GuestOwner,
                ["cartItemCount"] = cart.ItemCount,
            });
        }
        return new CheckoutSession(cart, store, quote, asap, revalidation.CanCheckout);
    }

    private AsapAvailability CheckAsap(Store store)
    {
        try
        {
            return PickupSlotRules.CheckAsap(store, _clock.Now);
        }
        catch (NotImplementedException)
        {
            // 003 StoreHoursRules not implemented yet: fall back to the accepting-orders flag.
            return store.IsActive && store.IsAcceptingOrders ? AsapAvailability.Available : AsapAvailability.NotAccepting;
        }
    }

    private async ValueTask<SubmitResult?> TryResolveAsync(Guid key, CancellationToken ct)
    {
        try
        {
            return await _checkout.ResolveAttemptAsync(key, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            return null;
        }
    }

    private async ValueTask HandleResultAsync(CheckoutSession session, CheckoutAttempt attempt, SubmitResult? result, CancellationToken ct)
    {
        if (result is null)
        {
            // Outcome unknown: keep the key so a retry cannot double-charge (NFR-REL-03)
            Track(TelemetryEvents.OrderSubmitFailed, "network");
            await ErrorMessage.UpdateAsync(_ => Strings.Get("Checkout.Error.Network"), ct);
            return;
        }

        _attempt = CheckoutRules.NextAttempt(attempt, result);
        switch (result.State)
        {
            case AttemptState.Succeeded when result.Order is { } order:
                await PendingAttemptReconciler.ClearAsync(_cache, ct);
                _attempt = null;
                if (result.Replayed) _telemetry.Track(TelemetryEvents.OrderSubmitReplayed, new Dictionary<string, object?> { ["replayed"] = true });
                _telemetry.Track(TelemetryEvents.OrderSubmitSucceeded, new Dictionary<string, object?>
                {
                    ["orderId"] = order.OrderId,
                    ["isGuest"] = order.MemberId is null,
                    ["method"] = order.Payment.Method.ToString(),
                    ["pickupKind"] = order.PickupTime.Kind.ToString(),
                    ["durationMs"] = _sinceStart.ElapsedMilliseconds,
                });
                await _cart.ClearAsync(ct); // the Order holds the line snapshot now
                await _navigator.NavigateRouteAsync(this, "OrderConfirmation", qualifier: Qualifiers.ClearBackStack, data: order, cancellation: ct);
                break;

            case AttemptState.Declined:
                // US-ORDER-01 S6: Cart kept intact; a new key for the next try
                await PendingAttemptReconciler.ClearAsync(_cache, ct);
                Track(TelemetryEvents.OrderSubmitFailed, "declined");
                await ShowDeclineAsync(result.DeclineReason, ct);
                break;

            case AttemptState.Conflict:
                Track(TelemetryEvents.OrderSubmitFailed, "conflict");
                await ErrorMessage.UpdateAsync(_ => result.Conflict switch
                {
                    CheckoutConflict.StoreNotAccepting => Strings.Get("Checkout.Error.StoreNotAccepting"),
                    CheckoutConflict.QuoteChanged => Strings.Get("Checkout.Error.QuoteChanged"),
                    _ => Strings.Get("Checkout.Error.CartChanged"),
                }, ct);
                _reload.Raise(); // re-quote and re-check the store before the customer confirms again
                break;

            case AttemptState.InProgress:
                await ErrorMessage.UpdateAsync(_ => Strings.Get("Checkout.Error.InProgress"), ct);
                break;

            default:
                Track(TelemetryEvents.OrderSubmitFailed, "network");
                await ErrorMessage.UpdateAsync(_ => Strings.Get("Checkout.Error.Network"), ct);
                break;
        }
    }

    private async ValueTask ShowDeclineAsync(string? code, CancellationToken ct)
    {
        await ErrorMessage.UpdateAsync(_ => OrderText.DeclineReason(code), ct);
        await IsDeclined.UpdateAsync(_ => true, ct);
    }

    private void Track(string name, string reasonCode) =>
        _telemetry.Track(name, new Dictionary<string, object?> { ["reasonCode"] = reasonCode, ["method"] = PaymentMethodType.Card.ToString() });

    private static string FieldError(string field, ContactFieldError error) =>
        error == ContactFieldError.None ? "" : Strings.Get($"Checkout.Contact.{field}.Error.{error}");
}
