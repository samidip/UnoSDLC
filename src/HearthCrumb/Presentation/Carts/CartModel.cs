using System.Globalization;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Presentation.Menu;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;
using Microsoft.UI.Xaml;
using Uno.Extensions.Reactive.Messaging;
using PriceTotals = HearthCrumb.Models.PriceSummary;

namespace HearthCrumb.Presentation.Carts;

/// <summary>
/// Model of the <c>Cart</c> route and of the Expanded side panel in Menu (004 ui-contract §1).
/// US-CART-01: lines with name, options, quantity and price; totals; "Go to checkout".
/// US-CART-02: quantity −/+ (below 1 asks to remove, <see cref="PendingRemoval"/>), Edit in 002's ItemDetail with the result replacing
/// the line in place, Remove with Undo for 6 s (<see cref="LastRemoved"/>), empty state, side panel.
/// US-CART-03: notices (merged on sign-in, expired, synced elsewhere) and the "Synced across your devices" line for Members.
/// US-CART-04: revalidates on open (CART-FR-011); flags, "Price changed from", "Available from", substitutes, and the reason
/// checkout is blocked; Checkout revalidates again and navigates only when nothing blocks it.
/// The <see cref="Cart"/> state follows <c>EntityMessage&lt;Cart&gt;</c> by <c>CartId</c>; everything else is derived from it.
/// </summary>
public partial record CartModel
{
    /// <summary>How long Undo stays available after a removal (US-CART-02 S4: at least 5 s).</summary>
    public static readonly TimeSpan UndoDuration = TimeSpan.FromSeconds(6);

    private readonly ICartService _cartService;
    private readonly INavigator _navigator;
    private readonly ITelemetry _telemetry;
    private readonly IStoreService? _stores;
    private readonly IMenuService? _menu;
    private readonly IConnectivity _connectivity;
    private int _undoVersion;

    /// <summary>Raised by <see cref="Retry"/>: re-runs <see cref="LoadAsync"/> (004 ui-contract command <c>Retry()</c>).</summary>
    private readonly Signal _reload = new();

    public CartModel(
        ICartService cartService,
        IMessenger messenger,
        INavigator navigator,
        IConnectivity connectivity,
        ITelemetry telemetry,
        IServiceProvider services)
    {
        _cartService = cartService;
        _navigator = navigator;
        _telemetry = telemetry;
        _connectivity = connectivity;
        _stores = services.GetService<IStoreService>();
        _menu = services.GetService<IMenuService>();

        messenger.Observe(Cart, c => c.CartId);

        // D-09: Checkout follows connectivity. Weak so the singleton IConnectivity does not keep this page model alive.
        var weak = new WeakReference<CartModel>(this);
        EventHandler<bool>? handler = null;
        handler = (_, online) =>
        {
            if (weak.TryGetTarget(out var model)) _ = model.IsOnline.UpdateAsync(_ => online, CancellationToken.None);
            else connectivity.Changed -= handler;
        };
        connectivity.Changed += handler;
    }

    /// <summary>The device Cart, revalidated on open (CART-FR-011).</summary>
    /// <remarks>
    /// Fed by <c>Feed.Async(LoadAsync, _reload)</c> rather than <c>State.Async</c>: the error card's Retry must reload the Cart,
    /// and a FeedView refresh of the derived <see cref="Lines"/> never reached a <c>State.Async</c> loader (Retry did nothing,
    /// found by MCP UI test cart-error).
    /// </remarks>
    public IState<Cart> Cart => State.FromFeed(this, Feed.Async(LoadAsync, _reload));

    /// <summary>The Cart's Pickup Store name and tax rate (003 <c>Store.TaxRate</c>, research R7).</summary>
    public IFeed<CartStoreInfo> Store => Cart.SelectAsync(GetStoreAsync);

    /// <summary>Lines with their display keys and status texts. Empty Cart → None → empty state (US-CART-02 S5).</summary>
    public IListFeed<CartLineItem> Lines => Feed.Combine(Cart, Store).SelectAsync(BuildLinesAsync).AsListFeed();

