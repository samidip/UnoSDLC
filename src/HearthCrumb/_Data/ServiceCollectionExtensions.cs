using System.Collections.Immutable;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using HearthCrumb.Data.Shared;
using HearthCrumb.Models;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HearthCrumb.Data;

/// <summary>appsettings "DataMode" (PD-05). Debug builds default to Mock.</summary>
public enum DataMode
{
    Mock,
    Api,
}

/// <summary>Registers the data layer for the configured DataMode (F018, F046).</summary>
public static partial class ServiceCollectionExtensions
{
    public static DataMode GetDataMode(this IConfiguration config) =>
        Enum.TryParse<DataMode>(config["DataMode"], ignoreCase: true, out var mode) ? mode : DataMode.Mock;

    public static IServiceCollection AddHearthCrumbData(this IServiceCollection services, IConfiguration config)
    {
        var mode = config.GetDataMode();
        services.TryAddSingleton<IMessenger>(WeakReferenceMessenger.Default);

        AddHomeShared(services); AddMenuShared(services); AddStoresShared(services);
        AddCartShared(services); AddOrderShared(services); AddAccountShared(services);

        if (mode == DataMode.Mock)
        {
            services.AddSingleton<MockControl>();
            services.AddSingleton<IMockControl>(sp => sp.GetRequiredService<MockControl>());
            services.Replace(ServiceDescriptor.Singleton<IClock, MockClock>());
            services.Replace(ServiceDescriptor.Singleton<IConnectivity, MockConnectivity>());

            AddHomeMock(services); AddMenuMock(services); AddStoresMock(services);
            AddCartMock(services); AddOrderMock(services); AddAccountMock(services);
        }
        else
        {
            AddHomeApi(services); AddMenuApi(services); AddStoresApi(services);
            AddCartApi(services); AddOrderApi(services); AddAccountApi(services);
        }
        return services;
    }

    static partial void AddHomeShared(IServiceCollection services);
    static partial void AddMenuShared(IServiceCollection services);
    static partial void AddStoresShared(IServiceCollection services);
    static partial void AddCartShared(IServiceCollection services);
    static partial void AddOrderShared(IServiceCollection services);
    static partial void AddAccountShared(IServiceCollection services);

    static partial void AddHomeMock(IServiceCollection services);
    static partial void AddMenuMock(IServiceCollection services);
    static partial void AddStoresMock(IServiceCollection services);
    static partial void AddCartMock(IServiceCollection services);
    static partial void AddOrderMock(IServiceCollection services);
    static partial void AddAccountMock(IServiceCollection services);

    static partial void AddHomeApi(IServiceCollection services);
    static partial void AddMenuApi(IServiceCollection services);
    static partial void AddStoresApi(IServiceCollection services);
    static partial void AddCartApi(IServiceCollection services);
    static partial void AddOrderApi(IServiceCollection services);
    static partial void AddAccountApi(IServiceCollection services);
}

/// <summary>Menu (002) data registrations.</summary>
public static partial class ServiceCollectionExtensions
{
    private static readonly TimeSpan ScenarioOffset = TimeSpan.FromHours(-8);

