using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Cross-device Cart reconciliation (research R3). CART-FR-008. US-CART-03.</summary>
public static partial class CartSyncRules
{
    /// <summary>LWW per line by UpdatedAt; cart-level fields LWW on Cart.UpdatedAt. CART-FR-008.</summary>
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
                    lines.Add(SameContent(mine, remote) ? mine with { UpdatedAt = remote.UpdatedAt } : remote);
                }
            }
            else if (pendingRemovals.Contains(remote.LineId))
            {
                if (remote.UpdatedAt > pending.Where(p => p.LineId == remote.LineId).Select(p => p.BaseUpdatedAt).DefaultIfEmpty().Max())
                {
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
            if (ops.Count == 0) continue;
            var neverSent = ops.Any(p => p.Kind is CartOperationKind.AddLine or CartOperationKind.RestoreLine);
            if (neverSent || mine.UpdatedAt > server.UpdatedAt)
            {
                var index = local.Lines.IndexOf(mine);
                lines.Insert(Math.Min(index, lines.Count), mine);
            }
            else
            {
                conflicted = true;
            }
        }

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
