using System.Runtime.CompilerServices;
using HearthCrumb.Abstractions;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;

namespace HearthCrumb.Presentation.Orders;

/// <summary>
/// Live Order Status: a stream from <see cref="IOrderService.ObserveOrderAsync"/> polled every 15 s (research R-03),
/// opened by order id or by a sign-in-free guest token. Keeps the last known status with "Updated …" when polls fail
/// (D-09). US-ORDER-02. ORDER-FR-007, ORDER-FR-009, SC-ORDER-004.
/// </summary>
public partial record OrderStatusModel
{
    /// <summary>≤ 30 s update bound with margin (ORDER-FR-007).</summary>
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(15);

    private readonly OrderLink _link;
    private readonly IOrderService _orders;
    private readonly IClock _clock;
    private readonly ITelemetry _telemetry;

    public OrderStatusModel(OrderLink link, IOrderService orders, IClock clock, ITelemetry telemetry)
    {
        _link = link;
        _orders = orders;
        _clock = clock;
        _telemetry = telemetry;
    }

    public IFeed<OrderView> Order => Feed.AsyncEnumerable(Observe);

    public IFeed<string> Title => Order.Select(o => o.TitleText);

    private async IAsyncEnumerable<OrderView> Observe([EnumeratorCancellation] CancellationToken ct)
    {
        string orderId;
        if (_link.OrderId is { } id)
        {
            orderId = id;
        }
        else
        {
            // ORDER-FR-009: no sign-in needed
            HearthCrumb.Models.Order byLink;
            try
            {
                byLink = await _orders.GetOrderByLinkAsync(_link.StatusToken ?? "", ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _telemetry.Track(TelemetryEvents.OrderLinkOpened, new Dictionary<string, object?> { ["valid"] = false });
                throw new InvalidOperationException(Strings.Get("OrderStatus.InvalidLink"), ex);
            }
            _telemetry.Track(TelemetryEvents.OrderLinkOpened, new Dictionary<string, object?> { ["valid"] = true });
            orderId = byLink.OrderId;
        }

        OrderStatus? last = null;
        await foreach (var order in _orders.ObserveOrderAsync(orderId, PollInterval, ct))
        {
            if (last is null)
            {
                _telemetry.Track(TelemetryEvents.OrderStatusViewed, new Dictionary<string, object?>
                {
                    ["orderId"] = order.OrderId,
                    ["status"] = order.Status.ToString(),
                    ["source"] = _link.StatusToken is null ? "app" : "link",
                });
            }
            else if (last != order.Status)
            {
                // SC-ORDER-004
                _telemetry.Track(TelemetryEvents.OrderStatusUpdated, new Dictionary<string, object?>
                {
                    ["orderId"] = order.OrderId,
                    ["from"] = last.ToString(),
                    ["to"] = order.Status.ToString(),
                    ["estimatedReadyAt"] = order.EstimatedReadyAt,
                    ["at"] = order.UpdatedAt,
                });
            }
            last = order.Status;
            yield return new OrderView(order, _clock.Now, "OrderStatus");
        }
    }
}
