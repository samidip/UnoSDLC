using System.Runtime.CompilerServices;
using System.Threading.Channels;
using HearthCrumb.Abstractions;

namespace HearthCrumb.Presentation.Orders;

/// <summary>Shared feed sources for the Order models. D-09.</summary>
internal static class OrderFeeds
{
    /// <summary>Current online state, then every change (D-09: checkout is disabled offline).</summary>
    public static async IAsyncEnumerable<bool> ObserveOnline(IConnectivity connectivity, [EnumeratorCancellation] CancellationToken ct)
    {
        var channel = Channel.CreateUnbounded<bool>();
        void OnChanged(object? s, bool online) => channel.Writer.TryWrite(online);
        connectivity.Changed += OnChanged;
        try
        {
            yield return connectivity.IsOnline;
            while (await channel.Reader.WaitToReadAsync(ct).ConfigureAwait(false))
            {
                while (channel.Reader.TryRead(out var online)) yield return online;
            }
        }
        finally
        {
            connectivity.Changed -= OnChanged;
        }
    }
}
