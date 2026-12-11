using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Pure Cart logic. CART-FR-001..006, CART-FR-009..013, CART-FR-015, D-06, D-09.</summary>
public static partial class CartRules
{
    /// <summary>Carts expire this long after UpdatedAt. CART-FR-010.</summary>
    public static readonly TimeSpan ExpiresAfter = TimeSpan.FromDays(7);

    /// <summary>How many add request ids are kept. CART-FR-015.</summary>
    public const int RecentRequestIdCapacity = 50;

    public static CartMutationResult AddLine(Cart cart, AddToCartRequest request, CartLimits limits, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(cart);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentOutOfRangeException.ThrowIfLessThan(request.Quantity, 1, nameof(request));

        if (cart.RecentRequestIds.Contains(request.RequestId))
        {
            var known = cart.Lines.FirstOrDefault(l => l.ConfigurationKey == ConfigurationKey(request.MenuItemId, request.Options));
            return new CartMutationResult(cart, CartMutationOutcome.Duplicate, known);
        }

        if (!cart.IsEmpty && !string.Equals(cart.StoreId, request.StoreId, StringComparison.Ordinal))
            return new CartMutationResult(cart, CartMutationOutcome.StoreMismatch, null);

        if (request.Quantity > limits.MaxPerLine)
            return new CartMutationResult(cart, CartMutationOutcome.LineLimitReached, null);

        var key = ConfigurationKey(request.MenuItemId, request.Options);
        var index = IndexOf(cart.Lines, l => l.ConfigurationKey == key);
        var existing = index >= 0 ? cart.Lines[index] : null;

        if (existing is not null && existing.Quantity + request.Quantity > limits.MaxPerLine)
            return new CartMutationResult(cart, CartMutationOutcome.LineLimitReached, existing);

        if (ItemCount(cart) + request.Quantity > limits.MaxPerCart)
            return new CartMutationResult(cart, CartMutationOutcome.CartLimitReached, existing);

        CartLine line;
        IImmutableList<CartLine> lines;
        CartMutationOutcome outcome;
        if (existing is not null)
        {
            line = existing with { Quantity = existing.Quantity + request.Quantity, UnitPrice = request.UnitPrice, UpdatedAt = now };
            lines = cart.Lines.SetItem(index, line);
            outcome = CartMutationOutcome.Merged;
        }
        else
        {
            line = new CartLine(
                LineId: Guid.NewGuid(),
                MenuItemId: request.MenuItemId,
                ItemName: request.ItemName,
                PhotoUrl: request.PhotoUrl,
                Options: request.Options.ToImmutableList(),
                Quantity: request.Quantity,
                UnitPrice: request.UnitPrice,
                PreviousUnitPrice: null,
                Note: null,
                Validation: CartLineValidation.Valid,
                SuggestedSubstituteId: null,
                AvailableFrom: null,
                UpdatedAt: now);
            lines = cart.Lines.Add(line);
            outcome = CartMutationOutcome.Added;
        }

        var ids = cart.RecentRequestIds.Add(request.RequestId);
        if (ids.Count > RecentRequestIdCapacity) ids = ids.RemoveRange(0, ids.Count - RecentRequestIdCapacity);

        var updated = cart with
        {
            StoreId = cart.IsEmpty ? request.StoreId : cart.StoreId,
            Lines = lines,
            RecentRequestIds = ids,
            UpdatedAt = now,
        };
        return new CartMutationResult(updated, outcome, line);
    }

    /// <summary>The merge identity of a configuration, equal to CartLine.ConfigurationKey. CART-FR-002.</summary>
    public static string ConfigurationKey(string menuItemId, IEnumerable<CartLineOption> options) =>
        menuItemId + "|" + string.Join(",", options.Select(o => o.OptionId).OrderBy(id => id, StringComparer.Ordinal));