    /// <summary>Pending notices (AutomationIds <c>Cart.Notice.&lt;Kind&gt;</c>). US-CART-03, US-CART-04.</summary>
    public IListFeed<CartNoticeItem> Notices => Cart.Select(c => c.Notices.Select(CartNoticeItem.From).ToImmutableList()).AsListFeed();

    /// <summary>"5 items" (AutomationId <c>Cart.Title</c>).</summary>
    public IFeed<string> Title => Cart.Select(c => c.ItemCount == 1
        ? Strings.Get("Cart.Title.One")
        : Strings.Format("Cart.Title.Format", c.ItemCount));

    /// <summary>Header: store name and, for Members, "Synced across your devices · 9:41 AM" (US-CART-03 S2).</summary>
    public IFeed<CartHeader> Header => Feed.Combine(Cart, Store).Select(x => CartHeader.From(x.Item1, x.Item2));

    /// <summary>Estimated tax rate of the Cart's Pickup Store.</summary>
    public IFeed<decimal> TaxRate => Store.Select(s => s.TaxRate);

    /// <summary>Totals (CART-FR-005) via <see cref="CartRules.Summarize"/>.</summary>
    public IFeed<PriceTotals> Summary => Feed.Combine(Cart, TaxRate).Select(x => CartRules.Summarize(x.Item1, x.Item2));

    public IState<bool> IsOnline => State.Value(this, () => _connectivity.IsOnline);

    /// <summary>Summary + checkout availability for the footer; None while the Cart is empty.</summary>
    public IFeed<CartFooter> Footer => Feed.Combine(Cart, TaxRate, IsOnline)
        .Where(x => !x.Item1.IsEmpty)
        .Select(x => CartFooter.From(x.Item1, x.Item2, x.Item3));

    /// <summary>Limit reason after a refused change (AutomationId <c>Cart.LimitMessage</c>, US-CART-01 S4).</summary>
    public IState<string> LimitMessage => State.Value(this, () => string.Empty);

    /// <summary>"Remove Latte from your cart?" after − at quantity 1 (AutomationId <c>Cart.RemoveConfirm</c>, US-CART-02 S2).</summary>
    public IState<RemovalPrompt> PendingRemoval => State.Value(this, () => RemovalPrompt.Hidden);

    /// <summary>"Removed Latte" + Undo for <see cref="UndoDuration"/> (AutomationIds <c>Cart.UndoBar</c>, <c>Cart.Undo</c>, US-CART-02 S4).</summary>
    public IState<UndoBar> LastRemoved => State.Value(this, () => UndoBar.Hidden);

    public async ValueTask Increase(CartLineItem item, CancellationToken ct) =>
        await SetQuantityAsync(item, item.Line.Quantity + 1, ct);

    /// <summary>US-CART-02 S2: at quantity 1, asks for confirmation before removing.</summary>
    public async ValueTask Decrease(CartLineItem item, CancellationToken ct)
    {
        if (item.Line.Quantity <= 1)
        {
            await PendingRemoval.UpdateAsync(_ => RemovalPrompt.For(item), ct);
            return;
        }
        await SetQuantityAsync(item, item.Line.Quantity - 1, ct);
    }

    /// <summary>"Remove" in the quantity-0 confirmation (AutomationId <c>Cart.RemoveConfirm.Remove</c>).</summary>
    public async ValueTask ConfirmRemove(CancellationToken ct)
    {
        var prompt = await PendingRemoval;
        await PendingRemoval.UpdateAsync(_ => RemovalPrompt.Hidden, ct);
        if (prompt is { IsOpen: true }) await RemoveLineAsync(prompt.LineId, ct);
    }

    /// <summary>"Cancel" in the quantity-0 confirmation (AutomationId <c>Cart.RemoveConfirm.Cancel</c>).</summary>
    public async ValueTask CancelRemove(CancellationToken ct) => await PendingRemoval.UpdateAsync(_ => RemovalPrompt.Hidden, ct);

