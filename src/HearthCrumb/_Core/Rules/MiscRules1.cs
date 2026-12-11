using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HearthCrumb.Models;

namespace HearthCrumb.Rules
{
    /// <summary>Search and dietary/allergen filters. MENU-FR-013, MENU-FR-014, MENU-FR-015.</summary>
    public static partial class MenuFilterRules
    {
        public const int MinSearchLength = 2;

        public static IImmutableList<MenuItem> Search(IEnumerable<MenuItem> items, string query) => throw new NotImplementedException();

        public static bool Matches(MenuItem item, MenuFilter filter) => throw new NotImplementedException();

        public static MenuFilter FromPreferences(IEnumerable<DietaryTag> dietaryTags, IEnumerable<Allergen> excludedAllergens) => throw new NotImplementedException();
    }

    /// <summary>When to ask for notification permission (US-ORDER-07 S4).</summary>
    public static partial class NotificationPromptRules
    {
        public static readonly TimeSpan ReaskAfter = TimeSpan.FromDays(30);

        public static bool CanAsk(bool hasOrdered, DateTimeOffset? lastDeniedAt, DateTimeOffset now) => throw new NotImplementedException();
    }

    /// <summary>Order deep links (research R-05). US-ORDER-02 S5. ORDER-FR-009.</summary>
    public static partial class OrderLinkRules
    {
        public const string WebHost = "app.hearthcrumb.example";
        public const string Scheme = "hearthcrumb";
        public const string Path = "order-status";

        public const int MinTokenLength = 22;

        public static bool TryParse(Uri uri, [NotNullWhen(true)] out OrderLink? link)
        {
            link = null;
            if (!uri.IsAbsoluteUri) return false;
            bool pathOk;
            if (uri.Scheme == Uri.UriSchemeHttps && string.Equals(uri.Host, WebHost, StringComparison.OrdinalIgnoreCase))
                pathOk = uri.AbsolutePath.Trim('/') == Path;
            else if (string.Equals(uri.Scheme, Scheme, StringComparison.OrdinalIgnoreCase))
                pathOk = string.Equals(uri.Host, Path, StringComparison.OrdinalIgnoreCase) && uri.AbsolutePath.Trim('/').Length == 0;
            else
                return false;
            if (!pathOk) return false;

            var token = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Split('=', 2))
                .Where(p => p.Length == 2 && p[0] == "t")
                .Select(p => Uri.UnescapeDataString(p[1]))
                .FirstOrDefault();
            if (token is null || token.Length < MinTokenLength || !token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) return false;

            link = new OrderLink(token, null);
            return true;
        }

