using System.Runtime.CompilerServices;
using System.Threading.Channels;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Rules;
using HearthCrumb.Services;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Presentation.Account;

/// <summary>
/// App-side <see cref="IAuthService"/> (006 tasks T034, T047). US-ACCT-01: email and Apple/Google sign-up sign the
/// customer in; tokens go only to <see cref="ISecureStorage"/> (ACCT-FR-006, NFR-SEC-02); 004's Cart merge is awaited
/// before <c>EntityMessage&lt;Member&gt;(Created)</c> is published (IC-02, research R-10).
/// </summary>
/// <remarks>
/// Plan R-01 wraps Uno's <c>IAuthenticationService</c> (custom "Password" + "Social" providers). Wiring
/// <c>UseAuthentication</c> needs App.xaml.cs and the AuthenticationOidc UnoFeature (FCR-1, T033), which Layer 4 area
/// agents may not edit, so this class talks to <see cref="IIdentityService"/> directly; swapping in the Uno provider
/// later keeps this interface. Sign-in, restore and sign-out arrive with the sign-in story.
/// </remarks>
public sealed class AuthService : IAuthService, IDisposable
{
    public const string AccessTokenKey = "acct/access-token";
    public const string RefreshTokenKey = "acct/refresh-token";

    private readonly IIdentityService _identity;
    private readonly ICartService _cart;
    private readonly IMessenger _messenger;
    private readonly ISecureStorage _secure;
    private readonly ILogger<AuthService> _logger;
    private readonly Lock _gate = new();
    private readonly List<ChannelWriter<Member?>> _observers = [];
    private AuthSession? _session;

    public AuthService(IIdentityService identity, ICartService cart, IMessenger messenger, ISecureStorage secure, ILogger<AuthService> logger)
    {
        _identity = identity;
        _cart = cart;
        _messenger = messenger;
        _secure = secure;
        _logger = logger;
        _identity.SessionsChanged += OnSessionsChanged;
    }

    public Member? CurrentMember
    {
        get { lock (_gate) return _session?.Member; }
    }

    public async IAsyncEnumerable<Member?> ObserveMemberAsync([EnumeratorCancellation] CancellationToken ct)
    {
        var channel = Channel.CreateUnbounded<Member?>(new UnboundedChannelOptions { SingleReader = true });
        lock (_gate)
        {
            channel.Writer.TryWrite(_session?.Member);
            _observers.Add(channel.Writer);
        }
        try
        {
            await foreach (var member in channel.Reader.ReadAllAsync(ct)) yield return member;
        }
        finally
        {
            lock (_gate) _observers.Remove(channel.Writer);
        }
    }

    /// <summary>US-ACCT-01 S1, S3, S4, S5.</summary>
    public async ValueTask<AuthResult> SignUpAsync(SignUpRequest request, CancellationToken ct)
    {
        var result = await _identity.SignUpAsync(SignUpRules.Normalize(request), ct);
        return await CompleteAsync(result, ct);
    }

    /// <summary>US-ACCT-01 S2, S3 (D-08: no password).</summary>
    public async ValueTask<AuthResult> SignUpWithProviderAsync(AuthProvider provider, SignUpPrefill? prefill, CancellationToken ct)
    {
        var result = await _identity.SignInWithProviderAsync(provider, prefill?.GuestOrderLinkToken, ct);
        return await CompleteAsync(result, ct);
    }

    /// <summary>ACCT-FR-002.</summary>
    public async ValueTask ResendVerificationAsync(CancellationToken ct)
    {
        if (Session() is { } s) await _identity.ResendVerificationAsync(s.AccessToken, ct);
    }

    public async ValueTask<Member?> RefreshMemberAsync(CancellationToken ct)
    {
        if (Session() is not { } s) return null;
        var member = await _identity.GetMemberAsync(s.AccessToken, ct);
        if (member is null)
        {
            await EndLocalSessionAsync(s, ct);
            return null;
        }
        if (member != s.Member)
        {
            lock (_gate)
            {
                if (!ReferenceEquals(_session, s)) return _session?.Member;
                _session = s with { Member = member };
            }
            _messenger.Send(new EntityMessage<Member>(EntityChange.Updated, member));
            Notify(member);
        }
        return member;
    }

    private async ValueTask<AuthResult> CompleteAsync(IdentityResult result, CancellationToken ct)
    {
        if (result.Outcome != AuthOutcome.Succeeded || result.Session is not { } session)
        {
            return new AuthResult(result.Outcome == AuthOutcome.Succeeded ? AuthOutcome.Failed : result.Outcome, null, result.RetryAfter);
        }

        // ACCT-FR-006: tokens only in secure storage, never in the offline cache or settings.
        await _secure.SetAsync(AccessTokenKey, session.AccessToken, ct);
        await _secure.SetAsync(RefreshTokenKey, session.RefreshToken, ct);
        lock (_gate) _session = session;

        // IC-02: the Guest Cart merges into the Member Cart before anyone hears about the Member (US-CART-03).
        try
        {
            await _cart.MergeOnSignInAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Cart merge after sign-up failed; the Cart retries on its next sync");
        }

        _messenger.Send(new EntityMessage<Member>(EntityChange.Created, session.Member));
        Notify(session.Member);
        return AuthResult.Success(session.Member);
    }

    private async ValueTask EndLocalSessionAsync(AuthSession ended, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_session, ended)) return;
            _session = null;
        }
        await _secure.RemoveAsync(AccessTokenKey, ct);
        await _secure.RemoveAsync(RefreshTokenKey, ct);
        _messenger.Send(new EntityMessage<Member>(EntityChange.Deleted, ended.Member)); // ACCT-FR-008: areas drop Member data
        Notify(null);
    }

    private AuthSession? Session()
    {
        lock (_gate) return _session;
    }

    private void Notify(Member? member)
    {
        lock (_gate)
        {
            foreach (var w in _observers) w.TryWrite(member);
        }
    }

    private void OnSessionsChanged(object? sender, EventArgs e) => _ = RecheckAsync();

    private async Task RecheckAsync()
    {
        try
        {
            await RefreshMemberAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Session re-check failed; keeping the current session");
        }
    }

    public void Dispose() => _identity.SessionsChanged -= OnSessionsChanged;
}