    /// <summary>Remove a line (AutomationId <c>Cart.Line.&lt;key&gt;.Remove</c>), with Undo (US-CART-02 S4).</summary>
    public async ValueTask Remove(CartLineItem item, CancellationToken ct)
    {
        await PendingRemoval.UpdateAsync(_ => RemovalPrompt.Hidden, ct);
        await RemoveLineAsync(item.Line.LineId, ct);
    }

    /// <summary>Undo the last removal: the line returns at its previous position (CART-FR-006).</summary>
    public async ValueTask Undo(CancellationToken ct)
    {
        var bar = await LastRemoved;
        await LastRemoved.UpdateAsync(_ => UndoBar.Hidden, ct);
        if (bar is { IsOpen: true, Line: { } line }) await _cartService.RestoreLineAsync(line, bar.Index, ct);
    }

    public async ValueTask DismissUndo(CancellationToken ct) => await LastRemoved.UpdateAsync(_ => UndoBar.Hidden, ct);

    /// <summary>"Retry" on the load error card (AutomationId <c>Cart.Retry</c>, 004 ui-contract "Error"): loads the Cart again.</summary>
    public void Retry() => _reload.Raise();

    /// <summary>
    /// US-CART-02 S3, US-CART-04 S4: opens 002's ItemDetail in edit mode (pre-filled with the line) and replaces the line in place with
    /// the result (same LineId and position; merges with an identical line, CART-FR-006).
    /// </summary>
    public async ValueTask EditLine(CartLineItem item, CancellationToken ct)
    {
        var response = await _navigator.NavigateDataForResultAsync<ItemDetailArgs, CartLine>(
            this, new ItemDetailArgs(item.Line.MenuItemId, item.Line), cancellation: ct);
        if (response is null) return;
        var edited = (await response.Result).SomeOrDefault();
        if (edited is null) return;
        var result = await _cartService.ReplaceLineAsync(item.Line.LineId, edited, ct);
        await ShowLimitAsync(result, ct);
    }

    /// <summary>
    /// "Try Almond croissant" on a sold-out / not-offered line (AutomationId <c>Cart.Line.&lt;key&gt;.Substitute</c>, US-CART-04 S1):
    /// adds the suggested item (default options, same quantity) and removes the flagged line.
    /// </summary>
    public async ValueTask UseSubstitute(CartLineItem item, CancellationToken ct)
    {
        if (_menu is null || item.Line.SuggestedSubstituteId is not { } substituteId) return;
        if (await Cart is not { } cart) return;
        var substitute = await _menu.GetMenuItemAsync(substituteId, cart.StoreId, ct);
        if (substitute is null) return;
        var options = substitute.OptionGroups
            .SelectMany(g => g.Options.Where(o => o.IsDefault && o.IsAvailable).Select(o => new CartLineOption(g.Id, o.Id, o.Name, o.PriceModifier)))
            .ToImmutableList();
        var selections = options.GroupBy(o => o.OptionGroupId).Select(g => new OptionSelection(g.Key, g.Select(o => o.OptionId).ToImmutableList()));
        var request = new AddToCartRequest(Guid.NewGuid(), cart.StoreId, substitute.Id, substitute.Name, substitute.PhotoUrls.FirstOrDefault(),
            options, item.Line.Quantity, PricingRules.UnitPrice(substitute, selections));
        var added = await _cartService.AddLineAsync(request, ct);
        if (added.Outcome is CartMutationOutcome.Added or CartMutationOutcome.Merged)
        {
            await _cartService.RemoveLineAsync(item.Line.LineId, ct);
            _telemetry.Track(TelemetryEvents.CartSubstituteUsed, new Dictionary<string, object?>
            {
                ["fromItemId"] = item.Line.MenuItemId,
                ["toItemId"] = substitute.Id,
            });
        }
        await ShowLimitAsync(added, ct);
    }

    /// <summary>Dismiss a notice (AutomationId <c>Cart.Notice.&lt;Kind&gt;.Dismiss</c>).</summary>
    public async ValueTask DismissNotice(CartNoticeItem notice, CancellationToken ct) =>
        await _cartService.DismissNoticeAsync(notice.Notice.NoticeId, ct);