        public static Uri BuildStatusUri(string statusToken) =>
            new($"https://{WebHost}/{Path}?t={Uri.EscapeDataString(statusToken)}");
    }

    /// <summary>Order Status state machine (data-model.md). ORDER-FR-007, ORDER-FR-008, ORDER-FR-016, D-07.</summary>
    public static partial class OrderStatusRules
    {
        private static readonly IImmutableList<OrderStatus> PickupSteps =
            ImmutableList.Create(OrderStatus.Received, OrderStatus.Preparing, OrderStatus.ReadyForPickup, OrderStatus.PickedUp);

        private static readonly IImmutableList<OrderStatus> DeliverySteps =
            ImmutableList.Create(OrderStatus.Received, OrderStatus.Preparing, OrderStatus.OutForDelivery, OrderStatus.Delivered);

        public static bool CanTransition(OrderStatus from, OrderStatus to) => (from, to) switch
        {
            (OrderStatus.Received, OrderStatus.Preparing) => true,
            (OrderStatus.Received, OrderStatus.Cancelled) => true,
            (OrderStatus.Preparing, OrderStatus.ReadyForPickup) => true,
            (OrderStatus.ReadyForPickup, OrderStatus.PickedUp) => true,
            (OrderStatus.Preparing, OrderStatus.OutForDelivery) => true,
            (OrderStatus.OutForDelivery, OrderStatus.Delivered) => true,
            _ => false,
        };

        public static Order Apply(Order order, OrderStatusEvent statusEvent)
        {
            if (statusEvent.At < order.UpdatedAt) return order;
            if (statusEvent.Status == order.Status || !IsActive(order.Status)) return order;
            var accepted = statusEvent.Status == OrderStatus.Cancelled
                || Rank(order.Fulfillment, statusEvent.Status) > Rank(order.Fulfillment, order.Status);
            if (!accepted) return order;
            return order with
            {
                Status = statusEvent.Status,
                History = order.History.Add(statusEvent),
                UpdatedAt = statusEvent.At,
            };
        }

        public static bool CanCancel(OrderStatus status) => status == OrderStatus.Received;

        public static bool IsActive(OrderStatus status) =>
            status is not (OrderStatus.PickedUp or OrderStatus.Cancelled or OrderStatus.Delivered);

        public static IImmutableList<OrderStatus> Steps(FulfillmentMethod fulfillment) =>
            fulfillment == FulfillmentMethod.Delivery ? DeliverySteps : PickupSteps;

        public static OrderStatus? Next(OrderStatus status, FulfillmentMethod fulfillment)
        {
            if (!IsActive(status)) return null;
            var steps = Steps(fulfillment);
            var i = steps.IndexOf(status);
            return i >= 0 && i + 1 < steps.Count ? steps[i + 1] : null;
        }

        public static StepState GetStepState(OrderStatus current, OrderStatus step, FulfillmentMethod fulfillment)
        {
            if (current == OrderStatus.Cancelled) return step == OrderStatus.Received ? StepState.Done : StepState.Upcoming;
            var steps = Steps(fulfillment);
            var c = steps.IndexOf(current);
            var s = steps.IndexOf(step);
            if (s < c) return StepState.Done;
            if (s == c) return current is OrderStatus.PickedUp or OrderStatus.Delivered ? StepState.Done : StepState.Current;
            return StepState.Upcoming;
        }

        private static int Rank(FulfillmentMethod fulfillment, OrderStatus status) => Steps(fulfillment).IndexOf(status);
    }

    /// <summary>State of one progress step (US-ORDER-02 S1).</summary>
    public enum StepState
    {
        Done,
        Current,
        Upcoming,
    }

    /// <summary>Pickup Slot generation and evaluation, and the ASAP estimate. ORDER-FR-001, ORDER-FR-010, D-04.</summary>
    public static partial class PickupSlotRules
    {
        public static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(15);

        public static readonly TimeSpan HorizonLength = TimeSpan.FromDays(7);

        public static PickupSlot Evaluate(PickupSlot slot, DateTimeOffset now, IEnumerable<DateTimeOffset> cartAvailableFrom) => throw new NotImplementedException();

        public static DateTimeOffset Horizon(DateTimeOffset now) => now + HorizonLength;

        public static DateTimeOffset EarliestAsap(DateTimeOffset now, int prepMinutes)
        {
            var ready = now.AddMinutes(Math.Max(0, prepMinutes));
            var remainder = ready.Ticks % TimeSpan.TicksPerMinute;
            return remainder == 0 ? ready : ready.AddTicks(TimeSpan.TicksPerMinute - remainder);
        }

        public static AsapAvailability CheckAsap(Store store, DateTimeOffset now)
        {
            if (!store.IsActive || !store.IsAcceptingOrders) return AsapAvailability.NotAccepting;
            var estimate = EarliestAsap(now, store.AsapEstimateMinutes);
            return StoreHoursRules.IsOpenAt(store, now) && StoreHoursRules.IsOpenAt(store, estimate)
                ? AsapAvailability.Available
                : AsapAvailability.Closed;
        }
    }

    /// <summary>Result of PickupSlotRules.CheckAsap. ORDER-FR-001.</summary>
    public enum AsapAvailability
    {
        Available,
        NotAccepting,
        Closed,
    }

    /// <summary>Pure pricing logic.</summary>
    public static partial class PricingRules
    {
        public static Money Sum(IEnumerable<Money> amounts) =>
            amounts.Aggregate(Money.Zero, (acc, m) => acc + m).Round();

        public static Money Tax(Money subtotal, decimal rate) => (subtotal * rate).Round();

        public static (Money Price, bool IsFrom) FromPrice(MenuItem item)
        {
            var price = item.BasePrice;
            foreach (var group in item.OptionGroups.Where(g => g.MinSelections > 0))
            {
                var cheapest = group.Options.Where(o => o.IsAvailable).Select(o => o.PriceModifier).OrderBy(m => m.Amount).Take(group.MinSelections);
                price = cheapest.Aggregate(price, (acc, m) => acc + m);
            }
            var isFrom = item.OptionGroups.SelectMany(g => g.Options).Any(o => o.PriceModifier.Amount > 0);
            return (price.Round(), isFrom);
        }

        public static Money UnitPrice(MenuItem item, IEnumerable<OptionSelection> selections)
        {
            var options = item.OptionGroups.ToDictionary(g => g.Id, g => g.Options.ToDictionary(o => o.Id, StringComparer.Ordinal), StringComparer.Ordinal);
            var price = item.BasePrice;
            foreach (var s in selections)
            {
                if (!options.TryGetValue(s.OptionGroupId, out var group)) continue;
                foreach (var id in s.OptionIds)
                    if (group.TryGetValue(id, out var option)) price += option.PriceModifier;
            }
            return price.Round();
        }

        public static Money Total(MenuItem item, IEnumerable<OptionSelection> selections, int quantity) =>
            (UnitPrice(item, selections) * quantity).Round();
    }
}
