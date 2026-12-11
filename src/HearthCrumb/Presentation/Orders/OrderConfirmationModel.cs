using HearthCrumb.Abstractions;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Services;

namespace HearthCrumb.Presentation.Orders;

/// <summary>
/// Confirmation after a successful order: Order Number, items, total, pickup estimate, store, Track order, email used
/// with Resend. The Order Number comes from the submit response, so it shows even if the refresh fails.
/// US-ORDER-01 S5. ORDER-FR-006.
/// </summary>
public partial record OrderConfirmationModel
{
    private readonly HearthCrumb.Models.Order _order;
    private readonly IOrderService _orders;
    private readonly IClock _clock;

    public OrderConfirmationModel(HearthCrumb.Models.Order order, IOrderService orders, IClock clock)
    {
        _order = order;
        _orders = orders;
        _clock = clock;
        OrderNumberText = "#" + order.OrderNumber;
    }

    /// <summary>Cached from the submit response (always shown).</summary>
    public string OrderNumberText { get; }

    public IFeed<OrderView> Order => Feed.Async(async ct =>
    {
        try
        {
            return new OrderView(await _orders.GetOrderAsync(_order.OrderId, ct), _clock.Now);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new OrderView(_order, _order.UpdatedAt);
        }
    });

    /// <summary>"Sent" acknowledgement after Resend.</summary>
    public IState<string> ResendStatus => State.Value(this, () => "");

    /// <summary>Resends the confirmation email (sent by the back-office). ORDER-FR-006.</summary>
    public async ValueTask ResendEmail(CancellationToken ct)
    {
        try
        {
            await _orders.ResendConfirmationAsync(_order.OrderId, _order.Customer.Email, ct);
            await ResendStatus.UpdateAsync(_ => Strings.Format("OrderConfirmation.Resent.Format", _order.Customer.Email), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await ResendStatus.UpdateAsync(_ => Strings.Get("OrderConfirmation.ResendFailed"), ct);
        }
    }
}