    static partial void AddMenuMock(IServiceCollection services)
    {
        services.AddSingleton<IMenuService, MockMenuService>();
        services.AddSingleton<IAvailabilityService, MockAvailabilityService>();

        services.AddSingleton(new MockScenario("menu-baseline", "MENU",
            "Seeded menu and Elm Street availability on today's date: sourdough available from 11:00 AM, butter croissant sold out, cinnamon roll low stock",
            (c, ct) =>
            {
                c.Update(c.ClearMenuOverrides);
                return ValueTask.CompletedTask;
            }));

        services.AddSingleton(new MockScenario("menu-us04-availability", "MENU",
            "Elm Street at 9:30 AM today: butter croissant sold out, sourdough loaf available from 11:00 AM",
            (c, ct) =>
            {
                c.Update(c.ClearMenuOverrides);
                var today = DateTimeOffset.UtcNow.ToOffset(ScenarioOffset);
                c.SetNow(new DateTimeOffset(today.Year, today.Month, today.Day, 9, 30, 0, ScenarioOffset));
                c.SetAvailability("elm-street", "butter-croissant", Availability.SoldOut);
                c.SetAvailability("elm-street", "sourdough-loaf", Availability.AvailableFrom, new TimeOnly(11, 0));
                return ValueTask.CompletedTask;
            }));

        services.AddSingleton(new MockScenario("menu-us04-sellout-live", "MENU",
            "15 seconds after applying: the cinnamon roll at Elm Street sells out (was low stock) while the Menu stays open",
            (c, ct) =>
            {
                c.Update(c.ClearMenuOverrides);
                _ = SellOutLaterAsync(c, LiveSellOutDelay);
                return ValueTask.CompletedTask;
            }));

        services.AddSingleton(new MockScenario("menu-item-removed", "MENU",
            "The latte is removed from the menu (edge case: item removed while detail is open)",
            (c, ct) =>
            {
                c.RemoveMenuItem("latte");
                return ValueTask.CompletedTask;
            }));
    }

    private static readonly TimeSpan LiveSellOutDelay = TimeSpan.FromSeconds(15);

    private static async Task SellOutLaterAsync(MockControl control, TimeSpan delay)
    {
        await Task.Delay(delay).ConfigureAwait(false);
        control.SetAvailability("elm-street", "cinnamon-roll", Availability.SoldOut);
    }
}

/// <summary>Order (005) data registration.</summary>
public static partial class ServiceCollectionExtensions
{
    static partial void AddOrderMock(IServiceCollection services)
    {
        services.AddSingleton<MockOrderBackOffice>();
        services.AddSingleton<ICheckoutService, MockCheckoutService>();
        services.AddSingleton<IOrderService, MockOrderService>();
        services.AddSingleton<IPaymentService, MockPaymentService>();

        services.AddSingleton(new MockScenario("active-order", "ORDER",
            "Order #A142 at Elm Street, Received (shared scenario)",
            async (c, ct) => { await c.ResetDeviceStateAsync(ct); c.SeedActiveOrder(OrderStatus.Received); }));
        services.AddSingleton(new MockScenario("order-ready", "ORDER",
            "Order #A142 at Elm Street, Ready for pickup",
            async (c, ct) => { await c.ResetDeviceStateAsync(ct); c.SeedActiveOrder(OrderStatus.ReadyForPickup); }));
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
}

/// <summary>Stores (003) registrations.</summary>
public static partial class ServiceCollectionExtensions
{
    private static readonly GeoPoint SeattleDowntown = new(47.6080, -122.3350);

    private static readonly GeoPoint Spokane = new(47.6588, -117.4260);

    private static readonly DateTimeOffset SharedSceneNow = new(2026, 12, 18, 14, 35, 0, TimeSpan.FromHours(-8));

    static partial void AddStoresShared(IServiceCollection services)
    {
        services.AddSingleton<PickupStoreService>();
        services.AddSingleton<IPickupStoreService>(sp => sp.GetRequiredService<PickupStoreService>());
    }

