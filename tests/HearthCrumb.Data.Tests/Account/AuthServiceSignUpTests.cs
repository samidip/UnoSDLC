using System.Reflection;
using CommunityToolkit.Mvvm.Messaging;
using HearthCrumb.Abstractions;
using HearthCrumb.Models;
using HearthCrumb.Presentation.Account;
using HearthCrumb.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Uno.Extensions.Reactive.Messaging;

namespace HearthCrumb.Data.Tests.Account;

/// <summary>US-ACCT-01: the app-side AuthService over the mock identity service (006 tasks T034, T047). IC-02, ACCT-FR-006.</summary>
public class AuthServiceSignUpTests : AccountFixture
{
    private readonly List<string> _log = [];
    private readonly Dictionary<string, string> _secure = [];
    private IMessenger _messenger = null!;
    private AuthService _auth = null!;

    [SetUp]
    public void SetUpAuth()
    {
        _log.Clear();
        _secure.Clear();
        _messenger = new StrongReferenceMessenger();
        _messenger.Register<EntityMessage<Member>>(this, (_, m) => _log.Add($"member:{m.Change}"));
        _auth = new AuthService(Identity, RecordingCart.Create(_log), _messenger, new FakeSecureStorage(_secure), NullLogger<AuthService>.Instance);
    }

    [TearDown]
    public void TearDownAuth() => _auth.Dispose();

    private static SignUpRequest NewMember(string email = "new@example.com") =>
        new("  Sam Baker ", email, "Bakery-Lover-2026", AcceptTerms: true, MarketingConsent: false);

    [Test]
    public async Task US_ACCT_01_S1_SignUpSignsInMergesCartThenPublishesMember()
    {
        var result = await _auth.SignUpAsync(NewMember(), default);

        result.Succeeded.Should().BeTrue();
        result.Member!.DisplayName.Should().Be("Sam Baker"); // normalized
        _auth.CurrentMember.Should().Be(result.Member);
        _log.Should().Equal("cart:merge", "member:Created"); // IC-02: merge awaited before the message
    }

    [Test]
    public async Task US_ACCT_01_S1_TokensGoOnlyToSecureStorage()
    {
        await _auth.SignUpAsync(NewMember(), default);
        _secure.Keys.Should().BeEquivalentTo(AuthService.AccessTokenKey, AuthService.RefreshTokenKey);
        _secure.Values.Should().NotContain(v => v.Contains("Bakery-Lover-2026"));
    }

    [TestCase(AuthProvider.Apple)]
    [TestCase(AuthProvider.Google)]
    public async Task US_ACCT_01_S2_ProviderSignUpSignsInWithoutPassword(AuthProvider provider)
    {
        var result = await _auth.SignUpWithProviderAsync(provider, null, default);
        result.Succeeded.Should().BeTrue();
        result.Member!.SignInMethod.Should().Be(provider);
        _log.Should().Equal("cart:merge", "member:Created");
    }

    [Test]
    public async Task US_ACCT_01_S4_RegisteredEmailStaysGuest()
    {
        var result = await _auth.SignUpAsync(NewMember("rosa@example.com"), default);
        result.Outcome.Should().Be(AuthOutcome.EmailUnavailable);
        result.Member.Should().BeNull();
        _auth.CurrentMember.Should().BeNull();
        _log.Should().BeEmpty();
        _secure.Should().BeEmpty();
    }

    [Test]
    public async Task US_ACCT_01_S1_VerifyingTheEmailUpdatesTheMember()
    {
        await _auth.SignUpAsync(NewMember(), default);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var e = _auth.ObserveMemberAsync(cts.Token).GetAsyncEnumerator(cts.Token);
        (await e.MoveNextAsync()).Should().BeTrue();
        e.Current!.IsEmailVerified.Should().BeFalse();

        Control.VerifyLatestEmail().Should().BeTrue();
        (await e.MoveNextAsync()).Should().BeTrue();
        e.Current!.IsEmailVerified.Should().BeTrue();
    }

    [Test]
    public async Task US_ACCT_01_S1_DeviceResetEndsTheLocalSession()
    {
        await _auth.SignUpAsync(NewMember(), default);
        await Control.ResetDeviceStateAsync();
        (await _auth.RefreshMemberAsync(default)).Should().BeNull();
        _auth.CurrentMember.Should().BeNull();
        _secure.Should().BeEmpty();
        _log.Should().Contain("member:Deleted");
    }

    /// <summary>ICartService double recording MergeOnSignInAsync; robust to members 004 adds.</summary>
    public class RecordingCart : DispatchProxy
    {
        private List<string> _log = null!;

        public static ICartService Create(List<string> log)
        {
            var proxy = Create<ICartService, RecordingCart>();
            ((RecordingCart)(object)proxy)._log = log;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name != nameof(ICartService.MergeOnSignInAsync)) throw new NotSupportedException(targetMethod?.Name);
            lock (_log) _log.Add("cart:merge");
            return new ValueTask<CartMergeResult>(default(CartMergeResult)!);
        }
    }

    private sealed class FakeSecureStorage(Dictionary<string, string> values) : ISecureStorage
    {
        public ValueTask<string?> GetAsync(string key, CancellationToken ct = default) => new(values.GetValueOrDefault(key));
        public ValueTask SetAsync(string key, string value, CancellationToken ct = default) { values[key] = value; return ValueTask.CompletedTask; }
        public ValueTask RemoveAsync(string key, CancellationToken ct = default) { values.Remove(key); return ValueTask.CompletedTask; }
    }
}