    /// <summary>
    /// "Go to checkout": revalidates at checkout start (CART-FR-011) and navigates to 005's <c>Checkout</c> route with the
    /// Cart only when nothing blocks it; otherwise the footer shows why.
    /// </summary>
    public async ValueTask Checkout(CancellationToken ct)
    {
        var result = await _cartService.RevalidateAsync(RevalidationTrigger.CheckoutStart, ct);
        if (!result.CanCheckout) return;
        await _navigator.NavigateRouteAsync(this, "Checkout", data: result.Cart, cancellation: ct);
    }

    private async ValueTask RemoveLineAsync(Guid lineId, CancellationToken ct)
    {
        var before = await Cart;
        var index = (before?.Lines ?? []).ToList().FindIndex(l => l.LineId == lineId);
        var result = await _cartService.RemoveLineAsync(lineId, ct);
        if (result.Outcome != CartMutationOutcome.Removed || result.Line is null) return;

        var version = Interlocked.Increment(ref _undoVersion);
        await LastRemoved.UpdateAsync(_ => UndoBar.For(result.Line, Math.Max(index, 0), version), ct);
        _ = HideUndoLaterAsync(version);
    }

    private async Task HideUndoLaterAsync(int version)
    {
        await Task.Delay(UndoDuration);
        await LastRemoved.UpdateAsync(b => b is not null && b.Version == version ? UndoBar.Hidden : b ?? UndoBar.Hidden, CancellationToken.None);
    }

    private async ValueTask SetQuantityAsync(CartLineItem item, int quantity, CancellationToken ct)
    {
        var result = await _cartService.SetQuantityAsync(item.Line.LineId, quantity, ct);
        await ShowLimitAsync(result, ct);
    }

    private async ValueTask ShowLimitAsync(CartMutationResult result, CancellationToken ct)
    {
        var limits = await _cartService.GetLimitsAsync(ct);
        var message = result.Outcome switch
        {
            CartMutationOutcome.LineLimitReached => Strings.Format("CartBadge.LineLimit.Format", limits.MaxPerLine),
            CartMutationOutcome.CartLimitReached => Strings.Format("CartBadge.CartLimit.Format", limits.MaxPerCart),
            _ => string.Empty,
        };
        await LimitMessage.UpdateAsync(_ => message, ct);
    }

    private async ValueTask<Cart> LoadAsync(CancellationToken ct)
    {
        var result = await _cartService.RevalidateAsync(RevalidationTrigger.CartOpened, ct);
        var cart = result.Cart;
        _telemetry.Track(TelemetryEvents.CartReviewOpened, new Dictionary<string, object?>
        {
            ["lineCount"] = cart.Lines.Count,
            ["itemCount"] = cart.ItemCount,
            ["cartHash"] = CartHash(cart),
        });
        return cart;
    }

    /// <summary>SC-CART-001: a stable hash of what the customer reviewed (item, options, quantity, unit price); 005 compares it at submit.</summary>
    public static string CartHash(Cart cart)
    {
        var text = string.Join(";", cart.Lines.Select(l => $"{l.ConfigurationKey}x{l.Quantity}@{l.UnitPrice.Amount.ToString(CultureInfo.InvariantCulture)}"));
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes)[..16];
    }

    private async ValueTask<CartStoreInfo> GetStoreAsync(Cart cart, CancellationToken ct)
    {
        if (_stores is null || string.IsNullOrEmpty(cart.StoreId)) return new CartStoreInfo(cart.StoreId, cart.StoreId, 0m);
        try
        {
            var store = await _stores.GetStoreAsync(cart.StoreId, ct);
            return new CartStoreInfo(cart.StoreId, store?.Name ?? cart.StoreId, store?.TaxRate ?? 0m);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new CartStoreInfo(cart.StoreId, cart.StoreId, 0m); // Totals stay usable; the final tax comes from 005's quote.
        }
    }

    private async ValueTask<IImmutableList<CartLineItem>> BuildLinesAsync((Cart Cart, CartStoreInfo Store) x, CancellationToken ct)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var id in x.Cart.Lines.Select(l => l.SuggestedSubstituteId).OfType<string>().Distinct())
        {
            try
            {
                if (_menu is not null && await _menu.GetMenuItemAsync(id, x.Cart.StoreId, ct) is { } item) names[id] = item.Name;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // No substitute button without a name.
            }
        }
        return CartLineItem.From(x.Cart, x.Store.Name, names);
    }
}