    static partial void AddStoresMock(IServiceCollection services)
    {
        services.AddSingleton<IStoreService, MockStoreService>();

        services.AddSingleton<MockLocationService>();
        services.AddSingleton<ILocationService>(sp => sp.GetRequiredService<MockLocationService>());

        services.AddSingleton(new MockScenario("store-location-seattle", "STORE",
            "Location allowed, device in downtown Seattle: StorePicker lists stores nearest first with distances (US-STORE-01 S1)",
            (c, _) => SetLocation(c, LocationPermission.Granted, SeattleDowntown)));
        services.AddSingleton(new MockScenario("store-location-closing-soon", "STORE",
            "Location allowed in Seattle, clock at Fri Dec 18 2:35 PM store time: University District shows Closing soon · 3pm (US-STORE-01 S4)",
            (c, _) =>
            {
                c.SetNow(SharedSceneNow);
                return SetLocation(c, LocationPermission.Granted, SeattleDowntown);
            }));
        services.AddSingleton(new MockScenario("store-location-not-asked", "STORE",
            "Location not requested yet: StorePicker explains location first; Use my location then allows it (Seattle) (US-STORE-01 S2)",
            (c, _) => SetLocation(c, LocationPermission.NotDetermined, SeattleDowntown)));
        services.AddSingleton(new MockScenario("store-location-not-asked-will-deny", "STORE",
            "Location not requested yet; the system prompt will be answered Don't allow (US-STORE-01 S2 then S3)",
            (c, _) => SetLocation(c, LocationPermission.NotDetermined, null)));
        services.AddSingleton(new MockScenario("store-location-denied", "STORE",
            "Location denied: StorePicker goes straight to manual search and never asks (US-STORE-01 S3)",
            (c, _) => SetLocation(c, LocationPermission.Denied, null)));
        services.AddSingleton(new MockScenario("store-location-services-off", "STORE",
            "Location services are off on the device: StorePicker explains how to turn them on (US-STORE-01 edge case)",
            (c, _) => SetLocation(c, LocationPermission.ServicesOff, null)));
        services.AddSingleton(new MockScenario("store-location-offline", "STORE",
            "Location allowed in Seattle, then the device goes offline: cached stores with distances from the last known location (US-STORE-01 edge case)",
            (c, ct) => c.GoOfflineAfterNearMeAsync(SeattleDowntown, ct)));
        services.AddSingleton(new MockScenario("store-location-far-away", "STORE",
            "Location allowed, device in Spokane (> 50 mi from every store): No stores nearby + all stores A to Z (US-STORE-01 edge case)",
            (c, _) => SetLocation(c, LocationPermission.Granted, Spokane)));

        services.AddSingleton(new MockScenario("store-pickup-elm-street", "STORE",
            "Shared scenario: Elm Street (Seattle, open 7 AM–7 PM) is the Pickup Store",
            (c, ct) => c.SetPickupStoreAsync("elm-street", ct)));
        services.AddSingleton(new MockScenario("store-elm-street-deactivated", "STORE",
            "Elm Street is the saved Pickup Store and has just been deactivated (next launch asks to choose again)",
            async (c, ct) =>
            {
                await c.SetPickupStoreAsync("elm-street", ct);
                c.SetStoreActive("elm-street", false);
            }));
        services.AddSingleton(new MockScenario("store-pike-place-paused", "STORE",
            "Pike Place stops taking app orders (US-STORE-02 S4); queen-anne is paused in the seed already",
            (c, _) =>
            {
                c.SetStoreAcceptingOrders("pike-place", false, "Short-staffed today: back tomorrow");
                return ValueTask.CompletedTask;
            }));
        services.AddSingleton(new MockScenario("store-load-fails", "STORE",
            "The next store request fails (StorePicker error state with Retry)",
            (c, _) =>
            {
                c.FailNextRequest(MockStoreService.Area);
                return ValueTask.CompletedTask;
            }));
    }

