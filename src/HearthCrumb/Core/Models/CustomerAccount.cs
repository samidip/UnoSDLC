namespace HearthCrumb.Models;

/// <summary>Sign-in methods (D-08, ACCT-FR-001). US-ACCT-01.</summary>
public enum AuthProvider
{
    Email,
    Apple,
    Google,
}

/// <summary>Account lifecycle (006 data-model "Account status"). ACCT-FR-009, ACCT-FR-010, D-13.</summary>
public enum AccountStatus
{
    Active,
    PendingDeletion,
    Deleted,
}

/// <summary>
/// One way to sign in to an account (006 data-model "AuthIdentity"). Apple "Hide my email" relays are separate
/// identities (spec edge case). US-ACCT-01 S2: social identities have no password.
/// </summary>
/// <param name="Provider">Email, Apple or Google.</param>
/// <param name="Subject">The email for <see cref="AuthProvider.Email"/>; the provider's <c>sub</c> otherwise.</param>
/// <param name="HasPassword">True only for <see cref="AuthProvider.Email"/>.</param>
public sealed record AuthIdentity(AuthProvider Provider, string Subject, bool HasPassword);

/// <summary>
/// A Member's account (006 data-model "CustomerAccount"). US-ACCT-01, US-ACCT-03. ACCT-FR-001, ACCT-FR-002.
/// </summary>
/// <param name="Id">MemberId.</param>
/// <param name="Status">Active, PendingDeletion or Deleted.</param>
/// <param name="CreatedAt">Sign-up time.</param>
/// <param name="IsEmailVerified">ACCT-FR-002.</param>
/// <param name="Identities">At least one.</param>
/// <param name="TermsAcceptedAt">Required at sign-up (US-ACCT-01 S1).</param>
/// <param name="DeletionRequestedAt">Set when Status is PendingDeletion.</param>
public sealed partial record CustomerAccount(
    string Id,
    AccountStatus Status,
    DateTimeOffset CreatedAt,
    bool IsEmailVerified,
    IImmutableList<AuthIdentity> Identities,
    DateTimeOffset TermsAcceptedAt,
    DateTimeOffset? DeletionRequestedAt);
