namespace HearthCrumb.Services;

/// <summary>
/// Credential backend behind <see cref="IAuthService"/> (FCR-2): exchanges credentials or a provider identity for
/// tokens. <c>MockIdentityService</c> in Mock mode, <c>ApiIdentityService</c> (<c>/auth/*</c>) in Api mode.
/// Owned by specs/006-customer-account. US-ACCT-01 (sign-up); US-ACCT-02 adds sign-in, refresh, sign-out and reset.
/// </summary>
public partial interface IIdentityService
{
    /// <summary>
    /// Raised when the backend ends or swaps sessions outside a call (Mock: DevPanel reset or sign-in-as), so
    /// <see cref="IAuthService"/> can re-check its session.
    /// </summary>
    event EventHandler? SessionsChanged;

    /// <summary>
    /// US-ACCT-01 S1/S3/S4: creates an email account, sends the verification email, links the guest order when a
    /// token is given. A registered email returns <see cref="AuthOutcome.EmailUnavailable"/> with no account details.
    /// </summary>
    ValueTask<IdentityResult> SignUpAsync(SignUpRequest request, CancellationToken ct);

    /// <summary>
    /// US-ACCT-01 S2: creates (or, for a known identity, signs in to) an account from the provider's identity, with no
    /// password (D-08). <paramref name="guestOrderLinkToken"/> links a guest order (S3).
    /// </summary>
    ValueTask<IdentityResult> SignInWithProviderAsync(AuthProvider provider, string? guestOrderLinkToken, CancellationToken ct);

    /// <summary>The Member for a session's access token, re-read (verified flag), or null when the session has ended.</summary>
    ValueTask<Member?> GetMemberAsync(string accessToken, CancellationToken ct);

    /// <summary>ACCT-FR-002: sends a new verification email to the session's Member.</summary>
    ValueTask ResendVerificationAsync(string accessToken, CancellationToken ct);
}
