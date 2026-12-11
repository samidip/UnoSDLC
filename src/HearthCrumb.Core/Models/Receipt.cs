using System.Collections.Immutable;

namespace HearthCrumb.Models;

/// <summary>
/// Itemized, shareable record of a paid order; payment shown by last 4 digits only (glossary: Receipt). ORDER-FR-013.
/// </summary>
/// <param name="DocumentUrl">PDF.</param>
/// <param name="ShareUrl">Signed, short-lived.</param>
public sealed record Receipt(
    string OrderId,
    string OrderNumber,
    DateTimeOffset IssuedAt,
    string StoreName,
    string StoreAddress,
    IImmutableList<OrderLine> Lines,
    Money Subtotal,
    Money Discount,
    Money Tax,
    Money Total,
    PaymentMethodType PaymentMethod,
    string? Last4,
    PickupTime PickupTime,
    Uri DocumentUrl,
    Uri ShareUrl);
