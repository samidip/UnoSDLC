using System.Runtime.CompilerServices;
using System.Threading.Channels;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Presentation;

/// <summary>
/// Cart part of the shell model (004). US-CART-01 S3: the header CartBadge shows the total item count on every primary
/// screen (CART-FR-004) and updates live from <c>EntityMessage&lt;Cart&gt;</c>.
/// </summary>
/// <remarks>
/// MainModel is shared by several areas and has no constructor; to avoid colliding with another area's constructor,
/// this partial reads its services from <see cref="CartShellServices"/>, set by the Cart startup task
/// (Infrastructure/AppServices.Cart.cs) before Main is shown.
/// </remarks>
public partial record MainModel
{
    /// <summary>Total item count of the device Cart. CART-FR-004.</summary>
    public IFeed<int> CartCount => Feed.AsyncEnumerable(CartShellServices.WatchItemCountAsync);
}

/// <summary>Services for the shell's Cart count (see <see cref="MainModel"/> remarks). US-CART-01 S3.</summary>
public static class CartShellServices
{
    private static ICartService? _cart;
    private static IMessenger _messenger = WeakReferenceMessenger.Default;

    public static void Initialize(ICartService cart, IMessenger messenger)
    {
        _cart = cart;
        _messenger = messenger;
    }

    /// <summary>The current count, then every change, until <paramref name="ct"/> is cancelled.</summary>
    public static async IAsyncEnumerable<int> WatchItemCountAsync([EnumeratorCancellation] CancellationToken ct)
    {
        var changes = Channel.CreateUnbounded<int>(new UnboundedChannelOptions { SingleReader = true });
        var recipient = new object();
        _messenger.Register<object, EntityMessage<Cart>>(recipient, (_, m) => changes.Writer.TryWrite(CartRules.ItemCount(m.Value)));
        try
        {
            int initial;
            try
            {
                initial = _cart is null ? 0 : CartRules.ItemCount(await _cart.GetCartAsync(ct) ?? EmptyCart);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                initial = 0; // The badge never blocks the shell; the Cart page shows the error.
            }
            yield return initial;
            await foreach (var count in changes.Reader.ReadAllAsync(ct))
            {
                yield return count;
            }
        }
        finally
        {
            _messenger.UnregisterAll(recipient);
            GC.KeepAlive(recipient);
        }
    }

    private static readonly Cart EmptyCart = new(string.Empty, new GuestOwner(string.Empty), string.Empty,
        ImmutableList<CartLine>.Empty, null, ImmutableList<CartNotice>.Empty, ImmutableList<Guid>.Empty, default);
}
