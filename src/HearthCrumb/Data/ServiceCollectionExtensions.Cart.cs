using System.Collections.Immutable;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using HearthCrumb.Services;
using HearthCrumb.Telemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data;

/// <summary>Cart (004) data registrations: the Cart service, its mock server and named mock scenarios. US-CART-01..04.</summary>
public static partial class ServiceCollectionExtensions
{
    static partial void AddCartMock(IServiceCollection services)
    {
        services.AddSingleton(sp => new MockCartServer(sp.GetRequiredService<IClock>(), sp.GetRequiredService<MockControl>()));

        // Optional collaborators (telemetry, configuration, 003 Pickup Store, 002 menu/availability) are resolved if registered.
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

        // ---- US-CART-01 / US-CART-02 ----
        services.AddSingleton(sp => new MockScenario("cart-with-items", "CART",
            "Elm Street Cart from the shared scenario: Latte (Large, Oat) ×2, Almond croissant ×2, Sourdough loaf ×1 (5 items, tax 10.25%)",
            async (c, ct) => await SeedAsync(sp, c, CartScenarioLines.SharedScenario(Now(sp)), ct)));

        services.AddSingleton(sp => new MockScenario("cart-at-limit", "CART",
            "Elm Street Cart with 100 items (4 lines × 24 + Baguette ×4): any further add is refused with the reason (US-CART-01 S4)",
            async (c, ct) => await SeedAsync(sp, c, CartScenarioLines.AtLimit(Now(sp)), ct)));

        services.AddSingleton(sp => new MockScenario("cart-empty", "CART",
            "Empty Elm Street Cart",
            async (c, ct) => await SeedAsync(sp, c, [], ct)));

        // ---- 004 ui-contract "Error" state (MCP UI test cart-error) ----
        services.AddSingleton(new MockScenario("cart-load-error", "CART",
            "The next time the Cart page opens, loading it fails: the error card with Retry shows; Retry then loads the Cart",
            (c, ct) =>
            {
                c.FailNextCartOpen();
                return ValueTask.CompletedTask;
            }));

        // ---- US-CART-04 ----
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

        // ---- US-CART-03 ----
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

    /// <summary>Common scenario setup: Guest device (a Member is signed out first), default limits, the given Elm Street lines.</summary>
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

    // Api mode: ApiCartService (tasks T024, T036, T055, T069) is not built in I1; AddCartApi stays unimplemented.
}

/// <summary>Cart lines of the shared scenario (prices from Seed/menu.json at Elm Street). US-CART-01, US-CART-02, US-CART-04.</summary>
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
