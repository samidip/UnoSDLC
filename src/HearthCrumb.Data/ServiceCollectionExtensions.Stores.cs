using HearthCrumb.Data.Mock;
using HearthCrumb.Data.Shared;
using HearthCrumb.Models;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data;

/// <summary>Stores (003) registrations: US-STORE-01 (near me), US-STORE-03 (search), US-STORE-02 (Pickup Store).</summary>
public static partial class ServiceCollectionExtensions
{
    /// <summary>Downtown Seattle, a block from Elm Street (US-STORE-01 mock device position).</summary>
    private static readonly GeoPoint SeattleDowntown = new(47.6080, -122.3350);

    /// <summary>Spokane, ~230 mi from the nearest store (US-STORE-01 edge case: no stores nearby).</summary>
    private static readonly GeoPoint Spokane = new(47.6588, -117.4260);

    /// <summary>The shared mock scene: Fri Dec 18, 2026, 2:35 PM Seattle time (University District closes at 3pm).</summary>
    private static readonly DateTimeOffset SharedSceneNow = new(2026, 12, 18, 14, 35, 0, TimeSpan.FromHours(-8));

    static partial void AddStoresShared(IServiceCollection services)
    {
        // FCR-03: same Pickup Store persistence in Mock and Api modes
        services.AddSingleton<PickupStoreService>();
        services.AddSingleton<IPickupStoreService>(sp => sp.GetRequiredService<PickupStoreService>());
    }

    static partial void AddStoresMock(IServiceCollection services)
    {
        services.AddSingleton<IStoreService, MockStoreService>();

        // US-STORE-01: mock device location (IMockControl.SetLocation). Api mode registers the Geolocator service in the app.
        services.AddSingleton<MockLocationService>();
        services.AddSingleton<ILocationService>(sp => sp.GetRequiredService<MockLocationService>());

        // US-STORE-01 location scenarios. After a device reset the mock device has no location (Unsupported, like Desktop).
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

    // Api mode: ApiStoreService (Kiota, T064) is not built in I1. AddStoresApi stays unimplemented.
}
