using System.Diagnostics;

namespace HearthCrumb.Rules;

/// <summary>
/// Order times on the store's clock, never the device's (PCR-01 / DCR-01). Every order time (ASAP estimate, pickup time,
/// status times, banner) goes through <see cref="ToStoreLocal(DateTimeOffset, string?)"/> with the order's
/// <c>StoreTimeZoneId</c> snapshot. Static and pure apart from a warning trace on an unknown zone.
/// US-ORDER-01, US-ORDER-02. STORE-FR-004, SC-STORE-004.
/// </summary>
public static class StoreTime
{
    /// <summary>
    /// The instant as an offset date-time in the store's IANA zone (its <c>DateTime</c> is the store's wall clock).
    /// An unknown or missing zone id falls back to UTC and is traced as a warning; it never throws. STORE-FR-004.
    /// </summary>
    public static DateTimeOffset ToStoreLocal(DateTimeOffset at, string? timeZoneId) =>
        ToStoreLocal(at, timeZoneId, out _);

    /// <summary>
    /// As <see cref="ToStoreLocal(DateTimeOffset, string?)"/>; <paramref name="usedFallback"/> is true when the zone id was
    /// unknown and UTC was used instead, so callers can log or flag it. STORE-FR-004.
    /// </summary>
    public static DateTimeOffset ToStoreLocal(DateTimeOffset at, string? timeZoneId, out bool usedFallback)
    {
        // STORE-FR-004: store times are shown in the store's local time; the lookup is StoreHoursRules' shared cache
        usedFallback = !StoreHoursRules.TryGetZone(timeZoneId, out var zone);
        if (usedFallback)
        {
            Trace.TraceWarning("StoreTime: unknown store time zone '{0}', showing UTC", timeZoneId ?? "(null)");
        }
        return TimeZoneInfo.ConvertTime(at, zone);
    }

    /// <summary>
    /// Whole store-local calendar days from <paramref name="now"/> to <paramref name="at"/>: 0 today, 1 tomorrow, −1 yesterday,
    /// judged on the store's clock (a 9 PM Seattle estimate is "today" even when the device is already past midnight). STORE-FR-004.
    /// </summary>
    public static int DaysFrom(DateTimeOffset now, DateTimeOffset at, string? timeZoneId)
    {
        // STORE-FR-004
        var today = DateOnly.FromDateTime(ToStoreLocal(now, timeZoneId).DateTime);
        var day = DateOnly.FromDateTime(ToStoreLocal(at, timeZoneId).DateTime);
        return day.DayNumber - today.DayNumber;
    }
}
