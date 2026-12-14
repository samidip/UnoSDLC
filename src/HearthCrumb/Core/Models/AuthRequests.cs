namespace HearthCrumb.Models;

/// <summary>
/// Email + password sign-up (006 data-model "Requests and results"). US-ACCT-01 S1, S3, S5.
/// ACCT-FR-001, ACCT-FR-003, ACCT-FR-004.
/// </summary>
/// <param name="Name">Required, 1–80 characters after trimming.</param>
/// <param name="Email">Required, valid address.</param>
/// <param name="Password">10–128 characters, not equal to the email (<c>PasswordRules</c>).</param>
/// <param name="AcceptTerms">Required (US-ACCT-01 S1).</param>
/// <param name="MarketingConsent">Optional, false by default and separate from terms (US-ACCT-01 S5, ACCT-FR-004).</param>
/// <param name="GuestOrderLinkToken">Links the guest order the customer just placed (ACCT-FR-003).</param>
public sealed record SignUpRequest(
    string Name,
    string Email,
    string Password,
    bool AcceptTerms,
    bool MarketingConsent,
    string? GuestOrderLinkToken = null);

/// <summary>
/// Optional data for the <c>SignUp</c> route. 005's "Save your details" passes the order contact and its link token
/// (ACCT-FR-003, ORDER-FR-014); the Account hub passes <see cref="None"/>. US-ACCT-01 S3.
/// </summary>
/// <param name="Name">Order contact name.</param>
/// <param name="Email">Order contact email.</param>
/// <param name="Phone">Order contact mobile number.</param>
/// <param name="GuestOrderLinkToken">The guest order's status token; null when not coming from an order.</param>
/// <param name="OrderNumber">Shown in the linked-order note ("Your order #A123 will be saved…").</param>
public sealed record SignUpPrefill(
    string? Name,
    string? Email,
    string? Phone,
    string? GuestOrderLinkToken,
    string? OrderNumber = null)
{
    /// <summary>No prefill: sign-up started from the Account hub (telemetry source "account").</summary>
    public static SignUpPrefill None { get; } = new(null, null, null, null);

    /// <summary>True when sign-up follows a guest order (telemetry source "guest_order", SC-ACCT-002).</summary>
    public bool IsFromGuestOrder => !string.IsNullOrEmpty(GuestOrderLinkToken);
}

/// <summary>Data for the <c>SignIn</c> route (US-ACCT-02, not built yet): an optional hint where to return and the email to prefill.</summary>
public sealed record SignInRequest(string? ReturnHint = null, string? Email = null);

/// <summary>Outcome of an identity operation (006 data-model "AuthResult"). ACCT-FR-007: no email enumeration.</summary>
public enum AuthOutcome
{
    Succeeded,
    InvalidCredentials,
    Throttled,
    EmailUnavailable,
    Failed,
}

/// <summary>
/// Result of sign-up or sign-in. <see cref="Member"/> is set only on success; <see cref="RetryAfter"/> only when throttled.
/// US-ACCT-01 S4 (<see cref="AuthOutcome.EmailUnavailable"/> carries no account details), US-ACCT-02 S4.
/// </summary>
public sealed record AuthResult(AuthOutcome Outcome, Member? Member = null, TimeSpan? RetryAfter = null)
{
    public bool Succeeded => Outcome == AuthOutcome.Succeeded && Member is not null;

    public static AuthResult Success(Member member) => new(AuthOutcome.Succeeded, member);

    public static AuthResult EmailUnavailable { get; } = new(AuthOutcome.EmailUnavailable);

    public static AuthResult Failed { get; } = new(AuthOutcome.Failed);
}

/// <summary>
/// Tokens for a signed-in session, returned by <c>IIdentityService</c>. Kept only in secure storage (ACCT-FR-006, NFR-SEC-02).
/// </summary>
public sealed record AuthSession(Member Member, string AccessToken, string RefreshToken);

/// <summary>Result of an <c>IIdentityService</c> call: the outcome plus the session on success.</summary>
public sealed record IdentityResult(AuthOutcome Outcome, AuthSession? Session = null, TimeSpan? RetryAfter = null)
{
    public static IdentityResult Success(AuthSession session) => new(AuthOutcome.Succeeded, session);

    public static IdentityResult EmailUnavailable { get; } = new(AuthOutcome.EmailUnavailable);

    public static IdentityResult Failed { get; } = new(AuthOutcome.Failed);
}

/// <summary>Password strength shown by the sign-up meter, as text plus a bar (US-ACCT-01 S1, constitution VI).</summary>
public enum PasswordStrength
{
    TooShort,
    Weak,
    Fair,
    Strong,
}

/// <summary>A sign-up validation failure (<c>SignUpRules.Validate</c>). US-ACCT-01 S1.</summary>
public enum SignUpError
{
    NameRequired,
    NameTooLong,
    EmailRequired,
    EmailInvalid,
    PasswordRequired,
    PasswordTooShort,
    PasswordTooLong,
    PasswordSameAsEmail,
    TermsRequired,
}
