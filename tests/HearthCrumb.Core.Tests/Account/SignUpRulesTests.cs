using HearthCrumb.Models;
using HearthCrumb.Rules;

namespace HearthCrumb.Core.Tests.Account;

/// <summary>US-ACCT-01 S1 and S5: required fields and separate, unchecked marketing consent. ACCT-FR-001, ACCT-FR-004 (T040).</summary>
public class SignUpRulesTests
{
    private static readonly SignUpRequest Valid = new("Sam Baker", "new@example.com", "Bakery-Lover-2026", AcceptTerms: true, MarketingConsent: false);

    [Test]
    public void US_ACCT_01_S1_ValidRequestHasNoErrors() =>
        SignUpRules.Validate(Valid).Should().BeEmpty();

    [Test]
    public void US_ACCT_01_S1_EmptyRequestRequiresNameEmailPasswordAndTerms() =>
        SignUpRules.Validate(new SignUpRequest("", "", "", false, false)).Should().BeEquivalentTo(new[]
        {
            SignUpError.NameRequired, SignUpError.EmailRequired, SignUpError.PasswordRequired, SignUpError.TermsRequired,
        });

    [Test]
    public void US_ACCT_01_S1_WhitespaceNameIsRequired() =>
        SignUpRules.Validate(Valid with { Name = "   " }).Should().Equal(SignUpError.NameRequired);

    [Test]
    public void US_ACCT_01_S1_NameOver80IsTooLong()
    {
        SignUpRules.Validate(Valid with { Name = new string('a', 80) }).Should().BeEmpty();
        SignUpRules.Validate(Valid with { Name = new string('a', 81) }).Should().Equal(SignUpError.NameTooLong);
    }

    [TestCase("not-an-email")]
    [TestCase("a@b")]
    [TestCase("a b@example.com")]
    [TestCase("@example.com")]
    public void US_ACCT_01_S1_InvalidEmailIsRejected(string email) =>
        SignUpRules.Validate(Valid with { Email = email }).Should().Contain(SignUpError.EmailInvalid);

    [TestCase("new@example.com")]
    [TestCase(" New.Person+bakes@Example.co ")]
    public void US_ACCT_01_S1_ValidEmailIsAccepted(string email) =>
        SignUpRules.IsValidEmail(email).Should().BeTrue();

    [Test]
    public void US_ACCT_01_S1_ShortPasswordIsRejected() =>
        SignUpRules.Validate(Valid with { Password = "short" }).Should().Equal(SignUpError.PasswordTooShort);

    [Test]
    public void US_ACCT_01_S1_LongPasswordIsRejected() =>
        SignUpRules.Validate(Valid with { Password = new string('a', 129) }).Should().Equal(SignUpError.PasswordTooLong);

    [Test]
    public void US_ACCT_01_S1_PasswordEqualToEmailIsRejected() =>
        SignUpRules.Validate(Valid with { Email = "someone@example.com", Password = "someone@example.com" })
            .Should().Equal(SignUpError.PasswordSameAsEmail);

    [Test]
    public void US_ACCT_01_S1_TermsAreRequired() =>
        SignUpRules.Validate(Valid with { AcceptTerms = false }).Should().Equal(SignUpError.TermsRequired);

    [Test]
    public void US_ACCT_01_S5_MarketingConsentDefaultsToFalse() =>
        SignUpRules.DefaultMarketingConsent.Should().BeFalse();

    [Test]
    public void US_ACCT_01_S5_MarketingConsentIsIndependentOfTerms()
    {
        // Marketing consent never satisfies terms, and declining marketing never blocks sign-up.
        SignUpRules.Validate(Valid with { AcceptTerms = false, MarketingConsent = true }).Should().Equal(SignUpError.TermsRequired);
        SignUpRules.Validate(Valid with { AcceptTerms = true, MarketingConsent = false }).Should().BeEmpty();
    }

    [Test]
    public void US_ACCT_01_S1_NormalizeTrimsNameAndLowercasesEmail()
    {
        var n = SignUpRules.Normalize(Valid with { Name = "  Sam Baker ", Email = " New@Example.COM " });
        n.Name.Should().Be("Sam Baker");
        n.Email.Should().Be("new@example.com");
    }

    [Test]
    public void US_ACCT_01_S3_PrefillCarriesOrderContact()
    {
        var prefill = new SignUpPrefill("Maya Chen", "maya.chen@example.com", "+12065550142", "tok-123", "A123");
        prefill.IsFromGuestOrder.Should().BeTrue();
        SignUpPrefill.None.IsFromGuestOrder.Should().BeFalse();
    }
}
