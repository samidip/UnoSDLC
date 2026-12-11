using System.Collections.Immutable;
using System.Reflection;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Tests.Order;

/// <summary>Mock-mode container with a fake Cart (004 seam) and the mock clock frozen at 7:30 AM Seattle time.</summary>
public abstract class OrderFixture
{
    protected static readonly DateTimeOffset Morning = new(2026, 12, 7, 7, 30, 0, TimeSpan.FromHours(-8));

    protected ServiceProvider Sp = null!;
    protected MockControl Control = null!;
    protected MockOrderBackOffice BackOffice = null!;
    protected ICheckoutService Checkout = null!;
    protected IOrderService Orders = null!;
    protected IPaymentService Payments = null!;
    protected Cart CurrentCart = null!;

    [SetUp]
    public void SetUpContainer()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["DataMode"] = "Mock" }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IOfflineCache>(new NullCache());
        services.AddHearthCrumbData(config);
        // Fakes for other areas' seams, registered last so they win over whatever those areas register.
        CurrentCart = SampleCart();
        services.AddSingleton(_ => FakeCart.Create(() => CurrentCart));
        Sp = services.BuildServiceProvider();
        Control = Sp.GetRequiredService<MockControl>();
        Control.SetNow(Morning);
        BackOffice = Sp.GetRequiredService<MockOrderBackOffice>();
        Checkout = Sp.GetRequiredService<ICheckoutService>();
        Orders = Sp.GetRequiredService<IOrderService>();
        Payments = Sp.GetRequiredService<IPaymentService>();
    }

    [TearDown]
    public void TearDownContainer() => Sp.Dispose();

    protected async Task<CheckoutQuote> QuoteAsync() =>
        await Checkout.GetQuoteAsync(new CheckoutDraft("elm-street", CurrentCart.CartId, FulfillmentMethod.Pickup,
            PickupTime.Asap(Morning), new CustomerContact("Rosa Alvarez", "rosa@example.com", "+12065550187"), PaymentMethodType.Card, null), default);

    protected async Task<OrderSubmission> SubmissionAsync(CheckoutQuote? quote = null)
    {
        quote ??= await QuoteAsync();
        var token = await Payments.TokenizeAsync(PaymentMethodType.Card, new PaymentRequest(quote.Total, "Elm Street", "Order"), default);
        return new OrderSubmission(quote.QuoteId, new CustomerContact("Rosa Alvarez", "rosa@example.com", "+12065550187"),
            PickupTime.Asap(quote.AsapEstimate), FulfillmentMethod.Pickup, null, token.Token!);
    }

    protected static Cart SampleCart() => new(
        "cart-1", new GuestOwner("device-1"), "elm-street",
        ImmutableList.Create(
            new CartLine(Guid.Parse("11111111-1111-1111-1111-111111111111"), "latte", "Latte", null,
                ImmutableList.Create(new CartLineOption("latte-size", "latte-size-large", "Large", Money.Usd(0.75m))),
                1, Money.Usd(5.60m), null, null, CartLineValidation.Valid, null, null, Morning),
            new CartLine(Guid.Parse("22222222-2222-2222-2222-222222222222"), "almond-croissant", "Almond croissant", null,
                ImmutableList<CartLineOption>.Empty, 1, Money.Usd(4.75m), null, "Warmed", CartLineValidation.Valid, null, null, Morning)),
        null, ImmutableList<CartNotice>.Empty, ImmutableList<Guid>.Empty, Morning);

    /// <summary>ICartService double: only GetCartAsync is used by the Order mocks; robust to members 004 adds.</summary>
    public class FakeCart : DispatchProxy
    {
        private Func<Cart?> _cart = () => null;

        public static ICartService Create(Func<Cart?> cart)
        {
            var proxy = Create<ICartService, FakeCart>();
            ((FakeCart)(object)proxy)._cart = cart;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            targetMethod?.Name == nameof(ICartService.GetCartAsync)
                ? new ValueTask<Cart?>(_cart())
                : throw new NotSupportedException(targetMethod?.Name);
    }

    private sealed class NullCache : IOfflineCache
    {
        public ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default) => ValueTask.FromResult<Cached<T>?>(null);
        public ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default) => ValueTask.CompletedTask;
        public ValueTask RemoveAsync(string key, CancellationToken ct = default) => ValueTask.CompletedTask;
        public ValueTask ClearAsync(CancellationToken ct = default) => ValueTask.CompletedTask;
    }
}
