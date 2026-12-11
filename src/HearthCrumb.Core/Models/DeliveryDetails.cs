namespace HearthCrumb.Models;

/// <summary>Delivery address and quote details (R3, gated PD-08). ORDER-FR-018.</summary>
/// <param name="PostalCode">US 5-digit.</param>
public sealed record DeliveryDetails(
    string AddressLine1,
    string? AddressLine2,
    string City,
    string PostalCode,
    string? ZoneId = null,
    Money? Fee = null,
    DateTimeOffset? WindowStart = null,
    DateTimeOffset? WindowEnd = null,
    bool IsEligible = false);
