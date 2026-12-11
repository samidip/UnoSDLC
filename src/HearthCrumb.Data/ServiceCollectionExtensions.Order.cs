using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data;

/// <summary>Order (005) data registration. US-ORDER-01 (WI-ORDER-01a), US-ORDER-02.</summary>
public static partial class ServiceCollectionExtensions
{
    static partial void AddOrderMock(IServiceCollection services)
    {
        services.AddSingleton<MockOrderBackOffice>();
        services.AddSingleton<ICheckoutService, MockCheckoutService>();
        services.AddSingleton<IOrderService, MockOrderService>();
        services.AddSingleton<IPaymentService, MockPaymentService>();

        // Named scenarios (DevPanel lists them). The shared scenario's active order is #A142 at Elm Street.
        services.AddSingleton(new MockScenario("active-order", "ORDER",
            "Order #A142 at Elm Street, Received (shared scenario)",
            async (c, ct) => { await c.ResetDeviceStateAsync(ct); c.SeedActiveOrder(OrderStatus.Received); }));
        services.AddSingleton(new MockScenario("order-ready", "ORDER",
            "Order #A142 at Elm Street, Ready for pickup",
            async (c, ct) => { await c.ResetDeviceStateAsync(ct); c.SeedActiveOrder(OrderStatus.ReadyForPickup); }));
        // One-shot controls exposed as scenarios so the DevPanel can trigger them without an Order section (FCR-02).
        services.AddSingleton(new MockScenario("order-advance-status", "ORDER",
            "Advance the latest active order one step (keeps everything else)",
            (c, ct) => { c.AdvanceOrderStatus(); return ValueTask.CompletedTask; }));
        services.AddSingleton(new MockScenario("order-decline-next-payment", "ORDER",
            "Decline the next card payment (card_declined)",
            (c, ct) => { c.FailNextPayment(); return ValueTask.CompletedTask; }));
        services.AddSingleton(new MockScenario("order-drop-next-submit", "ORDER",
            "Process the next Place order but lose its response (NFR-REL-03)",
            (c, ct) => { c.DropNextSubmitResponse(); return ValueTask.CompletedTask; }));
    }

    // AddOrderApi: ApiCheckoutService / ApiOrderService (Kiota, T034/T059) are not built in I1; Api mode has no Order services yet.
}