/// <summary>The Cart's Pickup Store for display and tax. US-CART-02, US-CART-04.</summary>
public sealed record CartStoreInfo(string StoreId, string Name, decimal TaxRate);

/// <summary>Cart header: store and sync line (AutomationIds <c>Cart.Store</c>, <c>Cart.SyncStatus</c>). US-CART-03 S2.</summary>
public sealed record CartHeader(string StoreName, string SyncText, Visibility SyncVisibility, Visibility StoreVisibility)
{
    public static CartHeader From(Cart cart, CartStoreInfo store)
    {
        var member = cart.Owner is MemberOwner;
        // Device time: when this device last saw the Cart change (not a store time).
        var sync = member ? Strings.Format("Cart.SyncStatus.Format", cart.UpdatedAt.ToLocalTime().ToString("t", CultureInfo.CurrentCulture)) : string.Empty;
        return new CartHeader(store.Name, sync, member ? Visibility.Visible : Visibility.Collapsed,
            string.IsNullOrEmpty(store.Name) ? Visibility.Collapsed : Visibility.Visible);
    }
}

/// <summary>A Cart Line as shown on the Cart page and panel, with its AutomationIds (<c>Cart.Line.&lt;key&gt;.*</c>). US-CART-01, -02, -04.</summary>
public sealed partial record CartLineItem(
    CartLine Line,
    string DisplayKey,
    string Details,
    string LinePriceText,
    int MaxPerLine,
    string FlagText,
    string PriceChangedText,
    string AvailableFromText,
    string SubstituteText,
    string EditText)
{
    /// <summary>MVUX key: the stable line id.</summary>
    [System.ComponentModel.DataAnnotations.Key]
    public Guid LineId => Line.LineId;

    public string Name => Line.ItemName;

    public int Quantity => Line.Quantity;

    public bool IsExcluded => CartRules.IsExcludedFromTotals(Line.Validation);

    public double ContentOpacity => IsExcluded ? 0.6 : 1.0;

    public Visibility FlagVisibility => Show(FlagText);

    public Visibility PriceChangedVisibility => Show(PriceChangedText);

    public Visibility AvailableFromVisibility => Show(AvailableFromText);

    public Visibility SubstituteVisibility => Show(SubstituteText);

    /// <summary>Sold-out / not-offered lines offer Substitute and Remove instead of the stepper (design Cart-Compact).</summary>
    public Visibility StepperVisibility => Line.Validation is CartLineValidation.SoldOut or CartLineValidation.NotOffered ? Visibility.Collapsed : Visibility.Visible;

    public Visibility EditVisibility => StepperVisibility;

    public string Id => $"Cart.Line.{DisplayKey}";

    public string NameId => Id + ".Name";

    public string OptionsId => Id + ".Options";

    public string PriceId => Id + ".Price";

    public string PhotoId => Id + ".Photo";

    public string EditId => Id + ".Edit";

    public string RemoveId => Id + ".Remove";

    public string FlagId => Id + ".Flag";

    public string PriceChangedId => Id + ".PriceChanged";

    public string AvailableFromId => Id + ".AvailableFrom";

    public string SubstituteAutomationId => Id + ".Substitute";

    public string EditName => Strings.Format("Cart.Line.Edit.AutomationName.Format", Name);

    public string RemoveName => Strings.Format("Cart.Line.Remove.AutomationName.Format", Name);

    /// <summary>Screen-reader summary of the line: "Latte, Large · Oat · $5.60 each, quantity 2, $11.20" (+ status).</summary>
    public string AccessibleName =>
        string.Join(". ", new[] { Strings.Format("Cart.Line.AutomationName.Format", Name, Details, Quantity, LinePriceText), FlagText, PriceChangedText, AvailableFromText }
            .Where(s => !string.IsNullOrEmpty(s)));

    public static IImmutableList<CartLineItem> From(Cart cart, string storeName, IReadOnlyDictionary<string, string> substituteNames)
    {
        var keys = CartRules.DisplayKeys(cart);
        return cart.Lines.Select(l => Create(l, keys[l.LineId], storeName, substituteNames)).ToImmutableList();
    }

    private static CartLineItem Create(CartLine line, string key, string storeName, IReadOnlyDictionary<string, string> substituteNames)
    {
        var each = Strings.Format("Cart.Line.Each.Format", line.UnitPrice.Format());
        var details = string.Join(" · ", line.Options.Select(o => o.Name).Append(each));
        var excluded = CartRules.IsExcludedFromTotals(line.Validation);
        var price = excluded ? Strings.Get("Cart.Line.NotInTotal") : line.LinePrice.Format();
        var flag = line.Validation switch
        {
            CartLineValidation.SoldOut => Strings.Format("Cart.Line.Flag.SoldOut.Format", storeName),
            CartLineValidation.NotOffered => Strings.Format("Cart.Line.Flag.NotOffered.Format", storeName),
            CartLineValidation.OptionUnavailable => Strings.Format("Cart.Line.Flag.OptionUnavailable.Format", storeName),
            _ => string.Empty,
        };
        var changed = line.PreviousUnitPrice is { } before && before != line.UnitPrice
            ? Strings.Format("Cart.Line.PriceChanged.Format", before.Format(), line.UnitPrice.Format())
            : string.Empty;
        // Store-local time of day (003 "Time zone"), formatted like the rest of the app.
        var availableFrom = line.Validation == CartLineValidation.AvailableLater && line.AvailableFrom is { } from
            ? Strings.Format("Cart.Line.AvailableFrom.Format", from.ToString("t", CultureInfo.CurrentCulture))
            : string.Empty;
        var substitute = line.SuggestedSubstituteId is { } id && substituteNames.TryGetValue(id, out var name) && excluded
            ? Strings.Format("Cart.Line.Substitute.Format", name)
            : string.Empty;
        var edit = line.Validation == CartLineValidation.OptionUnavailable ? Strings.Get("Cart.Line.ChooseOption") : Strings.Get("Cart.Line.Edit");
        return new CartLineItem(line, key, details, price, CartLimits.Default.MaxPerLine, flag, changed, availableFrom, substitute, edit);
    }

    private static Visibility Show(string text) => string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
}

