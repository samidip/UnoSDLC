namespace HearthCrumb.Rules;

/// <summary>
/// Shared, non-throwing access to <see cref="StoreHoursRules"/>' time zone lookup for <see cref="StoreTime"/> (005, PCR-01).
/// Uses the same cache as <c>StoreHoursRules.Zone</c>; StoreHoursRules' own behaviour is unchanged. US-ORDER-02. STORE-FR-004.
/// </summary>
public static partial class StoreHoursRules
{
    /// <summary>
    /// The store's IANA zone from the shared cache, or false when the id is null, empty or unknown on this platform.
    /// STORE-FR-004.
    /// </summary>
    internal static bool TryGetZone(string? timeZoneId, out TimeZoneInfo zone)
    {
        if (!string.IsNullOrWhiteSpace(timeZoneId))
        {
            if (Zones.TryGetValue(timeZoneId, out var cached))
            {
                zone = cached;
                return true;
            }
            if (TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var found))
            {
                zone = Zones.GetOrAdd(timeZoneId, found);
                return true;
            }
        }
        zone = TimeZoneInfo.Utc;
        return false;
    }
}
