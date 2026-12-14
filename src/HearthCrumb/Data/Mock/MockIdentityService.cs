using HearthCrumb.Abstractions;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// The identity service in Mock mode (006 tasks T045, FCR-2). US-ACCT-01: email sign-up with a verification email in
/// <see cref="MockOutbox"/> (ACCT-FR-002), Apple/Google sign-up from the seeded provider identity with no password
/// (S2, D-08), guest-order linking by token (S3, ACCT-FR-003), and EmailUnavailable without details for a registered
/// email (S4, ACCT-FR-007). A successful sign-up signs the mock world in (<see cref="IMockControl.SignInAs"/>), which is
/// how other areas' mocks (004 Cart merge) see the Member.
/// </summary>
public sealed class MockIdentityService : IIdentityService, IDisposable
{
    public const string Area = "ACCT";

    private readonly MockControl _control;
    private readonly MockAccountStore _store;
    private readonly MockOutbox _outbox;
    private readonly IClock _clock;
    private readonly IServiceProvider _services;

    public MockIdentityService(MockControl control, MockAccountStore store, MockOutbox outbox, IClock clock, IServiceProvider services)
    {
        _control = control;
        _store = store;
        _outbox = outbox;
        _clock = clock;
        _services = services;
        _control.Changed += OnControlChanged;
    }

    public event EventHandler? SessionsChanged;

    /// <summary>US-ACCT-01 S1, S3, S4, S5.</summary>
    public async ValueTask<IdentityResult> SignUpAsync(SignUpRequest request, CancellationToken ct)
    {
        await _control.SimulateRequestAsync(Area, ct);
        var r = SignUpRules.Normalize(request);
        if (SignUpRules.Validate(r).Count > 0) return IdentityResult.Failed; // the server re-checks the client's rules

        // ACCT-FR-007: a registered email gets the same neutral answer, with no hint about the account.
        if (_store.FindByEmail(r.Email) is not null) return IdentityResult.EmailUnavailable;

        var stored = _store.Create(r.Name, r.Email, new AuthIdentity(AuthProvider.Email, r.Email, HasPassword: true), r.Password,
            emailVerified: false, marketingConsent: r.MarketingConsent, guestOrderLinkToken: null);
        if (stored is null) return IdentityResult.EmailUnavailable;

        // ACCT-FR-002: verification email (completed by the hosted page in Api mode, by the DevPanel scenario here).
        _outbox.Send(OutboxEmailKind.Verification, r.Email, stored.Account.Id, _clock.Now);
        LinkGuestOrder(stored.Account.Id, r.GuestOrderLinkToken); // ACCT-FR-003
        return Open(stored.Account.Id, AuthProvider.Email);
    }

    /// <summary>US-ACCT-01 S2 (and S3 with a token). A known provider identity signs in to its account.</summary>
    public async ValueTask<IdentityResult> SignInWithProviderAsync(AuthProvider provider, string? guestOrderLinkToken, CancellationToken ct)
    {
        await _control.SimulateRequestAsync(Area, ct);
        if (provider == AuthProvider.Email) return IdentityResult.Failed;
        var (subject, email, name) = _store.SocialIdentity(provider);

        // D-08: the account comes from the provider's identity; no password is ever stored.
        var stored = _store.FindByIdentity(provider, subject)
            ?? _store.Create(name, email, new AuthIdentity(provider, subject, HasPassword: false), password: null,
                emailVerified: true, marketingConsent: SignUpRules.DefaultMarketingConsent, guestOrderLinkToken: null);
        if (stored is null) return IdentityResult.Failed;
        LinkGuestOrder(stored.Account.Id, guestOrderLinkToken); // ACCT-FR-003
        return Open(stored.Account.Id, provider);
    }

    public async ValueTask<Member?> GetMemberAsync(string accessToken, CancellationToken ct)
    {
        await _control.SimulateRequestAsync(Area, ct);
        return CurrentMember(accessToken);
    }

    /// <summary>ACCT-FR-002: a new verification email for the session's Member (unless already verified).</summary>
    public async ValueTask ResendVerificationAsync(string accessToken, CancellationToken ct)
    {
        await _control.SimulateRequestAsync(Area, ct);
        if (_store.SessionMember(accessToken) is not { } id || _store.Find(id) is not { } a || a.Account.IsEmailVerified) return;
        _outbox.Send(OutboxEmailKind.Verification, a.Email, id, _clock.Now);
    }

    /// <summary>
    /// The Member for a token, or null when the session ended. In Mock mode the mock world's identity
    /// (<see cref="IMockControl.SignedInMemberId"/>) is the device session: a DevPanel reset or sign-in-as ends it.
    /// </summary>
    internal Member? CurrentMember(string accessToken)
    {
        if (_store.SessionMember(accessToken) is not { } id || _control.SignedInMemberId != id) return null;
        if (_store.Find(id) is not { } a || a.Account.Status != AccountStatus.Active) return null;
        var method = a.Account.Identities[0].Provider;
        return MockAccountStore.ToMember(a, method);
    }

    private IdentityResult Open(string memberId, AuthProvider method)
    {
        var (access, refresh) = _store.OpenSession(memberId);
        var member = MockAccountStore.ToMember(_store.Find(memberId)!, method);
        _control.SignInAs(memberId); // mock world: the device is now this Member (004 merges its Cart on this signal too)
        return IdentityResult.Success(new AuthSession(member, access, refresh));
    }

    private void LinkGuestOrder(string memberId, string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return;
        // The token is the guest order's status token (005 OrderLink). Linking the 005 Order record itself (Order.MemberId)
        // needs a 005 seam; the account keeps the link so sign-in or 005 can apply it.
        if (_services.GetService<MockOrderBackOffice>() is { } backOffice && backOffice.FindByToken(token) is null) return;
        _store.LinkOrder(memberId, token);
    }

    private void OnControlChanged(object? sender, EventArgs e) => SessionsChanged?.Invoke(this, EventArgs.Empty);

    public void Dispose() => _control.Changed -= OnControlChanged;
}
