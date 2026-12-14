using HearthCrumb.Services;

namespace HearthCrumb.Presentation.Account;

/// <summary>
/// Fallback <see cref="IIdentityService"/> for Api mode until <c>ApiIdentityService</c> (T046) exists: every call fails
/// with <see cref="AuthOutcome.Failed"/>, so the Account tab still opens and sign-up shows its generic error. US-ACCT-01.
/// </summary>
internal sealed class UnavailableIdentityService : IIdentityService
{
    public event EventHandler? SessionsChanged { add { } remove { } }

    public ValueTask<IdentityResult> SignUpAsync(SignUpRequest request, CancellationToken ct) => new(IdentityResult.Failed);

    public ValueTask<IdentityResult> SignInWithProviderAsync(AuthProvider provider, string? guestOrderLinkToken, CancellationToken ct) =>
        new(IdentityResult.Failed);

    public ValueTask<Member?> GetMemberAsync(string accessToken, CancellationToken ct) => new((Member?)null);

    public ValueTask ResendVerificationAsync(string accessToken, CancellationToken ct) => ValueTask.CompletedTask;
}