/// <summary>A notice as shown on the Cart (AutomationIds <c>Cart.Notice.&lt;Kind&gt;</c>, <c>.Dismiss</c>). US-CART-03, US-CART-04.</summary>
public sealed partial record CartNoticeItem(CartNotice Notice, string Title, string Message, string Glyph)
{
    [System.ComponentModel.DataAnnotations.Key]
    public Guid NoticeId => Notice.NoticeId;

    public string Id => $"Cart.Notice.{Notice.Kind}";

    public string DismissId => Id + ".Dismiss";

    public string DismissName => Strings.Format("Cart.Notice.Dismiss.AutomationName.Format", Title);

    public string AccessibleName => $"{Title}. {Message}";

    public static CartNoticeItem From(CartNotice notice)
    {
        string Arg(int i) => i < notice.Args.Count ? notice.Args[i] : string.Empty;
        var (title, message, glyph) = notice.Kind switch
        {
            CartNoticeKind.Merged => (Strings.Get("Cart.Notice.Merged.Title"), MergedMessage(Arg(0), Arg(1), Arg(2), Arg(3)), ""),
            CartNoticeKind.Expired => (Strings.Get("Cart.Notice.Expired.Title"), Strings.Get("Cart.Notice.Expired.Message"), ""),
            CartNoticeKind.PriceChanged => (Strings.Get("Cart.Notice.PriceChanged.Title"), Strings.Format("Cart.Notice.PriceChanged.Format", Arg(1)), ""),
            CartNoticeKind.StoreChanged => (Strings.Format("Cart.Notice.StoreChanged.Title.Format", Arg(0)),
                Strings.Format("Cart.Notice.StoreChanged.Format", Arg(1), Arg(2), Arg(3)), ""),
            CartNoticeKind.SyncConflict => (Strings.Get("Cart.Notice.SyncConflict.Title"), Strings.Get("Cart.Notice.SyncConflict.Message"), ""),
            CartNoticeKind.PromoRemoved => (Strings.Get("Cart.Notice.PromoRemoved.Title"), Arg(0), ""),
            _ => (Strings.Get("Cart.Notice.Limit.Title"), string.Empty, ""),
        };
        return new CartNoticeItem(notice, title, message, glyph);
    }

