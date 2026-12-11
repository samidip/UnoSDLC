using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Core.Tests.Stores;

/// <summary>Builders for store rule tests.</summary>
internal static class TestStores
{
    public static Store Make(
        string id = "elm-street",
        string? name = null,
        string zone = "America/Los_Angeles",
        TimeOnly? opens = null,
        TimeOnly? closes = null,
        GeoPoint? location = null,
        string city = "Seattle",
        string zip = "98101",
        bool accepting = true,
        string? reason = null,
        bool active = true,
        IEnumerable<OpeningHours>? weekly = null,
        IEnumerable<SpecialHours>? special = null)
    {
        var o = opens ?? new TimeOnly(7, 0);
        var c = closes ?? new TimeOnly(19, 0);
        return new Store(
            id,
            name ?? string.Join(' ', id.Split('-').Select(w => char.ToUpperInvariant(w[0]) + w[1..])),
            new StoreAddress("1 Main St", null, city, "WA", zip),
            location ?? new GeoPoint(47.61, -122.33),
            "+12065550100",
            zone,
            null,
            StoreAmenity.None,
            (weekly ?? Enum.GetValues<DayOfWeek>().Select(d => new OpeningHours(d, o, c))).ToImmutableList(),
            (special ?? []).ToImmutableList(),
            accepting,
            reason,
            15,
            0.1025m,
            active);
    }

    /// <summary>An instant given as wall-clock time in <paramref name="zone"/>.</summary>
    public static DateTimeOffset At(string zone, int y, int mo, int d, int h, int mi = 0)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(zone);
        var local = new DateTime(y, mo, d, h, mi, 0, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, tz.GetUtcOffset(local)).ToUniversalTime();
    }
}
