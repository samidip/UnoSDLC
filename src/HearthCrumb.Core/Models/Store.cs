using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;

namespace HearthCrumb.Models;

/// <summary>A latitude/longitude pair. A device position is never serialized to the server (NFR-SEC-05).</summary>
/// <param name="Latitude">−90..90.</param>
/// <param name="Longitude">−180..180.</param>
public sealed record GeoPoint(double Latitude, double Longitude);

/// <summary>
/// A Hearth &amp; Crumb bakery location (glossary: Store). Key: <see cref="Id"/>.
/// STORE-FR-001, STORE-FR-003, STORE-FR-004, STORE-FR-006, STORE-FR-008, STORE-FR-009, STORE-FR-010.
/// </summary>
/// <param name="Id">Slug <c>^[a-z0-9-]{3,40}$</c>, e.g. <c>elm-street</c>. Used in AutomationIds.</param>
/// <param name="Name">1–60 chars. STORE-FR-001, STORE-FR-003.</param>
/// <param name="Address">STORE-FR-001, STORE-FR-008.</param>
/// <param name="Location">STORE-FR-001, STORE-FR-010.</param>
/// <param name="Phone">E.164 (<c>^\+1\d{10}$</c>, D-11). STORE-FR-008, STORE-FR-009.</param>
/// <param name="TimeZoneId">IANA id, resolvable by <see cref="TimeZoneInfo.FindSystemTimeZoneById(string)"/>. STORE-FR-004.</param>
/// <param name="PhotoUrl">https only; null shows a themed placeholder. STORE-FR-008.</param>
/// <param name="Amenities">STORE-FR-008.</param>
/// <param name="WeeklyHours">Exactly 7 entries, one per <see cref="DayOfWeek"/>. STORE-FR-004, STORE-FR-008.</param>
/// <param name="SpecialHours">At most one per date; the API sends the next 30 days. STORE-FR-004, STORE-FR-008.</param>
/// <param name="IsAcceptingOrders">STORE-FR-006.</param>
/// <param name="NotAcceptingOrdersReason">Required (1–120 chars) when not accepting orders. STORE-FR-006.</param>
/// <param name="AsapEstimateMinutes">5–120. Consumed by 001 and 005.</param>
/// <param name="TaxRate">0–0.15, combined sales-tax rate. Consumed by 004 for the estimated tax (IC-03).</param>
/// <param name="IsActive">False = deactivated; excluded from lists (edge case).</param>
public sealed partial record Store(
    [property: System.ComponentModel.DataAnnotations.Key] string Id,
    string Name,
    StoreAddress Address,
    GeoPoint Location,
    string Phone,
    string TimeZoneId,
    Uri? PhotoUrl,
    StoreAmenity Amenities,
    IImmutableList<OpeningHours> WeeklyHours,
    IImmutableList<SpecialHours> SpecialHours,
    bool IsAcceptingOrders,
    string? NotAcceptingOrdersReason,
    int AsapEstimateMinutes,
    decimal TaxRate,
    bool IsActive);

/// <summary>A store's postal address. STORE-FR-001, STORE-FR-008.</summary>
/// <param name="Region">2-letter state.</param>
/// <param name="PostalCode"><c>^\d{5}$</c>.</param>
/// <param name="Country">"US".</param>
public sealed record StoreAddress(
    string Line1,
    string? Line2,
    string City,
    string Region,
    string PostalCode,
    string Country = "US")
{
    /// <summary>Single-line text used for directions (STORE-FR-009) and search matching (STORE-FR-003).</summary>
    public string FormatSingleLine() =>
        string.Join(", ", new[] { Line1, Line2, City, $"{Region} {PostalCode}" }.Where(s => !string.IsNullOrWhiteSpace(s)));
}

/// <summary>Store amenities (US-STORE-04 S1). AutomationId keys: seating, wifi, parking, accessible-entrance. STORE-FR-008.</summary>
[Flags]
public enum StoreAmenity
{
    None = 0,
    Seating = 1,
    WiFi = 2,
    Parking = 4,
    AccessibleEntrance = 8,
}
