using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Services;
using Microsoft.UI.Xaml;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Presentation.Controls;

/// <summary>
/// Model of the global CartBadge's add confirmation (ui-contract §2). US-CART-01 S1 and S4: after every add attempt
/// (<see cref="CartAddAttemptedMessage"/> from <c>ICartService</c>) it shows a non-blocking confirmation with
/// "View cart", or the limit reason. The count itself comes from <c>MainModel.CartCount</c> (US-CART-01 S3).
/// One instance per CartBadge, created with the badge's region services so <see cref="ViewCart"/> navigates from it.
/// It also hosts the app-wide Cart notice (ui-contract §2 <c>CartNoticeHost</c>, task T056): the newest merge, expiry or sync-conflict
/// notice not shown yet (US-CART-03 S3, S4, edge case "Offline"), with View cart and Dismiss. MainPage belongs to the shell, so the
/// host lives in the header badge, which is on every primary screen.
/// </summary>
public partial record CartBadgeModel
{
    /// <summary>How long an "Added" confirmation stays (ui-contract: 4 s).</summary>
    public static readonly TimeSpan AddedDuration = TimeSpan.FromSeconds(4);

    /// <summary>Limit reasons stay a little longer so they can be read (WCAG 2.2.1 spirit).</summary>
    public static readonly TimeSpan LimitDuration = TimeSpan.FromSeconds(8);

    /// <summary>Notice kinds shown app-wide; price and store-change notices are shown on the Cart itself.</summary>
    private static readonly CartNoticeKind[] GlobalKinds = [CartNoticeKind.Merged, CartNoticeKind.Expired, CartNoticeKind.SyncConflict];

    /// <summary>Notices already shown once (process-wide, so a re-created header does not repeat them).</summary>
    private static readonly HashSet<Guid> Shown = [];

    private readonly INavigator _navigator;
    private readonly ICartService? _cart;
    private int _version;

    public CartBadgeModel(IMessenger messenger, INavigator navigator, IServiceProvider services)
    {
        _navigator = navigator;
        _cart = services.GetService<ICartService>();
        messenger.Register<CartBadgeModel, CartAddAttemptedMessage>(this, static (r, m) => _ = r.ShowAsync(m));
        messenger.Register<CartBadgeModel, EntityMessage<Cart>>(this, static (r, m) => _ = r.ShowNoticeAsync(m.Value));
        _ = ShowInitialNoticeAsync();
    }

    /// <summary>The app-wide notice (AutomationId <c>CartNoticeHost.Notice</c>), or <see cref="CartGlobalNotice.Hidden"/>.</summary>
    public IState<CartGlobalNotice> Notice => State.Value(this, () => CartGlobalNotice.Hidden);

    /// <summary>"View cart" on the notice (AutomationId <c>CartNoticeHost.ViewCart</c>).</summary>
    public async ValueTask ViewCartFromNotice(CancellationToken ct)
    {
        await Notice.UpdateAsync(_ => CartGlobalNotice.Hidden, ct);
        await _navigator.NavigateRouteAsync(this, "Cart", cancellation: ct);
    }

    /// <summary>Hides the notice (AutomationId <c>CartNoticeHost.Dismiss</c>); it stays on the Cart until dismissed there.</summary>
    public async ValueTask DismissNotice(CancellationToken ct) => await Notice.UpdateAsync(_ => CartGlobalNotice.Hidden, ct);

    private async Task ShowInitialNoticeAsync()
    {
        try
        {
            if (_cart is not null && await _cart.GetCartAsync(CancellationToken.None) is { } cart) await ShowNoticeAsync(cart);
        }
        catch (Exception)
        {
            // The badge never fails the shell.
        }
    }

    private async Task ShowNoticeAsync(Cart cart)
    {
        CartNotice? notice;
        lock (Shown)
        {
            notice = cart.Notices.LastOrDefault(n => GlobalKinds.Contains(n.Kind) && !Shown.Contains(n.NoticeId));
            if (notice is not null) Shown.Add(notice.NoticeId);
        }
        if (notice is null) return;
        await Notice.UpdateAsync(_ => CartGlobalNotice.For(notice), CancellationToken.None);
    }

