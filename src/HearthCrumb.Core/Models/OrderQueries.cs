using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;

namespace HearthCrumb.Models;

/// <summary>An order history row (US-ORDER-04 S1). Key: <see cref="OrderId"/>. ORDER-FR-012.</summary>
/// <param name="StoreTimeZoneId">IANA id snapshot; history dates are shown in the store's zone (PCR-01, STORE-FR-004).</param>
public sealed partial record OrderSummary(
    [property: System.ComponentModel.DataAnnotations.Key] string OrderId,
    string OrderNumber,
    DateTimeOffset CreatedAt,
    string StoreName,
    string StoreTimeZoneId,
    string ItemSummary,
    Money Total,
    OrderStatus Status);

/// <summary>A page of order history. ORDER-FR-012.</summary>
public sealed record OrderPage(IImmutableList<OrderSummary> Items, string? NextCursor);

/// <summary>Result of a customer cancel (US-ORDER-06). ORDER-FR-016, D-07.</summary>
/// <param name="StorePhone">Shown when cancellation is refused.</param>
public sealed record CancelResult(
    bool Cancelled,
    Order Order,
    PaymentOutcome? RefundOutcome,
    string? RefusalReason,
    string StorePhone);

/// <summary>Whether reordering a past order adds to or replaces the current Cart (US-ORDER-05 S3).</summary>
public enum ReorderMode
{
    Replace,
    Add,
}

/// <summary>A previous Order's lines re-priced for a store, ready to become Cart Lines. ORDER-FR-015.</summary>
public sealed record ReorderPlan(
    string StoreId,
    IImmutableList<CartLine> AvailableLines,
    IImmutableList<UnavailableLine> UnavailableLines);

/// <summary>A previous line that cannot be reordered. ORDER-FR-015.</summary>
public sealed record UnavailableLine(string ItemName, UnavailableLineReason Reason);

/// <summary>Why a line cannot be reordered (order-api.yaml <c>UnavailableLine.reason</c>).</summary>
public enum UnavailableLineReason
{
    SoldOut,
    NotOffered,
    OptionRemoved,
    AvailableFromLater,
}

/// <summary>Parsed order deep link (guest status token or order id). ORDER-FR-009.</summary>
public sealed record OrderLink(string? StatusToken, string? OrderId);

/// <summary>A device's push registration (US-ORDER-07).</summary>
public sealed record PushRegistration(string DeviceId, PushPlatform Platform, string Token, bool Enabled);

/// <summary>Push provider (order-api.yaml <c>PushRegistration.platform</c>).</summary>
public enum PushPlatform
{
    Fcm,
    Apns,
    WebPush,
}

/// <summary>Notification permission state from <c>INotificationService</c> (US-ORDER-07).</summary>
public enum NotificationPermission
{
    NotGranted,
    Granted,
    Denied,
    Unsupported,
}
