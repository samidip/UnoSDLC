using System.Collections.Immutable;

namespace HearthCrumb.Models;

/// <summary>Payment method (D-03). ORDER-FR-004.</summary>
public enum PaymentMethodType
{
    Card,
    ApplePay,
    GooglePay,
}

/// <summary>Payment or refund outcome. <see cref="RefundPending"/> covers the refund-failure edge case.</summary>
public enum PaymentOutcome
{
    Authorized,
    Captured,
    Declined,
    Refunded,
    RefundPending,
}

/// <summary>
/// The payment on an Order. Never contains PAN, CVC, expiry, or wallet cryptograms (NFR-SEC-01). ORDER-FR-004.
/// </summary>
/// <param name="Last4">Exactly 4 digits, cards only.</param>
/// <param name="ProcessorReference">Opaque.</param>
public sealed record Payment(
    string PaymentId,
    PaymentMethodType Method,
    string? Brand,
    string? Last4,
    Money Amount,
    PaymentOutcome Outcome,
    string ProcessorReference,
    IImmutableList<Refund> Refunds);

/// <summary>A refund against a <see cref="Payment"/> (US-ORDER-06).</summary>
public sealed record Refund(string RefundId, Money Amount, PaymentOutcome Outcome, DateTimeOffset At);

/// <summary>
/// Single-use processor token. Held in memory only; never persisted or logged (constitution VII, NFR-SEC-01).
/// <see cref="ToString"/> redacts the token.
/// </summary>
public sealed record PaymentToken(string Token, PaymentMethodType Method, string? Brand, string? Last4)
{
    public override string ToString() => $"PaymentToken {{ Method = {Method}, Brand = {Brand}, Last4 = {Last4}, Token = *** }}";
}

/// <summary>What the processor sheet is asked to authorize. ORDER-FR-004.</summary>
public sealed record PaymentRequest(Money Amount, string StoreName, string OrderLabel);

/// <summary>Result of <c>IPaymentService.TokenizeAsync</c>.</summary>
/// <param name="ErrorCode">Processor code, e.g. card_declined, wallet_cancelled.</param>
public sealed record PaymentTokenResult(PaymentToken? Token, bool Cancelled, string? ErrorCode);

/// <summary>
/// Where the app runs, for wallet availability (research R-01): Apple Pay on iOS, Google Pay on Android and WebAssembly,
/// no wallet on Desktop (Windows, macOS, Linux). US-ORDER-01 S4. ORDER-FR-004.
/// </summary>
public enum PaymentPlatform
{
    Desktop,
    Ios,
    Android,
    WebAssembly,
}

/// <summary>The device's payment platform, registered by the app (Infrastructure/Platform/Payments). US-ORDER-01 S4.</summary>
public sealed record PaymentDevice(PaymentPlatform Platform);

/// <summary>What a payment sheet (card element or wallet) returned. US-ORDER-01 S5, S6.</summary>
public enum PaymentSheetOutcome
{
    /// <summary>A single-use token: submit the order.</summary>
    Tokenized,

    /// <summary>The customer dismissed the sheet: nothing was charged, stay on Checkout.</summary>
    Cancelled,

    /// <summary>The sheet could not authorize (wallet unavailable, processor error): show the reason.</summary>
    Failed,
}
