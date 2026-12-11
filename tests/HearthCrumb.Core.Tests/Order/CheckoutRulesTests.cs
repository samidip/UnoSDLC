using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Order.OrderTestData;

namespace HearthCrumb.Core.Tests.Order;

/// <summary>US-ORDER-01 (WI-ORDER-01a): CheckoutRules. ORDER-FR-002, ORDER-FR-003, ORDER-FR-005, ORDER-FR-019, D-09, D-12.</summary>
public class CheckoutRulesTests
{
    [Test]
    public void US_ORDER_01_S2_GuestContactRequired()
    {
        var v = CheckoutRules.ValidateContact(new CustomerContact(" ", "", ""));
        v.IsValid.Should().BeFalse();
        v.Name.Should().Be(ContactFieldError.Required);
        v.Email.Should().Be(ContactFieldError.Required);
        v.Phone.Should().Be(ContactFieldError.Required);
    }

    [TestCase("rosa@", ContactFieldError.Invalid)]
    [TestCase("rosa example.com", ContactFieldError.Invalid)]
    [TestCase("rosa@example", ContactFieldError.Invalid)]
    [TestCase("rosa.alvarez@example.com", ContactFieldError.None)]
    public void US_ORDER_01_S2_GuestEmailValidated(string email, ContactFieldError expected) =>
        CheckoutRules.ValidateContact(Rosa with { Email = email }).Email.Should().Be(expected);

    [Test]
    public void US_ORDER_01_S2_GuestNameTrimmedAndAtMost80() 
    {
        CheckoutRules.ValidateContact(Rosa with { Name = new string('a', 81) }).Name.Should().Be(ContactFieldError.TooLong);
        CheckoutRules.ValidateContact(Rosa with { Name = "  " + new string('a', 80) + "  " }).Name.Should().Be(ContactFieldError.None);
    }

    [TestCase("(206) 555-0187", "+12065550187")]
    [TestCase("206.555.0187", "+12065550187")]
    [TestCase("+1 206 555 0187", "+12065550187")]
    [TestCase("1-206-555-0187", "+12065550187")]
    [TestCase("(206) 555-01", null)]
    [TestCase("+44 20 7946 0958", null)]
    [TestCase("055-555-0187", null)]
    [TestCase("206-555-O187", null)]
    public void US_ORDER_01_S2_GuestMobileNormalizedToUsE164(string input, string? expected) =>
        CheckoutRules.NormalizeMobile(input).Should().Be(expected);

    [Test]
    public void US_ORDER_01_S2_ContactNormalizedForTheOrder() =>
        CheckoutRules.Normalize(new CustomerContact(" Rosa ", " rosa@example.com ", "(206) 555-0187"))
            .Should().Be(new CustomerContact("Rosa", "rosa@example.com", "+12065550187"));

    [Test]
    public void US_ORDER_01_S1_FinalTotalAddsUpWithTax() =>
        CheckoutRules.ValidateTotals(Quote()).Should().BeTrue();

    [Test]
    public void US_ORDER_01_S1_TotalWithAnExtraAmountIsRejected_NoTip() =>
        CheckoutRules.ValidateTotals(Quote(total: 12.41m)).Should().BeFalse("a tip or any unexplained amount breaks the sum (D-12)");

    [Test]
    public void US_ORDER_01_S1_CanSubmitWithValidDraftAndQuote() =>
        CheckoutRules.CanSubmit(Draft(), Quote(), isOnline: true).Should().BeTrue();

    [Test]
    public void US_ORDER_01_S1_CannotSubmitOffline_D09() =>
        CheckoutRules.CanSubmit(Draft(), Quote(), isOnline: false).Should().BeFalse();

    [Test]
    public void US_ORDER_01_S2_CannotSubmitWithInvalidContact() =>
        CheckoutRules.CanSubmit(Draft(Rosa with { MobileNumber = "555" }), Quote(), true).Should().BeFalse();

    [Test]
    public void US_ORDER_01_S4_CannotSubmitWithoutPaymentMethod() =>
        CheckoutRules.CanSubmit(Draft(method: null), Quote(), true).Should().BeFalse();

    [Test]
    public void US_ORDER_01_S7_BeginAttemptHasAFreshKey()
    {
        var a = CheckoutRules.BeginAttempt(Quote(), "h", Morning);
        var b = CheckoutRules.BeginAttempt(Quote(), "h", Morning);
        a.IdempotencyKey.Should().NotBe(b.IdempotencyKey);
        a.State.Should().Be(AttemptState.Pending);
        a.QuoteId.Should().Be("q1");
    }

    [TestCase(AttemptState.Conflict)]
    [TestCase(AttemptState.NotFound)]
    [TestCase(AttemptState.InProgress)]
    [TestCase(AttemptState.Succeeded)]
    public void US_ORDER_01_S7_SameKeyReusedUnlessDeclined(AttemptState state)
    {
        var a = CheckoutRules.BeginAttempt(Quote(), "h", Morning);
        var next = CheckoutRules.NextAttempt(a, new SubmitResult(state, null, null, null, false, null));
        next.IdempotencyKey.Should().Be(a.IdempotencyKey);
        next.State.Should().Be(state);
    }

    [Test]
    public void US_ORDER_01_S6_NewKeyAfterDecline()
    {
        var a = CheckoutRules.BeginAttempt(Quote(), "h", Morning);
        var next = CheckoutRules.NextAttempt(a, new SubmitResult(AttemptState.Declined, null, null, "card_declined", false, null));
        next.IdempotencyKey.Should().NotBe(a.IdempotencyKey);
        next.State.Should().Be(AttemptState.Pending);
    }
}
