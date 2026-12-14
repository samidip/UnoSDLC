using System.Collections.Concurrent;
using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Store hours in the store's own time zone. Static and pure: time is passed in from <c>IClock</c>.
/// STORE-FR-004, STORE-FR-008, SC-STORE-003, SC-STORE-004. Implemented by 003 (status shown in the list for
/// US-STORE-03 and US-STORE-02; week and special hours serve the store details story).
/// </summary>
public static partial class StoreHoursRules
{
    /// <summary>"Closing soon" threshold (STORE-FR-004).</summary>
    public static readonly TimeSpan ClosingSoonWindow = TimeSpan.FromMinutes(30);

    /// <summary>How far ahead the next opening is searched (data-model.md).</summary>
    public const int NextOpeningSearchDays = 14;

    private static readonly ConcurrentDictionary<string, TimeZoneInfo> Zones = new(StringComparer.Ordinal);

    /// <summary>
    /// Special Hours for the date override weekly hours. Null when closed. <c>Closes &lt;= Opens</c> spans midnight.
    /// STORE-FR-004.
    /// </summary>
    public static (TimeOnly Opens, TimeOnly Closes)? GetEffectiveInterval(Store store, DateOnly localDate)
    {
        // STORE-FR-004: Special Hours override the weekly hours for that date only
        var special = FindSpecial(store, localDate);
        if (special is not null)
        {
            return special.IsClosed || special.Opens is null || special.Closes is null
                ? null
                : (special.Opens.Value, special.Closes.Value);
        }

        var weekly = store.WeeklyHours.FirstOrDefault(h => h.Day == localDate.DayOfWeek);
        return weekly is { Opens: { } opens, Closes: { } closes } ? (opens, closes) : null;
    }

    /// <summary>
    /// Open inside today's interval or yesterday's midnight-spanning interval; ClosingSoon when
    /// <c>0 &lt; closes − now ≤ 30 min</c>; when Closed, next opening within 14 days. STORE-FR-004, SC-STORE-004.
    /// </summary>
    public static StoreStatus GetStatus(Store store, DateTimeOffset nowUtc)
    {
        // STORE-FR-004: everything is evaluated in the store's local time, never the device's
        var local = ToStoreLocal(store, nowUtc);
        var today = DateOnly.FromDateTime(local);

        foreach (var date in new[] { today.AddDays(-1), today })
        {
            if (Interval(store, date) is not { } open || local < open.Start || local >= open.End) continue;

            var special = FindSpecial(store, date);
            var state = open.End - local <= ClosingSoonWindow ? StoreOpenState.ClosingSoon : StoreOpenState.Open;
            return new StoreStatus(state, open.End, null, special is not null, special?.Reason);
        }

        DateTime? next = null;
        for (var i = 0; i <= NextOpeningSearchDays && next is null; i++)
        {
            if (Interval(store, today.AddDays(i)) is { } candidate && candidate.Start > local) next = candidate.Start;
        }

        var todaySpecial = FindSpecial(store, today);
        return new StoreStatus(StoreOpenState.Closed, null, next, todaySpecial is not null, todaySpecial?.Reason);
    }

    /// <summary>True when the instant falls in an effective interval. Used by 005 pickup slots. SC-STORE-003.</summary>
    public static bool IsOpenAt(Store store, DateTimeOffset instantUtc) =>
        GetStatus(store, instantUtc).State != StoreOpenState.Closed;

    /// <summary>7 rows starting from store-local today; <c>IsToday</c> on the first. STORE-FR-008.</summary>
    public static IImmutableList<StoreDayHours> GetWeek(Store store, DateTimeOffset nowUtc)
    {
        // STORE-FR-008
        var today = DateOnly.FromDateTime(ToStoreLocal(store, nowUtc));
        return Enumerable.Range(0, 7)
            .Select(i =>
            {
                var date = today.AddDays(i);
                var interval = GetEffectiveInterval(store, date);
                return new StoreDayHours(date, date.DayOfWeek, interval?.Opens, interval?.Closes, i == 0, FindSpecial(store, date));
            })
            .ToImmutableList();
    }

    /// <summary>Special Hours with <c>today ≤ Date &lt; today + days</c>, ascending. STORE-FR-008.</summary>
    public static IImmutableList<SpecialHours> GetUpcomingSpecialHours(Store store, DateTimeOffset nowUtc, int days = 14)
    {
        // STORE-FR-008
        var today = DateOnly.FromDateTime(ToStoreLocal(store, nowUtc));
        var end = today.AddDays(days);
        return store.SpecialHours.Where(s => s.Date >= today && s.Date < end).OrderBy(s => s.Date).ToImmutableList();
    }

    /// <summary>The instant as a wall-clock time in the store's IANA time zone. STORE-FR-004.</summary>
    public static DateTime ToStoreLocal(Store store, DateTimeOffset instant) =>
        TimeZoneInfo.ConvertTime(instant, Zone(store.TimeZoneId)).DateTime;

    private static TimeZoneInfo Zone(string id) => Zones.GetOrAdd(id, TimeZoneInfo.FindSystemTimeZoneById);

    private static SpecialHours? FindSpecial(Store store, DateOnly date) =>
        store.SpecialHours.FirstOrDefault(s => s.Date == date);

    /// <summary>The opening interval that starts on <paramref name="date"/>, as store-local wall-clock times.</summary>
    private static (DateTime Start, DateTime End)? Interval(Store store, DateOnly date)
    {
        if (GetEffectiveInterval(store, date) is not { } hours) return null;
        var start = date.ToDateTime(hours.Opens);
        // Closes <= Opens: the interval spans midnight into the next day
        var end = hours.Closes <= hours.Opens ? date.AddDays(1).ToDateTime(hours.Closes) : date.ToDateTime(hours.Closes);
        return (start, end);
    }
}
