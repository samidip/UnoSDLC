using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text.Json;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using HearthCrumb.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Data.Tests.Carts;

/// <summary>US-CART-01: MockCartService adds, merges, limits, persists and publishes (tasks T020, T023).</summary>
public class MockCartServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 8, 0, 0, TimeSpan.FromHours(-8));

    private ServiceProvider _sp = null!;
    private JsonCache _cache = null!;
    private IMessenger _messenger = null!;
    private MockControl _control = null!;
    private readonly List<object> _messages = [];

    [SetUp]
    public void SetUp()
    {
        _messages.Clear();
        _cache = new JsonCache();
        _sp = Build(_cache, new Dictionary<string, string?> { ["DataMode"] = "Mock" });
        _messenger = _sp.GetRequiredService<IMessenger>();
        _control = _sp.GetRequiredService<MockControl>();
        _control.SetNow(Now);
        _messenger.Register<MockCartServiceTests, EntityMessage<Models.Cart>>(this, (r, m) => r._messages.Add(m));
        _messenger.Register<MockCartServiceTests, EntityMessage<CartLine>>(this, (r, m) => r._messages.Add(m));
        _messenger.Register<MockCartServiceTests, CartAddAttemptedMessage>(this, (r, m) => r._messages.Add(m));
    }

    [TearDown]
    public void TearDown()
    {
        _messenger.UnregisterAll(this);
        _sp.Dispose();
    }

    private static ServiceProvider Build(IOfflineCache cache, Dictionary<string, string?> settings)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(cache);
        services.AddSingleton<IMessenger>(new WeakReferenceMessenger()); // isolated per test
        services.AddHearthCrumbData(config);
        return services.BuildServiceProvider();
    }

    private ICartService Service => _sp.GetRequiredService<ICartService>();

    private static AddToCartRequest Latte(int quantity = 2, Guid? requestId = null) =>
        new(requestId ?? Guid.NewGuid(), "elm-street", "latte", "Latte", null,
            ImmutableList.Create(
                new CartLineOption("latte-size", "latte-size-large", "Large", Money.Usd(0.75m)),
                new CartLineOption("latte-milk", "latte-milk-oat", "Oat", Money.Usd(0.60m))),
            quantity, Money.Usd(5.60m));

    [Test]
    public async Task US_CART_01_S1_AddPublishesCreatedLineCartAndAttempt()
    {
        var result = await Service.AddLineAsync(Latte(2), CancellationToken.None);

        result.Outcome.Should().Be(CartMutationOutcome.Added);
        _messages.OfType<EntityMessage<CartLine>>().Should().ContainSingle(m => m.Change == EntityChange.Created && m.Value.Quantity == 2);
        _messages.OfType<EntityMessage<Models.Cart>>().Should().ContainSingle(m => m.Value.ItemCount == 2);
        _messages.OfType<CartAddAttemptedMessage>().Should().ContainSingle(m => m.Result.Outcome == CartMutationOutcome.Added);
    }

    [Test]
    public async Task US_CART_01_S2_IdenticalAddPublishesUpdatedLine()
    {
        await Service.AddLineAsync(Latte(2), CancellationToken.None);
        var result = await Service.AddLineAsync(Latte(1), CancellationToken.None);

        result.Outcome.Should().Be(CartMutationOutcome.Merged);
        (await Service.GetCartAsync(CancellationToken.None))!.Lines.Should().ContainSingle().Which.Quantity.Should().Be(3);
        _messages.OfType<EntityMessage<CartLine>>().Last().Change.Should().Be(EntityChange.Updated);
    }

    [Test]
    public async Task US_CART_01_S2_ConcurrentDuplicateRequestsAddOnce()
    {
        var id = Guid.NewGuid();
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Service.AddLineAsync(Latte(2, id), CancellationToken.None).AsTask()));

        results.Count(r => r.Outcome == CartMutationOutcome.Added).Should().Be(1);
        results.Count(r => r.Outcome == CartMutationOutcome.Duplicate).Should().Be(4);
        (await Service.GetCartAsync(CancellationToken.None))!.ItemCount.Should().Be(2);
        _messages.OfType<CartAddAttemptedMessage>().Should().ContainSingle();
    }

    [Test]
    public async Task US_CART_01_S3_CartCountAvailableFromGetCart()
    {
        await Service.AddLineAsync(Latte(2), CancellationToken.None);
        (await Service.GetCartAsync(CancellationToken.None))!.ItemCount.Should().Be(2);
    }

    [Test]
    public async Task US_CART_01_S4_LimitRejectionIsPublishedWithReason()
    {
        await _control.ApplyScenarioAsync("cart-at-limit");
        _messages.Clear();

        var result = await Service.AddLineAsync(Latte(1), CancellationToken.None);

        result.Outcome.Should().Be(CartMutationOutcome.CartLimitReached);
        (await Service.GetCartAsync(CancellationToken.None))!.ItemCount.Should().Be(100);
        _messages.OfType<CartAddAttemptedMessage>().Should().ContainSingle(m => m.Result.Outcome == CartMutationOutcome.CartLimitReached);
        _messages.OfType<EntityMessage<Models.Cart>>().Should().BeEmpty();
    }

    [Test]
    public async Task LimitsComeFromOverrideThenConfigThenDefaults()
    {
        (await Service.GetLimitsAsync(CancellationToken.None)).Should().Be(CartLimits.Default);

        using var configured = Build(new JsonCache(), new() { ["DataMode"] = "Mock", ["Cart:MaxPerLine"] = "10", ["Cart:MaxPerCart"] = "30" });
        (await configured.GetRequiredService<ICartService>().GetLimitsAsync(CancellationToken.None)).Should().Be(new CartLimits(10, 30));

        _control.SetCartLimits(new CartLimits(2, 3));
        (await Service.GetAddResult(Latte(3))).Outcome.Should().Be(CartMutationOutcome.LineLimitReached);
    }

    [Test]
    public async Task CartIsPersistedAndRestoredAfterRestart_CART_FR_007()
    {
        await Service.AddLineAsync(Latte(2), CancellationToken.None);

        using var restarted = Build(_cache, new() { ["DataMode"] = "Mock" });
        // Same frozen clock after the restart: on the real clock the saved Cart would pass the 7-day expiry (CART-FR-010).
        restarted.GetRequiredService<MockControl>().SetNow(Now);
        var restored = await restarted.GetRequiredService<ICartService>().GetCartAsync(CancellationToken.None);

        restored!.Lines.Should().ContainSingle();
        restored.Lines[0].Options.Select(o => o.OptionId).Should().Equal("latte-size-large", "latte-milk-oat");
        restored.Lines[0].UnitPrice.Should().Be(Money.Usd(5.60m));
        restored.Owner.Should().BeOfType<GuestOwner>();
    }

    [Test]
    public async Task OfflineEditsStillApplyLocally()
    {
        _control.SetOffline(true);
        var result = await Service.AddLineAsync(Latte(1), CancellationToken.None);
        result.Outcome.Should().Be(CartMutationOutcome.Added);

        var revalidation = await Service.RevalidateAsync(RevalidationTrigger.CheckoutStart, CancellationToken.None);
        revalidation.CanCheckout.Should().BeFalse();
        revalidation.CheckoutBlockers.Should().Contain(CheckoutBlocker.Offline);
    }

    [Test]
    public async Task RevalidateAtCheckoutPassesForValidCartOnline()
    {
        await _control.ApplyScenarioAsync("cart-with-items");
        var revalidation = await Service.RevalidateAsync(RevalidationTrigger.CheckoutStart, CancellationToken.None);
        revalidation.CanCheckout.Should().BeTrue();
        revalidation.Cart.ItemCount.Should().Be(5);
    }

    [Test]
    public async Task FailNextRequestSurfacesAsError()
    {
        _control.FailNextRequest("CART");
        var act = async () => await Service.GetCartAsync(CancellationToken.None);
        await act.Should().ThrowAsync<MockFailureException>();
    }

    [Test]
    public async Task ClearEmptiesTheCartAndKeepsItsId()
    {
        await Service.AddLineAsync(Latte(2), CancellationToken.None);
        var id = (await Service.GetCartAsync(CancellationToken.None))!.CartId;

        await Service.ClearAsync(CancellationToken.None);

        var cart = await Service.GetCartAsync(CancellationToken.None);
        cart!.IsEmpty.Should().BeTrue();
        cart.CartId.Should().Be(id);
    }

    [Test]
    public async Task PickupStoreChangeMovesTheCart()
    {
        await Service.AddLineAsync(Latte(1), CancellationToken.None);
        _messenger.Send(new PickupStoreChangedMessage("elm-street", "pike-place", PickupStoreChangeReason.UserChoice, Now));
        await Task.Delay(100);
        (await Service.GetCartAsync(CancellationToken.None))!.StoreId.Should().Be("pike-place");
    }

    // ---- US-CART-02 (task T032) ----

    [Test]
    public async Task US_CART_02_S2_SetQuantityPublishesUpdatedLineAndPersists()
    {
        await _control.ApplyScenarioAsync("cart-with-items");
        var latte = (await Service.GetCartAsync(CancellationToken.None))!.Lines[0];
        _messages.Clear();

        var result = await Service.SetQuantityAsync(latte.LineId, 3, CancellationToken.None);

        result.Outcome.Should().Be(CartMutationOutcome.Updated);
        _messages.OfType<EntityMessage<CartLine>>().Should().ContainSingle(m => m.Change == EntityChange.Updated && m.Value.Quantity == 3);
        (await _cache.GetAsync<Models.Cart>(MockCartService.CurrentKey))!.Value.ItemCount.Should().Be(6);
    }

    [Test]
    public async Task US_CART_02_S3_ReplaceLineUpdatesInPlace()
    {
        await _control.ApplyScenarioAsync("cart-with-items");
        var latte = (await Service.GetCartAsync(CancellationToken.None))!.Lines[0];
        var edited = latte with
        {
            Options = [new CartLineOption("latte-size", "latte-size-small", "Small", Money.Zero), new CartLineOption("latte-milk", "latte-milk-whole", "Whole", Money.Zero)],
            UnitPrice = Money.Usd(4.25m),
        };

        var result = await Service.ReplaceLineAsync(latte.LineId, edited, CancellationToken.None);

        result.Outcome.Should().Be(CartMutationOutcome.Updated);
        var cart = await Service.GetCartAsync(CancellationToken.None);
        cart!.Lines[0].LineId.Should().Be(latte.LineId);
        cart.Lines[0].LinePrice.Should().Be(Money.Usd(8.50m));
    }

    [Test]
    public async Task US_CART_02_S4_RemoveThenRestorePublishesDeletedThenCreated()
    {
        await _control.ApplyScenarioAsync("cart-with-items");
        var almond = (await Service.GetCartAsync(CancellationToken.None))!.Lines[1];
        _messages.Clear();

        var removed = await Service.RemoveLineAsync(almond.LineId, CancellationToken.None);
        await Service.RestoreLineAsync(removed.Line!, 1, CancellationToken.None);

        _messages.OfType<EntityMessage<CartLine>>().Select(m => m.Change).Should().Equal(EntityChange.Deleted, EntityChange.Created);
        (await Service.GetCartAsync(CancellationToken.None))!.Lines[1].LineId.Should().Be(almond.LineId);
    }

    /// <summary>JSON round-trip like the app's OfflineCache, so persistence is exercised for real.</summary>
    private sealed class JsonCache : IOfflineCache
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private readonly ConcurrentDictionary<string, string> _entries = new();

        public ValueTask<Cached<T>?> GetAsync<T>(string key, CancellationToken ct = default) =>
            ValueTask.FromResult(_entries.TryGetValue(key, out var json)
                ? new Cached<T>(JsonSerializer.Deserialize<T>(json, Json)!, Now)
                : null);

        public ValueTask SetAsync<T>(string key, T value, CancellationToken ct = default)
        {
            _entries[key] = JsonSerializer.Serialize(value, Json);
            return ValueTask.CompletedTask;
        }

        public ValueTask RemoveAsync(string key, CancellationToken ct = default)
        {
            _entries.TryRemove(key, out _);
            return ValueTask.CompletedTask;
        }

        public ValueTask ClearAsync(CancellationToken ct = default)
        {
            _entries.Clear();
            return ValueTask.CompletedTask;
        }
    }
}

internal static class CartServiceTestExtensions
{
    public static ValueTask<CartMutationResult> GetAddResult(this ICartService service, AddToCartRequest request) =>
        service.AddLineAsync(request, CancellationToken.None);
}
