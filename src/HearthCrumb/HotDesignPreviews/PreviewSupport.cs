using HearthCrumb.Abstractions;
using HearthCrumb.Presentation.Account;
using HearthCrumb.Presentation.Carts;
using HearthCrumb.Services;
using Uno.Extensions.Toolkit;

namespace HearthCrumb.HotDesignPreviews;

// Design-time support for the Uno Platform Studio (Hot Design) previews in this folder.
// The Uno SDK excludes HotDesignPreviews/** from Release builds, so none of this ships.
// View models are built with the running app's root services (App.RootServices); only the seam that decides the
// state under preview is swapped for a stub, so each preview renders the real page in a fixed, repeatable state.

/// <summary>The FeedView state a Cart preview pins (home-cart.md "Cart" states, HomeCart-States board).</summary>
public enum PreviewCartMode
{
    /// <summary>Revalidation never completes: FeedView ProgressTemplate (<c>Cart.Progress</c>).</summary>
    Loading,

    /// <summary>A Cart with no lines: FeedView NoneTemplate (<c>Cart.Empty</c>, US-CART-02 S5).</summary>
    Empty,

    /// <summary>Revalidation fails: FeedView ErrorTemplate (<c>Cart.Error</c> + <c>Cart.Retry</c>).</summary>
    Error,
}

internal static class PreviewServices
{
    public static IServiceProvider Root => App.RootServices
        ?? throw new InvalidOperationException("Hot Design previews need the running app: start it in Debug, then open Previews.");

    /// <summary>Builds <typeparamref name="T"/> from the root services; <paramref name="overrides"/> win over registrations by type.</summary>
    public static T Create<[System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)] T>(params object[] overrides) => ActivatorUtilities.CreateInstance<T>(Root, overrides);

    /// <summary>A Cart page view model pinned to <paramref name="mode"/>.</summary>
    public static CartViewModel Cart(PreviewCartMode mode) =>
        Create<CartViewModel>(new PreviewCartService(mode), NavigatorOrThrow());

    /// <summary>The Cart page view model on the app's real (Mock-mode) Cart, for the Value state.</summary>
    public static CartViewModel CartFromApp() => Create<CartViewModel>(NavigatorOrThrow());

    /// <summary>A Settings view model showing <paramref name="theme"/> as the selected Appearance, isolated from the app's settings.</summary>
    public static SettingsViewModel Settings(AppTheme theme) =>
        Create<SettingsViewModel>(new PreviewThemeService(theme), new PreviewOfflineCache());

    private static INavigator NavigatorOrThrow() => App.RootNavigator
        ?? throw new InvalidOperationException("Hot Design previews need the running app's navigator.");
}

/// <summary><see cref="ICartService"/> that holds the Cart in one FeedView state. Mutations are refused (previews are read-only).</summary>
internal sealed class PreviewCartService(PreviewCartMode mode) : ICartService
{
    private static readonly Cart EmptyCart = new(
        CartId: "preview-cart",
        Owner: new GuestOwner("preview-device"),
        StoreId: "elm-street",
        Lines: ImmutableList<CartLine>.Empty,
        AppliedPromo: null,
        Notices: ImmutableList<CartNotice>.Empty,
        RecentRequestIds: ImmutableList<Guid>.Empty,
        UpdatedAt: DateTimeOffset.Now);

    public async ValueTask<CartRevalidationResult> RevalidateAsync(RevalidationTrigger trigger, CancellationToken ct) =>
        new(await CartAsync(ct), trigger, ImmutableList<CartLineChange>.Empty, ImmutableList<CheckoutBlocker>.Empty);

    public async ValueTask<Cart?> GetCartAsync(CancellationToken ct) => await CartAsync(ct);

    public ValueTask<CartLimits> GetLimitsAsync(CancellationToken ct) => ValueTask.FromResult(CartLimits.Default);

    public ValueTask<CartMutationResult> AddLineAsync(AddToCartRequest request, CancellationToken ct) => throw ReadOnly();

    public ValueTask<CartMutationResult> SetQuantityAsync(Guid lineId, int quantity, CancellationToken ct) => throw ReadOnly();

    public ValueTask<CartMutationResult> ReplaceLineAsync(Guid lineId, CartLine edited, CancellationToken ct) => throw ReadOnly();

    public ValueTask<CartMutationResult> RemoveLineAsync(Guid lineId, CancellationToken ct) => throw ReadOnly();

    public ValueTask<CartMutationResult> RestoreLineAsync(CartLine line, int index, CancellationToken ct) => throw ReadOnly();

    public ValueTask<CartMutationResult> SetNoteAsync(Guid lineId, string? note, CancellationToken ct) => throw ReadOnly();

    public ValueTask<CartMergeResult> MergeOnSignInAsync(CancellationToken ct) => throw ReadOnly();

    public ValueTask OnSignedOutAsync(CancellationToken ct) => ValueTask.CompletedTask;

    public ValueTask<PromoValidationResult> ApplyPromoAsync(string code, CancellationToken ct) => throw ReadOnly();

    public ValueTask<Cart> RemovePromoAsync(CancellationToken ct) => throw ReadOnly();

    public ValueTask<Cart> DismissNoticeAsync(Guid noticeId, CancellationToken ct) => throw ReadOnly();

    public ValueTask ClearAsync(CancellationToken ct) => ValueTask.CompletedTask;

    private async ValueTask<Cart> CartAsync(CancellationToken ct)
    {
        switch (mode)
        {
            case PreviewCartMode.Loading:
                await Task.Delay(Timeout.Infinite, ct);
                throw new OperationCanceledException(ct);
            case PreviewCartMode.Error:
                throw new InvalidOperationException("Preview: the Cart could not be loaded.");
            default:
                return EmptyCart;
        }
    }

    private static NotSupportedException ReadOnly() => new("Hot Design preview: the Cart is read-only.");
}

/// <summary><see cref="IThemeService"/> that only reports a theme, so a preview's Appearance picker never re-themes the app.</summary>
internal sealed class PreviewThemeService(AppTheme theme) : IThemeService
{
    public AppTheme Theme { get; private set; } = theme;

    public bool IsDark => Theme == AppTheme.Dark;

    public event EventHandler<AppTheme>? ThemeChanged;

    public Task<bool> SetThemeAsync(AppTheme value)
    {
        Theme = value;
        ThemeChanged?.Invoke(this, value);
        return Task.FromResult(true);
    }

    public Task InitializeAsync() => Task.CompletedTask;
}

/// <summary>In-memory <see cref="IOfflineCache"/>, so toggling a switch in a preview never changes the app's saved settings.</summary>
internal sealed class PreviewOfflineCache : IOfflineCache
{
    private readonly Dictionary<string, object> _entries = new(StringComparer.Ordinal);

    public ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default) =>
        ValueTask.FromResult(_entries.TryGetValue(key, out var value) ? new Cached<T>((T)value, DateTimeOffset.Now) : null);

    public ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default)
    {
        _entries[key] = value!;
        return ValueTask.CompletedTask;
    }

    public ValueTask RemoveAsync(string key, CancellationToken ct = default)
    {
        _entries.Remove(key);
        return ValueTask.CompletedTask;
    }

    public ValueTask ClearAsync(CancellationToken ct = default)
    {
        _entries.Clear();
        return ValueTask.CompletedTask;
    }
}
