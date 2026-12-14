using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Cross-device Cart reconciliation (research R3). CART-FR-008. US-CART-03.</summary>
public static partial class CartSyncRules
{
    /// <summary>
    /// LWW per line by UpdatedAt; cart-level fields LWW on Cart.UpdatedAt. CART-FR-008.
    /// <list type="bullet">
    /// <item>A line on both sides: the newer <see cref="CartLine.UpdatedAt"/> wins.</item>
    /// <item>A line only on the device: kept while an outbox operation still has to send it (or it changed after the server's last
    /// change), otherwise it was removed on another device and goes.</item>
    /// <item>A line only on the server: added, unless the outbox still has to remove it.</item>
    /// </list>
    /// The device keeps its <see cref="Cart.CartId"/> (observers are keyed by it) and its notices. <c>Conflicted</c> is true only when
    /// a pending local edit was overridden or dropped by the server.
    /// </summary>
    public static (Cart Cart, bool Conflicted) Reconcile(Cart local, Cart server, IReadOnlyList<PendingCartOperation> pending)
    {
        ArgumentNullException.ThrowIfNull(local);
        ArgumentNullException.ThrowIfNull(server);
        pending ??= [];
        var pendingLines = pending.Where(p => p.LineId is not null).Select(p => p.LineId!.Value)
            .Concat(pending.Where(p => p.Payload is not null).Select(p => p.Payload!.LineId))
            .ToHashSet();
        var pendingRemovals = pending.Where(p => p.Kind == CartOperationKind.RemoveLine && p.LineId is not null)
            .Select(p => p.LineId!.Value).ToHashSet();
        var localById = local.Lines.ToDictionary(l => l.LineId);
        var conflicted = false;
        var lines = ImmutableList.CreateBuilder<CartLine>();

        // CART-FR-008: server order first, per-line last-write-wins.
        foreach (var remote in server.Lines)
        {
            if (localById.TryGetValue(remote.LineId, out var mine))
            {
                if (mine.UpdatedAt >= remote.UpdatedAt)
                {
                    lines.Add(mine);
                }
                else
                {
                    if (pendingLines.Contains(mine.LineId) && !SameContent(mine, remote)) conflicted = true;
                    // Keep device-only revalidation state (flags, previous price) when the content is unchanged.
                    lines.Add(SameContent(mine, remote) ? mine with { UpdatedAt = remote.UpdatedAt } : remote);
                }
            }
            else if (pendingRemovals.Contains(remote.LineId))
            {
                // Removed here, not yet sent: stays removed (re-applied outbox).
                if (remote.UpdatedAt > pending.Where(p => p.LineId == remote.LineId).Select(p => p.BaseUpdatedAt).DefaultIfEmpty().Max())
                {
                    // The other device changed it after our removal was based: its edit wins.
                    lines.Add(remote);
                    conflicted = true;
                }
            }
            else
            {
                lines.Add(remote);
            }
        }

        var serverIds = server.Lines.Select(l => l.LineId).ToHashSet();
        foreach (var mine in local.Lines.Where(l => !serverIds.Contains(l.LineId)))
        {
            var ops = pending.Where(p => p.LineId == mine.LineId || p.Payload?.LineId == mine.LineId).ToList();
            if (ops.Count == 0) continue; // synced before and removed on another device
            var neverSent = ops.Any(p => p.Kind is CartOperationKind.AddLine or CartOperationKind.RestoreLine);
            if (neverSent || mine.UpdatedAt > server.UpdatedAt)
            {
                // Not on the server yet, or edited here after the other device removed it: re-applied at its local position.
                var index = local.Lines.IndexOf(mine);
                lines.Insert(Math.Min(index, lines.Count), mine);
            }
            else
            {
                conflicted = true; // the remote removal is newer than the pending local edit
            }
        }

        // Cart-level fields: last-write-wins on Cart.UpdatedAt.
        var serverNewer = server.UpdatedAt > local.UpdatedAt;
        var ids = local.RecentRequestIds.Concat(server.RecentRequestIds).Distinct().ToImmutableList();
        if (ids.Count > CartRules.RecentRequestIdCapacity) ids = ids.RemoveRange(0, ids.Count - CartRules.RecentRequestIdCapacity);
        var cart = local with
        {
            Owner = server.Owner,
            StoreId = serverNewer && !string.IsNullOrEmpty(server.StoreId) ? server.StoreId : local.StoreId,
            AppliedPromo = serverNewer ? server.AppliedPromo : local.AppliedPromo,
            Lines = lines.ToImmutable(),
            RecentRequestIds = ids,
            UpdatedAt = serverNewer ? server.UpdatedAt : local.UpdatedAt,
            ETag = server.ETag,
        };
        return (cart, conflicted);
    }

    /// <summary>Same configuration, quantity and note (prices and flags are the device's revalidation state).</summary>
    public static bool SameContent(CartLine a, CartLine b) =>
        a.ConfigurationKey == b.ConfigurationKey && a.Quantity == b.Quantity && a.Note == b.Note;
}
