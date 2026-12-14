namespace HearthCrumb.Services;

/// <summary>
/// The app's sign-up / sign-in facade over <see cref="IIdentityService"/>. Keeps the session (tokens in secure storage
/// only, ACCT-FR-006), awaits 004's Cart merge, then publishes <c>EntityMessage&lt;Member&gt;</c> (IC-02, research R-10).
/// Owned by specs/006-customer-account. US-ACCT-01; US-ACCT-02 adds sign-in, restore, sign-out and reset.
/// </summary>
public partial interface IAuthService
{
    /// <summary>The signed-in Member, or null for a Guest (D-02).</summary>
    Member? CurrentMember { get; }

    /// <summary>The current Member now and after every change (null = Guest). Ends when <paramref name="ct"/> is cancelled.</summary>
    IAsyncEnumerable<Member?> ObserveMemberAsync(CancellationToken ct);

    /// <summary>US-ACCT-01 S1/S3/S4/S5: email sign-up; on success the customer is signed in.</summary>
    ValueTask<AuthResult> SignUpAsync(SignUpRequest request, CancellationToken ct);

    /// <summary>US-ACCT-01 S2/S3: Apple or Google sign-up with no password; on success the customer is signed in.</summary>
    ValueTask<AuthResult> SignUpWithProviderAsync(AuthProvider provider, SignUpPrefill? prefill, CancellationToken ct);

    /// <summary>ACCT-FR-002: re-sends the verification email (Account hub banner).</summary>
    ValueTask ResendVerificationAsync(CancellationToken ct);

    /// <summary>Re-reads the Member (for example the verified flag); signs out locally when the session has ended.</summary>
    ValueTask<Member?> RefreshMemberAsync(CancellationToken ct);
}
