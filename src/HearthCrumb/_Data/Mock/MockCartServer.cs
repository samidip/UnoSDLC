using System.Collections.Immutable;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;

namespace HearthCrumb.Data.Mock;

/// <summary>The back-office's Member Carts in Mock mode (task T015, research R12): in-memory, keyed by MemberId, seeded from Seed/carts.json.</summary>
public sealed class MockCartServer
{
    private readonly IClock _clock;
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Cart> _carts = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, DateTimeOffset> _removedAt = [];
    private DateTimeOffset _last;
    private bool _seeded;

    public MockCartServer(IClock clock, MockControl control)
    {
        _clock = clock;
        control.RemoteCartChangeRequested += (member, item, quantity) => SimulateRemoteChange(member, item, quantity);
        control.ServerCartsResetRequested += Reset;
    }

    public Cart? Get(string memberId)
    {
        lock (_gate)
        {
            EnsureSeeded();
            return _carts.GetValueOrDefault(memberId);
        }
    }

    public Cart Put(string memberId, Cart cart)
    {
        lock (_gate)
        {
            EnsureSeeded();
            var stamp = Stamp();
            var stored = cart with { Owner = new MemberOwner(memberId), Notices = ImmutableList<CartNotice>.Empty, UpdatedAt = stamp, ETag = NewETag() };
            _carts[memberId] = stored;
            return stored;
        }
    }

    public void SetStore(string memberId, string storeId)
    {
        lock (_gate)
        {
            EnsureSeeded();
            var cart = _carts.GetValueOrDefault(memberId) ?? Empty(memberId, storeId);
            _carts[memberId] = cart with { StoreId = storeId, UpdatedAt = Stamp(), ETag = NewETag() };
        }
    }

    public bool Apply(string memberId, string storeId, PendingCartOperation op)
    {
        lock (_gate)
        {
            EnsureSeeded();
            var cart = _carts.GetValueOrDefault(memberId) ?? Empty(memberId, storeId);
            var lines = cart.Lines;
            var lineId = op.LineId ?? op.Payload?.LineId;
            var index = lines.ToList().FindIndex(l => l.LineId == lineId);
            switch (op.Kind)
            {
                case CartOperationKind.AddLine:
                case CartOperationKind.RestoreLine:
                    if (op.Payload is null) return true;
                    lines = index >= 0 ? lines.SetItem(index, op.Payload) : lines.Add(op.Payload);
                    _removedAt.Remove(op.Payload.LineId);
                    break;
                case CartOperationKind.UpdateLine:
                    if (op.Payload is null) return true;
                    if (index < 0)
                    {
                        if (_removedAt.TryGetValue(op.Payload.LineId, out var removed) && removed > op.BaseUpdatedAt) return false;
                        lines = lines.Add(op.Payload);
                    }
                    else
                    {
                        if (lines[index].UpdatedAt > op.BaseUpdatedAt) return false;
                        lines = lines.SetItem(index, op.Payload);
                    }
                    break;
                case CartOperationKind.RemoveLine:
                    if (index < 0) return true;
                    lines = lines.RemoveAt(index);
                    _removedAt[lineId!.Value] = _clock.Now;
                    break;
            }
            _carts[memberId] = cart with { StoreId = string.IsNullOrEmpty(cart.StoreId) ? storeId : cart.StoreId, Lines = lines, UpdatedAt = Stamp(), ETag = NewETag() };
            return true;
        }
    }

    public void SimulateRemoteChange(string memberId, string menuItemId, int quantity)
    {
        lock (_gate)
        {
            EnsureSeeded();
            var stamp = Stamp();
            var cart = _carts.GetValueOrDefault(memberId) ?? Empty(memberId, "elm-street");
            var index = cart.Lines.ToList().FindIndex(l => l.MenuItemId == menuItemId);
            IImmutableList<CartLine> lines;
            if (index >= 0)
            {
                lines = quantity == 0
                    ? cart.Lines.RemoveAt(index)
                    : cart.Lines.SetItem(index, cart.Lines[index] with { Quantity = quantity, UpdatedAt = stamp });
                if (quantity == 0) _removedAt[cart.Lines[index].LineId] = stamp;
            }
            else if (quantity > 0 && NewLine(menuItemId, quantity, stamp) is { } line)
            {
                lines = cart.Lines.Add(line);
            }
            else
            {
                return;
            }
            _carts[memberId] = cart with { Lines = lines, UpdatedAt = stamp, ETag = NewETag() };
        }
    }

    private DateTimeOffset Stamp()
    {
        var now = _clock.Now;
        _last = now > _last ? now : _last.AddTicks(TimeSpan.TicksPerMillisecond);
        return _last;
    }

    private static string NewETag() => Guid.NewGuid().ToString("N")[..12];

    private Cart Empty(string memberId, string storeId) => new(
        "server-" + memberId, new MemberOwner(memberId), storeId, ImmutableList<CartLine>.Empty, null,
        ImmutableList<CartNotice>.Empty, ImmutableList<Guid>.Empty, _clock.Now, NewETag());

    private static CartLine? NewLine(string menuItemId, int quantity, DateTimeOffset now)
    {
        var item = SeedLoader.Load<StoreMenu>("menu.json").MenuItems.FirstOrDefault(i => i.Id == menuItemId);
        if (item is null) return null;
        var options = item.OptionGroups
            .SelectMany(g => g.Options.Where(o => o.IsDefault).Select(o => new CartLineOption(g.Id, o.Id, o.Name, o.PriceModifier)))
            .ToImmutableList();
        var price = options.Aggregate(item.BasePrice, (acc, o) => acc + o.PriceDelta).Round();
        return new CartLine(Guid.NewGuid(), item.Id, item.Name, item.PhotoUrls.FirstOrDefault(), options, quantity, price, null, null,
            CartLineValidation.Valid, null, null, now);
    }

    private void Reset()
    {
        lock (_gate)
        {
            _carts.Clear();
            _removedAt.Clear();
            _seeded = false;
        }
    }

    private void EnsureSeeded()
    {
        if (_seeded) return;
        _seeded = true;
        var now = _clock.Now;
        foreach (var seed in SeedLoader.Load<CartSeedFile>("carts.json").Carts)
        {
            var lines = seed.Lines.Select(l => new CartLine(Guid.NewGuid(), l.MenuItemId, l.ItemName, null, l.Options.ToImmutableList(),
                l.Quantity, l.UnitPrice, null, null, CartLineValidation.Valid, null, null, now.AddDays(-1))).ToImmutableList();
            _carts[seed.MemberId] = new Cart("server-" + seed.MemberId, new MemberOwner(seed.MemberId), seed.StoreId, lines, null,
                ImmutableList<CartNotice>.Empty, ImmutableList<Guid>.Empty, now.AddDays(-1), NewETag());
        }
    }

    private sealed record CartSeedFile(IReadOnlyList<CartSeed> Carts);

    private sealed record CartSeed(string MemberId, string StoreId, IReadOnlyList<CartLineSeed> Lines);

    private sealed record CartLineSeed(string MenuItemId, string ItemName, int Quantity, Money UnitPrice, IReadOnlyList<CartLineOption> Options);
}