    private static ValueTask SetLocation(MockControl control, LocationPermission permission, GeoPoint? position)
    {
        control.SetLocation(permission, position);
        return ValueTask.CompletedTask;
    }
}

/// <summary>Cart (004) data registrations: the Cart service, its mock server and named mock scenarios.</summary>
public static partial class ServiceCollectionExtensions
{
    static partial void AddCartMock(IServiceCollection services)
    {
        services.AddSingleton(sp => new MockCartServer(sp.GetRequiredService<IClock>(), sp.GetRequiredService<MockControl>()));

        services.AddSingleton(sp => new MockCartService(
            sp.GetRequiredService<MockControl>(),
            sp.GetRequiredService<IOfflineCache>(),
            sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<IConnectivity>(),
            sp.GetRequiredService<IMessenger>(),
            sp.GetService<ITelemetry>(),
            sp.GetService<IConfiguration>(),
            sp.GetService<IPickupStoreService>(),
            sp,
            sp.GetRequiredService<MockCartServer>()));
        services.AddSingleton<ICartService>(sp => sp.GetRequiredService<MockCartService>());

        services.AddSingleton(sp => new MockScenario("cart-with-items", "CART",
            "Elm Street Cart from the shared scenario: Latte (Large, Oat) ×2, Almond croissant ×2, Sourdough loaf ×1 (5 items, tax 10.25%)",
            async (c, ct) => await SeedAsync(sp, c, CartScenarioLines.SharedScenario(Now(sp)), ct)));

        services.AddSingleton(sp => new MockScenario("cart-at-limit", "CART",
            "Elm Street Cart with 100 items (4 lines × 24 + Baguette ×4): any further add is refused with the reason (US-CART-01 S4)",
            async (c, ct) => await SeedAsync(sp, c, CartScenarioLines.AtLimit(Now(sp)), ct)));

        services.AddSingleton(sp => new MockScenario("cart-empty", "CART",
            "Empty Elm Street Cart",
            async (c, ct) => await SeedAsync(sp, c, [], ct)));

        services.AddSingleton(new MockScenario("cart-load-error", "CART",
            "The next time the Cart page opens, loading it fails: the error card with Retry shows; Retry then loads the Cart",
            (c, ct) =>
            {
                c.FailNextCartOpen();
                return ValueTask.CompletedTask;
            }));

        services.AddSingleton(sp => new MockScenario("cart-sold-out", "CART",
            "Shared Cart + Butter croissant ×1, which is Sold Out at Elm Street: the line is flagged, excluded from totals, checkout is blocked and a substitute is offered (US-CART-04 S1)",
            async (c, ct) =>
            {
                await SeedAsync(sp, c, CartScenarioLines.SharedScenario(Now(sp)).Append(CartScenarioLines.ButterCroissant(Now(sp))), ct);
                c.SetAvailability("elm-street", "butter-croissant", Availability.SoldOut);
                await sp.GetRequiredService<MockCartService>().RevalidateAsync(RevalidationTrigger.CartOpened, ct);
            }));

        services.AddSingleton(sp => new MockScenario("cart-price-changed", "CART",
            "Shared Cart whose Almond croissant was added at $4.50; Elm Street now charges $4.75: the Cart shows the new price with \"Price changed from $4.50 to $4.75\" and a notice (US-CART-04 S2)",
            async (c, ct) =>
            {
                await SeedAsync(sp, c, CartScenarioLines.SharedScenario(Now(sp), almondCroissantPrice: 4.50m), ct);
                await sp.GetRequiredService<MockCartService>().RevalidateAsync(RevalidationTrigger.CartOpened, ct);
            }));

        services.AddSingleton(sp => new MockScenario("cart-option-unavailable", "CART",
            "Shared Cart; oat milk is out at Elm Street: the Latte (Large, Oat) line is flagged and Edit lets the customer choose another milk (US-CART-04 S4)",
            async (c, ct) =>
            {
                await SeedAsync(sp, c, CartScenarioLines.SharedScenario(Now(sp)), ct);
                c.SetOptionAvailability("elm-street", "latte-milk-oat", false);
                await sp.GetRequiredService<MockCartService>().RevalidateAsync(RevalidationTrigger.CartOpened, ct);
            }));

        services.AddSingleton(sp => new MockScenario("cart-expired", "CART",
            "Shared Cart last changed 8 days ago, then the app restarts: the Cart is cleared with \"We cleared your cart…\" (US-CART-03 S4)",
            async (c, ct) =>
            {
                var service = sp.GetRequiredService<MockCartService>();
                await SeedAsync(sp, c, CartScenarioLines.SharedScenario(Now(sp).AddDays(-8)), ct, Now(sp).AddDays(-8));
                await service.ReloadAsync(ct);
            }));

        services.AddSingleton(sp => new MockScenario("cart-sign-in-merge", "CART",
            "Guest with the shared Cart signs in as Maya, whose saved Cart has Latte (Large, Oat) ×1 and Almond croissant ×1: the carts merge (Latte ×3, Almond croissant ×3, Sourdough loaf added) with \"We merged your carts\" (US-CART-03 S3)",
            async (c, ct) =>
            {
                await SeedAsync(sp, c, CartScenarioLines.SharedScenario(Now(sp)), ct);
                c.SignInAs("maya");
                await sp.GetRequiredService<MockCartService>().MergeOnSignInAsync(ct);
            }));

        services.AddSingleton(sp => new MockScenario("cart-remote-change", "CART",
            "Signed in as Maya; another device sets Cinnamon roll ×2 on her Cart. Within 5 s (one sync poll) the Cart and badge show it (US-CART-03 S2)",
            async (c, ct) =>
            {
                var service = sp.GetRequiredService<MockCartService>();
                if (c.SignedInMemberId != "maya")
                {
                    await SeedAsync(sp, c, [], ct);
                    c.SignInAs("maya");
                    await service.MergeOnSignInAsync(ct);
                }
                c.SimulateRemoteCartChange("maya", "cinnamon-roll", 2);
            }));
    }

