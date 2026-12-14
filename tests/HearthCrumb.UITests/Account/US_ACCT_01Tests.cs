namespace HearthCrumb.UITests.Account;

/// <summary>
/// US-ACCT-01 Create an account (WI-ACCT-01). Mock mode; each test starts from the "default" scenario (seed members.json).
/// Layer 5 runs these at Compact and Expanded.
/// </summary>
public class US_ACCT_01Tests : UiTestBase
{
    private void OpenSignUp()
    {
        ApplyScenario("default");
        SelectRegion("Account");
        Tap("Account.SignUp");
        WaitFor("SignUp.Page");
    }

    private void Type(string automationId, string text)
    {
        WaitFor(automationId);
        App.ClearText(q => q.All().Marked(automationId));
        App.EnterText(q => q.All().Marked(automationId), text);
    }

    private string TextOf(string automationId)
    {
        WaitFor(automationId);
        return App.Query(q => q.All().Marked(automationId)).First().Text;
    }

    private bool IsEnabled(string automationId) => App.Query(q => q.All().Marked(automationId)).First().Enabled;

    private bool IsChecked(string automationId) =>
        App.Query(q => q.All().Marked(automationId).GetDependencyPropertyValue("IsChecked")).FirstOrDefault() is true;

    private void FillEmailForm(string email, string password = "Bakery-Lover-2026")
    {
        Type("SignUp.Name", "Sam Baker");
        Type("SignUp.Email", email);
        Type("SignUp.Password", password);
    }

    [Test]
    public void US_ACCT_01_S1_EmailSignUpRequiresFieldsAndSendsVerification()
    {
        OpenSignUp();
        IsEnabled("SignUp.Submit").Should().BeFalse("nothing is filled in");

        Type("SignUp.Password", "short");
        TextOf("SignUp.PasswordStrength").Should().Contain("Too short");
        TextOf("SignUp.Password.Error").Should().NotBeNullOrEmpty();

        FillEmailForm("new@example.com");
        TextOf("SignUp.PasswordStrength").Should().Contain("Strong");
        TextOf("SignUp.AcceptTerms.Error").Should().NotBeNullOrEmpty("terms are required");
        IsEnabled("SignUp.Submit").Should().BeFalse();

        Tap("SignUp.AcceptTerms");
        IsEnabled("SignUp.Submit").Should().BeTrue();
        Tap("SignUp.Submit");

        WaitFor("SignUp.CheckEmail", TimeSpan.FromSeconds(15));
        TextOf("SignUp.CheckEmail.Message").Should().Contain("new@example.com");
        TakeScreenshot("check-email");
        Tap("SignUp.CheckEmail.Done");

        TextOf("Account.Header.Name").Should().Be("Sam Baker");
        WaitFor("Account.VerifyBanner"); // verification email sent, not yet used

        ApplyScenario("acct-verify-email");
        App.Query(q => q.All().Marked("Account.VerifyBanner")).Where(r => r.Rect.Height > 0).Should().BeEmpty();
    }

    [TestCase("SignUp.Apple", "relay@privaterelay.example")]
    [TestCase("SignUp.Google", "sam.g@example.com")]
    public void US_ACCT_01_S2_AppleOrGoogleCreatesPasswordlessAccount(string button, string email)
    {
        OpenSignUp();
        Tap(button);
        TextOf("Account.Header.Email").Should().Be(email);
        App.Query(q => q.All().Marked("Account.VerifyBanner")).Where(r => r.Rect.Height > 0).Should().BeEmpty("the provider verified the email");
    }

    [Test]
    public void US_ACCT_01_S3_GuestSaveDetailsPrefillsAndLinksOrder()
    {
        // Needs 005's "Save your details" on OrderConfirmation (US-ORDER-01 S8), which navigates to SignUp with a SignUpPrefill.
        ApplyScenario("default");
        SelectRegion("Orders");
        if (!App.Query(q => q.All().Marked("OrderConfirmation.SaveDetails")).Any())
        {
            Assert.Ignore("OrderConfirmation.SaveDetails (005) is not available in this build");
        }
        Tap("OrderConfirmation.SaveDetails");
        WaitFor("SignUp.LinkedOrderNote");
        TextOf("SignUp.Name").Should().NotBeNullOrEmpty();
        TextOf("SignUp.Email").Should().NotBeNullOrEmpty();
    }

    [Test]
    public void US_ACCT_01_S4_RegisteredEmailOffersSignInOrReset()
    {
        OpenSignUp();
        FillEmailForm("rosa@example.com");
        Tap("SignUp.AcceptTerms");
        Tap("SignUp.Submit");

        WaitFor("SignUp.EmailUnavailable", TimeSpan.FromSeconds(15));
        WaitFor("SignUp.EmailUnavailable.SignIn");
        WaitFor("SignUp.EmailUnavailable.Reset");
        App.Query(q => q.All().Marked("SignUp.CheckEmail")).Where(r => r.Rect.Height > 0).Should().BeEmpty();
    }

    [Test]
    public void US_ACCT_01_S5_MarketingConsentUncheckedAndSeparate()
    {
        OpenSignUp();
        IsChecked("SignUp.MarketingConsent").Should().BeFalse();
        IsChecked("SignUp.AcceptTerms").Should().BeFalse();

        FillEmailForm("consent@example.com");
        Tap("SignUp.MarketingConsent");
        IsChecked("SignUp.AcceptTerms").Should().BeFalse("marketing consent is a separate box");
        IsEnabled("SignUp.Submit").Should().BeFalse("marketing consent never satisfies terms");
    }
}
