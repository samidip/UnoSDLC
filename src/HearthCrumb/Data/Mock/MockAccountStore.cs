using System.Security.Cryptography;
using System.Text;
using HearthCrumb.Abstractions;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;

namespace HearthCrumb.Data.Mock;

/// <summary>
/// The identity service's data in Mock mode (006 task T026): accounts, credentials, social identities, sessions and
/// guest-order links. Seeded from <c>Seed/members.json</c> (Rosa, Daniel, Maya); <see cref="Reset"/> restores the seed so a
/// scenario gives the same result on every run. US-ACCT-01; later stories add favorites, loyalty, cards and data requests.
/// </summary>
public sealed partial class MockAccountStore
{
    private readonly IClock _clock;
    private readonly Lock _gate = new();
    private readonly Dictionary<string, StoredAccount> _accounts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _sessions = new(StringComparer.Ordinal); // access or refresh token → member id
    private IReadOnlyList<SocialSeed> _social = [];
    private int _nextMember;

    public MockAccountStore(IClock clock)
    {
        _clock = clock;
        Reset();
    }

    /// <summary>A stored account. Passwords are kept only as a salted hash (the seed's plain passwords are hashed on load).</summary>
    public sealed record StoredAccount(
        CustomerAccount Account,
        string Name,
        string Email,
        string? PasswordHash,
        string? PreferredStoreId,
        bool MarketingConsent,
        DateTimeOffset? MarketingConsentAt,
        IImmutableList<string> LinkedOrderTokens);

    public IReadOnlyList<StoredAccount> Accounts
    {
        get { lock (_gate) return _accounts.Values.ToList(); }
    }

    public StoredAccount? Find(string memberId)
    {
        lock (_gate) return _accounts.GetValueOrDefault(memberId);
    }

    /// <summary>The account whose email identity is <paramref name="email"/> (case-insensitive), or null.</summary>
    public StoredAccount? FindByEmail(string email)
    {
        lock (_gate) return FindByEmailCore(email);
    }

    /// <summary>The account with a <paramref name="provider"/> identity whose subject is <paramref name="subject"/>, or null.</summary>
    public StoredAccount? FindByIdentity(AuthProvider provider, string subject)
    {
        lock (_gate)
        {
            return _accounts.Values.FirstOrDefault(a => a.Account.Identities.Any(i => i.Provider == provider && i.Subject == subject));
        }
    }

    /// <summary>The mock provider's identity for Apple/Google (seed <c>socialIdentities</c>).</summary>
    public (string Subject, string Email, string Name) SocialIdentity(AuthProvider provider)
    {
        var seed = _social.FirstOrDefault(s => s.Provider == provider)
            ?? throw new InvalidOperationException($"No mock {provider} identity in members.json");
        return (seed.Subject, seed.Email, seed.Name);
    }

    /// <summary>
    /// Creates an Active account. Returns null when the email (or the provider subject) is already registered, so
    /// the caller can answer EmailUnavailable without details (US-ACCT-01 S4, ACCT-FR-007).
    /// </summary>
    public StoredAccount? Create(string name, string email, AuthIdentity identity, string? password, bool emailVerified,
        bool marketingConsent, string? guestOrderLinkToken)
    {
        lock (_gate)
        {
            if (identity.Provider == AuthProvider.Email && FindByEmailCore(email) is not null) return null;
            if (_accounts.Values.Any(a => a.Account.Identities.Any(i => i.Provider == identity.Provider && i.Subject == identity.Subject))) return null;
            var now = _clock.Now;
            var id = $"member-{++_nextMember:0000}";
            var account = new CustomerAccount(id, AccountStatus.Active, now, emailVerified, ImmutableList.Create(identity), now, null);
            var stored = new StoredAccount(account, name, email, password is null ? null : Hash(id, password), null,
                marketingConsent, marketingConsent ? now : null,
                guestOrderLinkToken is { Length: > 0 } t ? ImmutableList.Create(t) : ImmutableList<string>.Empty);
            _accounts[id] = stored;
            return stored;
        }
    }