    /// <summary>The confirmation currently shown (or <see cref="CartAddConfirmation.Hidden"/>).</summary>
    public IState<CartAddConfirmation> Confirmation => State.Value(this, () => CartAddConfirmation.Hidden);

    /// <summary>"View cart" (AutomationId <c>CartBadge.ViewCart</c>): hides the confirmation and opens the Cart route.</summary>
    public async ValueTask ViewCart(CancellationToken ct)
    {
        await Confirmation.UpdateAsync(_ => CartAddConfirmation.Hidden, ct);
        await _navigator.NavigateRouteAsync(this, "Cart", cancellation: ct);
    }

    public async ValueTask Dismiss(CancellationToken ct) =>
        await Confirmation.UpdateAsync(_ => CartAddConfirmation.Hidden, ct);

    private async Task ShowAsync(CartAddAttemptedMessage message)
    {
        var confirmation = CartAddConfirmation.For(message, ++_version);
        if (confirmation is null) return;
        await Confirmation.UpdateAsync(_ => confirmation, CancellationToken.None);

        await Task.Delay(confirmation.IsLimit ? LimitDuration : AddedDuration);
        await Confirmation.UpdateAsync(c => c?.Version == confirmation.Version ? CartAddConfirmation.Hidden : c, CancellationToken.None);
    }
}

/// <summary>What the CartBadge confirmation shows. US-CART-01 S1, S4.</summary>
/// <param name="Message">"Added 2 × Latte to your cart" or the reason the add was refused.</param>
/// <param name="LimitText">The limit reason (AutomationId <c>CartBadge.LimitMessage</c>); empty when the add succeeded.</param>
public sealed record CartAddConfirmation(bool IsOpen, string Message, string LimitText, bool IsLimit, int Version)
{
    /// <summary>O-4: the limit row is collapsed (no padding) when there is no limit message.</summary>
    public Visibility LimitVisibility => string.IsNullOrEmpty(LimitText) ? Visibility.Collapsed : Visibility.Visible;

    public static CartAddConfirmation Hidden { get; } = new(false, string.Empty, string.Empty, false, 0);

    public static CartAddConfirmation? For(CartAddAttemptedMessage message, int version)
    {
        var request = message.Request;
        var limits = message.Limits;
        string? limit = message.Result.Outcome switch
        {
            CartMutationOutcome.LineLimitReached => Strings.Format("CartBadge.LineLimit.Format", limits.MaxPerLine),
            CartMutationOutcome.CartLimitReached => Strings.Format("CartBadge.CartLimit.Format", limits.MaxPerCart),
            CartMutationOutcome.StoreMismatch => Strings.Get("CartBadge.StoreMismatch"),
            _ => null,
        };
        return message.Result.Outcome switch
        {
            CartMutationOutcome.Added or CartMutationOutcome.Merged =>
                new CartAddConfirmation(true, Strings.Format("CartBadge.Added.Format", request.Quantity, request.ItemName), string.Empty, false, version),
            _ when limit is not null =>
                new CartAddConfirmation(true, Strings.Format("CartBadge.NotAdded.Format", request.ItemName), limit, true, version),
            _ => null,
        };
    }
}

/// <summary>The app-wide Cart notice (ui-contract §2 <c>CartNoticeHost</c>). US-CART-03 S3, S4.</summary>
public sealed record CartGlobalNotice(bool IsOpen, string Title, string Message)
{
    public static CartGlobalNotice Hidden { get; } = new(false, string.Empty, string.Empty);

    public static CartGlobalNotice For(CartNotice notice)
    {
        var item = Carts.CartNoticeItem.From(notice);
        return new CartGlobalNotice(true, item.Title, item.Message);
    }
}
