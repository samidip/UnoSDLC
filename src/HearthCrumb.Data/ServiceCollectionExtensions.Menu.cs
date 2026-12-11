using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data;

/// <summary>Menu (002) data registrations: services, named mock scenarios. US-MENU-01, US-MENU-02, US-MENU-04.</summary>
public static partial class ServiceCollectionExtensions
{
    /// <summary>Elm Street's time zone in the shared scenario (stores.json: America/Los_Angeles, PST in December).</summary>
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

        // US-MENU-04 S5: availability changes while the Menu is open. Applying the scenario changes nothing at once; 15 s
        // later Elm Street's cinnamon roll goes from Low Stock ("Only a few left") to Sold Out. The Menu observes the change
        // through IAvailabilityService.ObserveAvailability (immediately on the mock change, at the latest on the 30 s poll).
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

    /// <summary>Delay of <c>menu-us04-sellout-live</c>.</summary>
    private static readonly TimeSpan LiveSellOutDelay = TimeSpan.FromSeconds(15);

    private static async Task SellOutLaterAsync(MockControl control, TimeSpan delay)
    {
        await Task.Delay(delay).ConfigureAwait(false);
        control.SetAvailability("elm-street", "cinnamon-roll", Availability.SoldOut);
    }

    // Api mode: ApiMenuService/ApiAvailabilityService are not built in I1 (tasks T015/T016); AddMenuApi stays unimplemented.
}