    private static DateTimeOffset Now(IServiceProvider sp) => sp.GetRequiredService<IClock>().Now;

    private static async ValueTask SeedAsync(IServiceProvider sp, MockControl control, IEnumerable<CartLine> lines, CancellationToken ct,
        DateTimeOffset? updatedAt = null)
    {
        var service = sp.GetRequiredService<MockCartService>();
        control.SetCartLimits(null);
        if ((await service.GetCartAsync(ct))?.Owner is MemberOwner)
        {
            await service.OnSignedOutAsync(ct);
        }
        if (control.SignedInMemberId is not null) control.SignInAs(null);
        await service.SeedAsync("elm-street", lines, ct, updatedAt);
    }
}

/// <summary>Cart lines of the shared scenario (prices from Seed/menu.json at Elm Street).</summary>
internal static class CartScenarioLines
{
    public static IEnumerable<CartLine> SharedScenario(DateTimeOffset now, decimal almondCroissantPrice = 4.75m) =>
    [
        Line("latte", "Latte", 2, 5.60m, now,
            new CartLineOption("latte-size", "latte-size-large", "Large", Money.Usd(0.75m)),
            new CartLineOption("latte-milk", "latte-milk-oat", "Oat", Money.Usd(0.60m))),
        Line("almond-croissant", "Almond croissant", 2, almondCroissantPrice, now),
        Line("sourdough-loaf", "Sourdough loaf", 1, 9.00m, now),
    ];

    public static IEnumerable<CartLine> AtLimit(DateTimeOffset now) =>
    [
        Line("almond-croissant", "Almond croissant", 24, 4.75m, now),
        Line("pain-au-chocolat", "Pain au chocolat", 24, 4.25m, now),
        Line("sourdough-loaf", "Sourdough loaf", 24, 9.00m, now),
        Line("morning-bun", "Morning bun", 24, 4.00m, now),
        Line("baguette", "Baguette", 4, 4.50m, now),
    ];

    public static CartLine ButterCroissant(DateTimeOffset now) => Line("butter-croissant", "Butter croissant", 1, 3.75m, now);

    private static CartLine Line(string id, string name, int quantity, decimal unitPrice, DateTimeOffset now, params CartLineOption[] options) =>
        new(Guid.NewGuid(), id, name, null, options.ToImmutableList(), quantity, Money.Usd(unitPrice), null, null,
            CartLineValidation.Valid, null, null, now);
}