    /// <summary>0 ⇒ remove; over limits ⇒ rejected outcome. CART-FR-003, CART-FR-006.</summary>
    public static CartMutationResult SetQuantity(Cart cart, Guid lineId, int quantity, CartLimits limits, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(cart);
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);
        var index = IndexOf(cart.Lines, l => l.LineId == lineId);
        if (index < 0) throw new ArgumentException($"No line {lineId} in the Cart.", nameof(lineId));
        var line = cart.Lines[index];

        if (quantity == 0) return RemoveLine(cart, lineId, now);

        if (quantity > limits.MaxPerLine) return new CartMutationResult(cart, CartMutationOutcome.LineLimitReached, line);
        if (ItemCount(cart) - line.Quantity + quantity > limits.MaxPerCart)
            return new CartMutationResult(cart, CartMutationOutcome.CartLimitReached, line);

        var updatedLine = line with { Quantity = quantity, UpdatedAt = now };
        return new CartMutationResult(cart with { Lines = cart.Lines.SetItem(index, updatedLine), UpdatedAt = now }, CartMutationOutcome.Updated, updatedLine);
    }

    /// <summary>In place; merges with an identical other line. CART-FR-006.</summary>
    public static CartMutationResult ReplaceLine(Cart cart, Guid lineId, CartLine edited, CartLimits limits, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(cart);
        ArgumentNullException.ThrowIfNull(edited);
        ArgumentNullException.ThrowIfNull(limits);
        var index = IndexOf(cart.Lines, l => l.LineId == lineId);
        if (index < 0) throw new ArgumentException($"No line {lineId} in the Cart.", nameof(lineId));
        var original = cart.Lines[index];
        if (edited.Quantity < 1) return RemoveLine(cart, lineId, now);

        if (edited.Quantity > limits.MaxPerLine) return new CartMutationResult(cart, CartMutationOutcome.LineLimitReached, original);

        var replacement = edited with
        {
            LineId = original.LineId,
            Note = edited.Note ?? original.Note,
            PreviousUnitPrice = null,
            Validation = CartLineValidation.Valid,
            SuggestedSubstituteId = null,
            AvailableFrom = null,
            UpdatedAt = now,
        };

        var otherIndex = IndexOf(cart.Lines, l => l.LineId != lineId && l.ConfigurationKey == replacement.ConfigurationKey);
        if (otherIndex >= 0)
        {
            var other = cart.Lines[otherIndex];
            var quantity = Math.Min(other.Quantity + replacement.Quantity, limits.MaxPerLine);
            if (ItemCount(cart) - original.Quantity - other.Quantity + quantity > limits.MaxPerCart)
                return new CartMutationResult(cart, CartMutationOutcome.CartLimitReached, original);
            var merged = other with { Quantity = quantity, UnitPrice = replacement.UnitPrice, PreviousUnitPrice = null, UpdatedAt = now };
            var lines = cart.Lines.SetItem(otherIndex, merged).RemoveAt(index);
            return new CartMutationResult(cart with { Lines = lines, UpdatedAt = now }, CartMutationOutcome.Merged, merged);
        }

        if (ItemCount(cart) - original.Quantity + replacement.Quantity > limits.MaxPerCart)
            return new CartMutationResult(cart, CartMutationOutcome.CartLimitReached, original);

        return new CartMutationResult(cart with { Lines = cart.Lines.SetItem(index, replacement), UpdatedAt = now }, CartMutationOutcome.Updated, replacement);
    }

    /// <summary>CART-FR-006.</summary>
    public static CartMutationResult RemoveLine(Cart cart, Guid lineId, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(cart);
        var index = IndexOf(cart.Lines, l => l.LineId == lineId);
        if (index < 0) throw new ArgumentException($"No line {lineId} in the Cart.", nameof(lineId));
        var line = cart.Lines[index];
        return new CartMutationResult(cart with { Lines = cart.Lines.RemoveAt(index), UpdatedAt = now }, CartMutationOutcome.Removed, line);
    }

    /// <summary>Undo restores the line at its previous position. CART-FR-006.</summary>
    public static CartMutationResult RestoreLine(Cart cart, CartLine line, int index, DateTimeOffset now, CartLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(cart);
        ArgumentNullException.ThrowIfNull(line);
        limits ??= CartLimits.Default;
        var existing = cart.Lines.FirstOrDefault(l => l.LineId == line.LineId);
        if (existing is not null) return new CartMutationResult(cart, CartMutationOutcome.Restored, existing);

        var sameIndex = IndexOf(cart.Lines, l => l.ConfigurationKey == line.ConfigurationKey);
        if (sameIndex >= 0)
        {
            var same = cart.Lines[sameIndex];
            var quantity = Math.Min(same.Quantity + line.Quantity, limits.MaxPerLine);
            if (ItemCount(cart) - same.Quantity + quantity > limits.MaxPerCart)
                return new CartMutationResult(cart, CartMutationOutcome.CartLimitReached, null);
            var merged = same with { Quantity = quantity, UpdatedAt = now };
            return new CartMutationResult(cart with { Lines = cart.Lines.SetItem(sameIndex, merged), UpdatedAt = now }, CartMutationOutcome.Merged, merged);
        }

        if (ItemCount(cart) + line.Quantity > limits.MaxPerCart) return new CartMutationResult(cart, CartMutationOutcome.CartLimitReached, null);

        var restored = line with { UpdatedAt = now };
        var at = Math.Clamp(index, 0, cart.Lines.Count);
        return new CartMutationResult(cart with { Lines = cart.Lines.Insert(at, restored), UpdatedAt = now }, CartMutationOutcome.Restored, restored);
    }

    /// <summary>&gt; 100 chars ⇒ NoteTooLong; trimmed; empty → null. CART-FR-013.</summary>
    public static CartMutationResult SetNote(Cart cart, Guid lineId, string? note, DateTimeOffset now) => throw new NotImplementedException();

    /// <summary>Excludes flagged lines; half-even rounding; tax at the store rate. CART-FR-005.</summary>
    public static PriceSummary Summarize(Cart cart, decimal taxRate)
    {
        ArgumentNullException.ThrowIfNull(cart);
        var included = cart.Lines.Where(l => !IsExcludedFromTotals(l.Validation)).ToList();
        var subtotal = PricingRules.Sum(included.Select(l => l.LinePrice));
        var discount = cart.AppliedPromo?.DiscountApplied.Round() ?? Money.Zero;
        if (discount > subtotal) discount = subtotal;
        var tax = PricingRules.Tax(subtotal - discount, taxRate);
        return new PriceSummary(
            Subtotal: subtotal,
            Discount: discount,
            EstimatedTax: tax,
            EstimatedTotal: (subtotal - discount + tax).Round(),
            ItemCount: included.Sum(l => l.Quantity),
            ExcludedLineCount: cart.Lines.Count - included.Count);
    }

    /// <summary>SoldOut, NotOffered and OptionUnavailable lines are not in the totals. CART-FR-005, CART-FR-011.</summary>
    public static bool IsExcludedFromTotals(CartLineValidation validation) =>
        validation is CartLineValidation.SoldOut or CartLineValidation.NotOffered or CartLineValidation.OptionUnavailable;

    /// <summary>Σ quantities. CART-FR-004.</summary>
    public static int ItemCount(Cart cart) => cart?.Lines.Sum(l => l.Quantity) ?? 0;

    /// <summary>Guest → Member merge on sign-in. CART-FR-009.</summary>
    public static CartMergeResult Merge(Cart guest, Cart member, CartLimits limits, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(guest);
        ArgumentNullException.ThrowIfNull(member);
        ArgumentNullException.ThrowIfNull(limits);
        var lines = member.Lines.ToList();
        var combined = 0;
        var added = 0;
        var capped = new List<string>();
        var dropped = new List<string>();

        foreach (var line in guest.Lines)
        {
            var i = lines.FindIndex(l => l.ConfigurationKey == line.ConfigurationKey);
            if (i >= 0)
            {
                var sum = lines[i].Quantity + line.Quantity;
                if (sum > limits.MaxPerLine) capped.Add(line.ItemName);
                lines[i] = lines[i] with { Quantity = Math.Min(sum, limits.MaxPerLine), UpdatedAt = now };
                combined++;
            }
            else
            {
                lines.Add(lines.Any(l => l.LineId == line.LineId) ? line with { LineId = Guid.NewGuid() } : line);
                added++;
            }
        }

        var overflow = lines.Sum(l => l.Quantity) - limits.MaxPerCart;
        foreach (var newest in lines.OrderByDescending(l => l.UpdatedAt).ToList())
        {
            if (overflow <= 0) break;
            var i = lines.FindIndex(l => l.LineId == newest.LineId);
            if (newest.Quantity <= overflow)
            {
                overflow -= newest.Quantity;
                lines.RemoveAt(i);
                dropped.Add(newest.ItemName);
            }
            else
            {
                lines[i] = newest with { Quantity = newest.Quantity - overflow, UpdatedAt = now };
                overflow = 0;
                if (!capped.Contains(newest.ItemName)) capped.Add(newest.ItemName);
            }
        }

        var storeId = guest.IsEmpty ? member.StoreId
            : member.IsEmpty || guest.UpdatedAt >= member.UpdatedAt ? guest.StoreId
            : member.StoreId;
        if (string.IsNullOrEmpty(storeId)) storeId = string.IsNullOrEmpty(member.StoreId) ? guest.StoreId : member.StoreId;

        var ids = member.RecentRequestIds.Concat(guest.RecentRequestIds).Distinct().ToImmutableList();
        if (ids.Count > RecentRequestIdCapacity) ids = ids.RemoveRange(0, ids.Count - RecentRequestIdCapacity);

        var cart = member with
        {
            StoreId = storeId,
            Lines = lines.ToImmutableList(),
            AppliedPromo = member.AppliedPromo ?? guest.AppliedPromo,
            Notices = member.Notices.AddRange(guest.Notices),
            RecentRequestIds = ids,
            UpdatedAt = now,
        };
        return new CartMergeResult(cart, combined, added, capped.ToImmutableList(), dropped.ToImmutableList());
    }

    /// <summary>≥ 7 days since UpdatedAt. CART-FR-010.</summary>
    public static bool IsExpired(Cart cart, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(cart);
        return now - cart.UpdatedAt >= ExpiresAfter;
    }

    /// <summary>Re-flags and re-prices lines for the Cart's store. CART-FR-011, CART-FR-012.</summary>
    public static CartRevalidationResult Revalidate(
        Cart cart,
        IReadOnlyDictionary<string, StoreAvailability> availability,
        IReadOnlyDictionary<string, MenuItem> menuItems,
        RevalidationTrigger trigger,
        DateTimeOffset now,
        bool isOnline = true)
    {
        ArgumentNullException.ThrowIfNull(cart);
        ArgumentNullException.ThrowIfNull(availability);
        ArgumentNullException.ThrowIfNull(menuItems);
        var menu = new StoreMenu(cart.StoreId, ImmutableList<Category>.Empty, menuItems.Values.ToImmutableList(), now);
        var changes = ImmutableList.CreateBuilder<CartLineChange>();
        var lines = ImmutableList.CreateBuilder<CartLine>();

        foreach (var line in cart.Lines)
        {
            menuItems.TryGetValue(line.MenuItemId, out var item);
            availability.TryGetValue(line.MenuItemId, out var row);
            var updated = line;

            var effective = item is null ? Availability.NotOffered : AvailabilityRules.Effective(row, now);
            var validation = effective switch
            {
                Availability.SoldOut => CartLineValidation.SoldOut,
                Availability.NotOffered => CartLineValidation.NotOffered,
                Availability.AvailableFrom => CartLineValidation.AvailableLater,
                _ => CartLineValidation.Valid,
            };

            if (item is not null && (validation is CartLineValidation.Valid or CartLineValidation.AvailableLater) && !OptionsAvailable(line, item))
                validation = CartLineValidation.OptionUnavailable;

            if (item is not null && validation != CartLineValidation.OptionUnavailable)
            {
                var price = PricingRules.UnitPrice(item, SelectionsOf(line));
                if (price != line.UnitPrice)
                {
                    changes.Add(new CartLineChange.PriceChanged(line.LineId, line.UnitPrice, price));
                    updated = updated with { UnitPrice = price, PreviousUnitPrice = line.PreviousUnitPrice ?? line.UnitPrice };
                }
            }

            string? substitute = null;
            if (item is not null && (validation is CartLineValidation.SoldOut or CartLineValidation.NotOffered))
                substitute = AvailabilityRules.SuggestAlternative(item, menu, availability)?.Id;

            TimeOnly? availableFrom = validation == CartLineValidation.AvailableLater && row?.AvailableFrom is { } from
                ? TimeOnly.FromDateTime(from.DateTime)
                : null;

            if (validation != line.Validation)
            {
                if (IsFlagged(validation)) changes.Add(new CartLineChange.Flagged(line.LineId, validation));
                else if (IsFlagged(line.Validation)) changes.Add(new CartLineChange.Cleared(line.LineId));
            }
            lines.Add(updated with { Validation = validation, SuggestedSubstituteId = substitute, AvailableFrom = availableFrom });
        }

        var revalidated = cart with { Lines = lines.ToImmutable() };
        return new CartRevalidationResult(revalidated, trigger, changes.ToImmutable(), CheckoutBlockers(revalidated, isOnline));
    }

    /// <summary>A line state the customer is told about (excluded lines and "available later"). CART-FR-011.</summary>
    public static bool IsFlagged(CartLineValidation validation) =>
        IsExcludedFromTotals(validation) || validation == CartLineValidation.AvailableLater;

    private static bool OptionsAvailable(CartLine line, MenuItem item)
    {
        var options = item.OptionGroups.SelectMany(g => g.Options.Select(o => (Group: g.Id, Option: o)))
            .ToDictionary(x => x.Option.Id, StringComparer.Ordinal);
        return line.Options.All(o => options.TryGetValue(o.OptionId, out var found) && found.Option.IsAvailable);
    }

    private static IEnumerable<OptionSelection> SelectionsOf(CartLine line) =>
        line.Options.GroupBy(o => o.OptionGroupId).Select(g => new OptionSelection(g.Key, g.Select(o => o.OptionId).ToImmutableList()));

    /// <summary>CART-FR-011, D-09.</summary>
    public static IImmutableList<CheckoutBlocker> CheckoutBlockers(Cart cart, bool isOnline)
    {
        ArgumentNullException.ThrowIfNull(cart);
        var blockers = ImmutableList.CreateBuilder<CheckoutBlocker>();
        if (cart.IsEmpty) blockers.Add(CheckoutBlocker.EmptyCart);
        if (!isOnline) blockers.Add(CheckoutBlocker.Offline);
        if (cart.Lines.Any(l => IsExcludedFromTotals(l.Validation) || l.Validation == CartLineValidation.Unverified))
            blockers.Add(CheckoutBlocker.InvalidLines);
        return blockers.ToImmutable();
    }

    /// <summary>Stable AutomationId suffixes per line: MenuItemId, or MenuItemId-n when lines share an item.</summary>
    public static IImmutableDictionary<Guid, string> DisplayKeys(Cart cart)
    {
        ArgumentNullException.ThrowIfNull(cart);
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        var keys = ImmutableDictionary.CreateBuilder<Guid, string>();
        foreach (var line in cart.Lines)
        {
            var n = seen.TryGetValue(line.MenuItemId, out var count) ? count + 1 : 1;
            seen[line.MenuItemId] = n;
            keys[line.LineId] = n == 1 ? line.MenuItemId : $"{line.MenuItemId}-{n}";
        }
        return keys.ToImmutable();
    }

    private static int IndexOf(IImmutableList<CartLine> lines, Func<CartLine, bool> match)
    {
        for (var i = 0; i < lines.Count; i++)
            if (match(lines[i])) return i;
        return -1;
    }
}