    private static string MergedMessage(string combined, string added, string capped, string dropped)
    {
        var parts = new List<string> { Strings.Format("Cart.Notice.Merged.Format", combined, added) };
        if (!string.IsNullOrEmpty(capped)) parts.Add(Strings.Format("Cart.Notice.Merged.Capped.Format", capped));
        if (!string.IsNullOrEmpty(dropped)) parts.Add(Strings.Format("Cart.Notice.Merged.Dropped.Format", dropped));
        return string.Join(" ", parts);
    }
}

/// <summary>The quantity-0 confirmation (AutomationId <c>Cart.RemoveConfirm</c>). US-CART-02 S2.</summary>
public sealed record RemovalPrompt(bool IsOpen, string Message, Guid LineId)
{
    public static RemovalPrompt Hidden { get; } = new(false, string.Empty, Guid.Empty);

    public static RemovalPrompt For(CartLineItem item) =>
        new(true, Strings.Format("Cart.RemoveConfirm.Message.Format", item.Name), item.Line.LineId);
}

/// <summary>The Undo bar after a removal (AutomationIds <c>Cart.UndoBar</c>, <c>Cart.Undo</c>). US-CART-02 S4.</summary>
public sealed record UndoBar(bool IsOpen, string Message, CartLine? Line, int Index, int Version)
{
    public static UndoBar Hidden { get; } = new(false, string.Empty, null, 0, 0);

    public static UndoBar For(CartLine line, int index, int version) =>
        new(true, Strings.Format("Cart.UndoBar.Message.Format", line.ItemName), line, index, version);
}

/// <summary>Footer content: totals and whether checkout can start (CART-FR-005, CART-FR-011, D-09). US-CART-02, US-CART-04.</summary>
public sealed record CartFooter(PriceTotals Summary, decimal TaxRate, bool CanCheckout, string BlockedReason, string ExcludedText)
{
    public Visibility BlockedVisibility => string.IsNullOrEmpty(BlockedReason) ? Visibility.Collapsed : Visibility.Visible;

    public Visibility ExcludedVisibility => string.IsNullOrEmpty(ExcludedText) ? Visibility.Collapsed : Visibility.Visible;

    public static CartFooter From(Cart cart, decimal taxRate, bool isOnline)
    {
        var blockers = CartRules.CheckoutBlockers(cart, isOnline);
        var optionLine = cart.Lines.FirstOrDefault(l => l.Validation == CartLineValidation.OptionUnavailable);
        var unavailable = cart.Lines.Where(l => l.Validation is CartLineValidation.SoldOut or CartLineValidation.NotOffered).Select(l => l.ItemName).Distinct().ToList();
        var reason = blockers.Contains(CheckoutBlocker.Offline) ? Strings.Get("Cart.Blocked.Offline")
            : unavailable.Count > 0 ? Strings.Format("Cart.Blocked.Unavailable.Format", string.Join(", ", unavailable))
            : optionLine is not null ? Strings.Format("Cart.Blocked.OptionUnavailable.Format", optionLine.ItemName)
            : blockers.Contains(CheckoutBlocker.InvalidLines) ? Strings.Get("Cart.Blocked.InvalidLines")
            : string.Empty;
        var summary = CartRules.Summarize(cart, taxRate);
        var excluded = summary.ExcludedLineCount switch
        {
            0 => string.Empty,
            1 => Strings.Get("Cart.Excluded.One"),
            var n => Strings.Format("Cart.Excluded.Format", n),
        };
        return new CartFooter(summary, taxRate, blockers.Count == 0, reason, excluded);
    }
}
