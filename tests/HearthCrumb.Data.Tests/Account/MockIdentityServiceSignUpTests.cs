using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Tests.Account;

/// <summary>US-ACCT-01: sign-up against the mock identity service (006 task T041). ACCT-FR-001..004, ACCT-FR-007.</summary>
public class MockIdentityServiceSignUpTests : AccountFixture
{
    private static SignUpRequest NewMember(string email = "new@example.com", bool marketing = false, string? token = null) =>
        new("Sam Baker", email, "Bakery-Lover-2026", AcceptTerms: true, MarketingConsent: marketing, GuestOrderLinkToken: token);

    [Test]
    public void US_ACCT_01_S1_SeedHasRosaDanielAndMaya()
    {
        Store.FindByEmail("rosa@example.com")!.Account.IsEmailVerified.Should().BeTrue();
        Store.FindByEmail("daniel@example.com").Should().NotBeNull();
        Store.FindByEmail("maya@example.com")!.Account.IsEmailVerified.Should().BeFalse();
        Store.CheckPassword("rosa", "CroissantLover1!").Should().BeTrue();
    }

    [Test]
    public async Task US_ACCT_01_S1_EmailSignUpCreatesUnverifiedMemberAndSendsVerification()
    {
        var result = await Identity.SignUpAsync(NewMember(), default);

        result.Outcome.Should().Be(AuthOutcome.Succeeded);
        var member = result.Session!.Member;
        member.DisplayName.Should().Be("Sam Baker");
        member.Email.Should().Be("new@example.com");
        member.IsEmailVerified.Should().BeFalse();
        member.SignInMethod.Should().Be(AuthProvider.Email);

        var mail = Outbox.Emails.Should().ContainSingle().Subject;
        mail.Kind.Should().Be(OutboxEmailKind.Verification);
        mail.To.Should().Be("new@example.com");
        mail.MemberId.Should().Be(member.Id);
        Control.AccountOutbox.Should().ContainSingle();
    }

    [Test]
    public async Task US_ACCT_01_S1_SignUpSignsTheMockWorldIn()
    {
        var result = await Identity.SignUpAsync(NewMember(), default);
        Control.SignedInMemberId.Should().Be(result.Session!.Member.Id);
        (await Identity.GetMemberAsync(result.Session.AccessToken, default))!.Id.Should().Be(result.Session.Member.Id);
    }

    [Test]
    public async Task US_ACCT_01_S1_TermsRequiredServerSide()
    {
        var result = await Identity.SignUpAsync(NewMember() with { AcceptTerms = false }, default);
        result.Outcome.Should().Be(AuthOutcome.Failed);
        Outbox.Emails.Should().BeEmpty();
    }

    [Test]
    public async Task US_ACCT_01_S1_PasswordIsNotStoredInPlainText()
    {
        var result = await Identity.SignUpAsync(NewMember(), default);
        var stored = Store.Find(result.Session!.Member.Id)!;
        stored.PasswordHash.Should().NotBeNullOrEmpty().And.NotContain("Bakery-Lover-2026");
        Store.CheckPassword(stored.Account.Id, "Bakery-Lover-2026").Should().BeTrue();
    }

    [Test]
    public async Task US_ACCT_01_S1_VerifyLatestEmailMarksTheMemberVerified()
    {
        var result = await Identity.SignUpAsync(NewMember(), default);
        Control.VerifyLatestEmail().Should().BeTrue();
        (await Identity.GetMemberAsync(result.Session!.AccessToken, default))!.IsEmailVerified.Should().BeTrue();
        Control.VerifyLatestEmail().Should().BeFalse("the link is single-use");
    }

    [Test]
    public async Task US_ACCT_01_S1_ResendSendsANewVerificationEmail()
    {
        var result = await Identity.SignUpAsync(NewMember(), default);
        await Identity.ResendVerificationAsync(result.Session!.AccessToken, default);
        Outbox.Emails.Where(e => e.Kind == OutboxEmailKind.Verification).Should().HaveCount(2);
    }

    [TestCase(AuthProvider.Apple, "relay@privaterelay.example")]
    [TestCase(AuthProvider.Google, "sam.g@example.com")]
    public async Task US_ACCT_01_S2_ProviderCreatesPasswordlessAccount(AuthProvider provider, string email)
    {
        var result = await Identity.SignInWithProviderAsync(provider, null, default);

        result.Outcome.Should().Be(AuthOutcome.Succeeded);
        result.Session!.Member.Email.Should().Be(email);
        result.Session.Member.SignInMethod.Should().Be(provider);
        var stored = Store.Find(result.Session.Member.Id)!;
        stored.PasswordHash.Should().BeNull();
        stored.Account.Identities.Should().ContainSingle().Which.Should().Be(
            new AuthIdentity(provider, provider == AuthProvider.Apple ? "apple-sub-001" : "google-sub-001", HasPassword: false));
        Outbox.Emails.Should().BeEmpty("the provider already verified the email");
    }

    [Test]
    public async Task US_ACCT_01_S2_SameProviderAgainSignsInToTheSameAccount()
    {
        var first = await Identity.SignInWithProviderAsync(AuthProvider.Apple, null, default);
        var second = await Identity.SignInWithProviderAsync(AuthProvider.Apple, null, default);
        second.Session!.Member.Id.Should().Be(first.Session!.Member.Id);
    }

    [Test]
    public async Task US_ACCT_01_S3_GuestOrderLinkTokenLinksTheOrder()
    {
        // Mock world without a 005 order for this token: the token is unknown to the back-office, so nothing is linked.
        var unknown = await Identity.SignUpAsync(NewMember(token: "no-such-order-token-123456"), default);
        Store.Find(unknown.Session!.Member.Id)!.LinkedOrderTokens.Should().BeEmpty();

        // With the shared scenario's active order, its status token links.
        await Control.ApplyScenarioAsync("active-order");
        var token = Sp.GetRequiredService<MockOrderBackOffice>().Orders.First().StatusToken;
        var linked = await Identity.SignUpAsync(NewMember(email: "maya.chen@example.com", token: token), default);
        Store.Find(linked.Session!.Member.Id)!.LinkedOrderTokens.Should().Equal(token);
    }

    [TestCase("rosa@example.com")]
    [TestCase("ROSA@example.com ")]
    public async Task US_ACCT_01_S4_RegisteredEmailIsUnavailableWithoutDetails(string email)
    {
        var accountsBefore = Store.Accounts.Count;
        var result = await Identity.SignUpAsync(NewMember(email: email), default);

        result.Should().Be(IdentityResult.EmailUnavailable); // no session, no member, nothing about the account
        Store.Accounts.Should().HaveCount(accountsBefore);
        Outbox.Emails.Should().BeEmpty();
        Control.SignedInMemberId.Should().BeNull();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task US_ACCT_01_S5_MarketingConsentIsStoredAsGivenAndSeparate(bool marketing)
    {
        var result = await Identity.SignUpAsync(NewMember(marketing: marketing), default);
        var stored = Store.Find(result.Session!.Member.Id)!;
        stored.MarketingConsent.Should().Be(marketing);
        (stored.MarketingConsentAt is not null).Should().Be(marketing);
        stored.Account.TermsAcceptedAt.Should().Be(Now);
    }

    [Test]
    public async Task US_ACCT_01_S1_DeviceResetRestoresTheSeed()
    {
        await Identity.SignUpAsync(NewMember(), default);
        await Control.ResetDeviceStateAsync();
        Store.FindByEmail("new@example.com").Should().BeNull();
        Outbox.Emails.Should().BeEmpty();
        Control.SignedInMemberId.Should().BeNull();
    }
}
