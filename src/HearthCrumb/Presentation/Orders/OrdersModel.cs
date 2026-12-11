using System.Runtime.CompilerServices;
using HearthCrumb.Services;

namespace HearthCrumb.Presentation.Orders;

/// <summary>
/// Orders tab root. For US-ORDER-02 it shows the active order (ActiveOrderBanner, 60 s poll + change push) until it is
/// Picked Up; order history is US-ORDER-04 (I5). US-ORDER-02 S4. ORDER-FR-008.
/// </summary>
public partial record OrdersModel
{
    private readonly IOrderService _orders;

    public OrdersModel(IOrderService orders) => _orders = orders;

    /// <summary>The latest active order; None when there is none. ORDER-FR-008.</summary>
    public IFeed<Order> ActiveOrder => Feed.AsyncEnumerable(ObserveActive);

    private async IAsyncEnumerable<Order> ObserveActive([EnumeratorCancellation] CancellationToken ct)
    {
        await foreach (var order in _orders.ObserveActiveOrderAsync(ct))
        {
            yield return order!; // null → None (no active order)
        }
    }
}
