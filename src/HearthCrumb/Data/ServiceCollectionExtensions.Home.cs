using HearthCrumb.Data.Mock;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data;

/// <summary>Home (001) data registrations: <see cref="IContentService"/> and the US-HOME-01 and US-HOME-02 DevPanel scenarios.</summary>
public static partial class ServiceCollectionExtensions
{
    /// <summary>Pause between a device reset (which reloads Home) and arming a failure, so the reset's reload does not use it up.</summary>
    /// <summary>Elm Street's offset in the shared scenario (America/Los_Angeles, PST in December).</summary>
    private static readonly TimeSpan HomeScenarioOffset = TimeSpan.FromHours(-8);

    private static readonly TimeSpan HomeReloadSettle = TimeSpan.FromMilliseconds(750);

    static partial void AddHomeMock(IServiceCollection services)
    {
        services.AddSingleton<IContentService, MockContentService>();

        services.AddSingleton(new MockScenario("home-us01-elm-street", "HOME",
            "Elm Street is the Pickup Store at 9:30 AM today: 8 featured tiles with price and availability; butter croissant sold out (hidden), sourdough from 11:00 AM, cinnamon roll low stock (US-HOME-01 S1, S2)",
            (c, ct) => HomeElmStreetAsync(c, ct)));

        services.AddSingleton(new MockScenario("home-us01-sourdough-sold-out", "HOME",
            "As home-us01-elm-street, and the sourdough loaf sells out at Elm Street: its tile disappears and pain au chocolat backfills (US-HOME-01 S2)",
            async (c, ct) =>
            {
                await HomeElmStreetAsync(c, ct);
                c.SetAvailability("elm-street", "sourdough-loaf", Availability.SoldOut);
            }));

        services.AddSingleton(new MockScenario("home-us01-no-store", "HOME",
            "Fresh install with no Pickup Store: chain-wide featured tiles without price or availability, and a Choose a store prompt (US-HOME-01 S3)",
            (c, ct) => c.ResetDeviceStateAsync(ct)));

        services.AddSingleton(new MockScenario("home-us01-no-featured", "HOME",
            "Elm Street with every featured item sold out: Home shows the store's top categories instead of an empty section (US-HOME-01 edge case)",
            async (c, ct) =>
            {
                await HomeElmStreetAsync(c, ct);
                foreach (var id in SeedLoader.Load<ContentSeed>("content.json").FeaturedPlacements.Select(p => p.MenuItemId).Distinct())
                    c.SetAvailability("elm-street", id, Availability.SoldOut);
            }));

        services.AddSingleton(new MockScenario("home-featured-fails", "HOME",
            "Elm Street, and the next Home content request fails: the featured section shows Try again (Home.Featured.Retry); retry loads it (HOME-FR-010)",
            async (c, ct) =>
            {
                await c.ResetDeviceStateAsync(ct);
                await Task.Delay(HomeReloadSettle, ct);
                c.FailNextRequest("HOME");
                await c.SetPickupStoreAsync("elm-street", ct);
            }));

        services.AddSingleton(new MockScenario("home-us02-closed", "HOME",
            "Elm Street at 7:40 PM on Mon, Dec 7, 2026: closed, opens tomorrow at 7:00 AM, Schedule pickup (US-HOME-02 S4)",
            async (c, ct) =>
            {
                await HomeElmStreetAsync(c, ct);
                c.SetNow(new DateTimeOffset(2026, 12, 7, 19, 40, 0, HomeScenarioOffset));
            }));

        services.AddSingleton(new MockScenario("home-us02-not-accepting", "HOME",
            "Elm Street is the Pickup Store and stops taking app orders: reason and Choose another store (US-HOME-02 edge case)",
            async (c, ct) =>
            {
                await HomeElmStreetAsync(c, ct);
                c.SetStoreAcceptingOrders("elm-street", false, "Oven maintenance: back tomorrow");
            }));

        services.AddSingleton(new MockScenario("home-us02-offline", "HOME",
            "Elm Street with Home saved at 9:30 AM, then offline: Browse saved menu, no pickup estimate (US-HOME-02, HOME-FR-011)",
            async (c, ct) =>
            {
                await HomeElmStreetAsync(c, ct);
                await c.GoOfflineAfterHomeAsync("elm-street", ct);
            }));

        services.AddSingleton(new MockScenario("home-us02-store-fails", "HOME",
            "Elm Street chosen, then offline with no saved stores: the store section shows Try again and still offers Choose a store (HOME-FR-010)",
            async (c, ct) =>
            {
                await HomeElmStreetAsync(c, ct);
                await c.GoOfflineWithoutStoresAsync(ct);
            }));
    }

    /// <summary>Seeded availability (Menu overrides cleared), Elm Street chosen, clock at 9:30 AM today Seattle time.</summary>
    private static async ValueTask HomeElmStreetAsync(MockControl c, CancellationToken ct)
    {
        c.Update(c.ClearMenuOverrides);
        var today = DateTimeOffset.UtcNow.ToOffset(HomeScenarioOffset);
        c.SetNow(new DateTimeOffset(today.Year, today.Month, today.Day, 9, 30, 0, HomeScenarioOffset));
        await c.SetPickupStoreAsync("elm-street", ct);
    }

    // Api mode: ApiContentService needs the Kiota client generated from openapi.yaml (task T013). The kiota CLI is not
    // installed in this environment, so the client was not regenerated and AddHomeApi stays unimplemented (like Menu's).
}