    /// <summary>ACCT-FR-003: links a guest order (by its link token) to a Member.</summary>
    public void LinkOrder(string memberId, string guestOrderLinkToken)
    {
        lock (_gate)
        {
            if (!_accounts.TryGetValue(memberId, out var a) || a.LinkedOrderTokens.Contains(guestOrderLinkToken)) return;
            _accounts[memberId] = a with { LinkedOrderTokens = a.LinkedOrderTokens.Add(guestOrderLinkToken) };
        }
    }

    /// <summary>ACCT-FR-002: marks the Member's email verified.</summary>
    public bool MarkEmailVerified(string memberId)
    {
        lock (_gate)
        {
            if (!_accounts.TryGetValue(memberId, out var a)) return false;
            _accounts[memberId] = a with { Account = a.Account with { IsEmailVerified = true } };
            return true;
        }
    }

    /// <summary>Checks an email + password (the sign-in story uses it).</summary>
    public bool CheckPassword(string memberId, string password)
    {
        lock (_gate)
        {
            return _accounts.TryGetValue(memberId, out var a) && a.PasswordHash is not null && a.PasswordHash == Hash(memberId, password);
        }
    }

    /// <summary>Issues a session: returns (access token, refresh token).</summary>
    public (string Access, string Refresh) OpenSession(string memberId)
    {
        lock (_gate)
        {
            var access = "at-" + Guid.NewGuid().ToString("N");
            var refresh = "rt-" + Guid.NewGuid().ToString("N");
            _sessions[access] = memberId;
            _sessions[refresh] = memberId;
            return (access, refresh);
        }
    }

    /// <summary>The member id of a live session token, or null.</summary>
    public string? SessionMember(string token)
    {
        lock (_gate) return _sessions.GetValueOrDefault(token);
    }

    /// <summary>Ends every session of <paramref name="memberId"/> (sign-out everywhere, deletion).</summary>
    public void RevokeSessions(string memberId)
    {
        lock (_gate)
        {
            foreach (var key in _sessions.Where(kv => kv.Value == memberId).Select(kv => kv.Key).ToList()) _sessions.Remove(key);
        }
    }

    /// <summary>The Member projection of a stored account (006 data-model "Member").</summary>
    public static Member ToMember(StoredAccount a, AuthProvider method) =>
        new(a.Account.Id, a.Name, a.Email, a.Account.IsEmailVerified, a.PreferredStoreId, method);

    /// <summary>Restores members.json and drops every session and account created since.</summary>
    public void Reset()
    {
        var seed = SeedLoader.Load<MembersSeed>("members.json");
        lock (_gate)
        {
            _accounts.Clear();
            _sessions.Clear();
            _nextMember = 0;
            _social = seed.SocialIdentities;
            foreach (var m in seed.Members)
            {
                var account = new CustomerAccount(m.Id, AccountStatus.Active, m.CreatedAt, m.EmailVerified,
                    ImmutableList.Create(new AuthIdentity(AuthProvider.Email, m.Email, HasPassword: true)), m.CreatedAt, null);
                _accounts[m.Id] = new StoredAccount(account, m.Name, m.Email, Hash(m.Id, m.Password), m.PreferredStoreId,
                    false, null, ImmutableList<string>.Empty);
            }
        }
    }

    private StoredAccount? FindByEmailCore(string email)
    {
        var e = (email ?? "").Trim();
        return _accounts.Values.FirstOrDefault(a =>
            a.Account.Identities.Any(i => i.Provider == AuthProvider.Email && string.Equals(i.Subject, e, StringComparison.OrdinalIgnoreCase)));
    }

    private static string Hash(string salt, string password) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(salt + ":" + password)));

    private sealed record MembersSeed(IReadOnlyList<MemberSeed> Members, IReadOnlyList<SocialSeed> SocialIdentities);

    internal sealed partial record MemberSeed(string Id, string Name, string Email, string Password, bool EmailVerified, string? PreferredStoreId, DateTimeOffset CreatedAt);

    private sealed record SocialSeed(AuthProvider Provider, string Subject, string Email, string Name);
}
