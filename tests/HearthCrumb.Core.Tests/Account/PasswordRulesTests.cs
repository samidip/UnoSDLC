using HearthCrumb.Models;
using HearthCrumb.Rules;

namespace HearthCrumb.Core.Tests.Account;

/// <summary>US-ACCT-01 S1: password minimum 10 characters, strength shown. ACCT-FR-001 (006 tasks T039).</summary>
public class PasswordRulesTests
{
    [TestCase("")]
    [TestCase("short")]
    [TestCase("Abcdef1!x")] // 9 characters
    public void US_ACCT_01_S1_UnderTenCharactersIsTooShort(string password)
    {
        PasswordRules.Evaluate(password).Should().Be(PasswordStrength.TooShort);
        PasswordRules.IsAcceptable(password, "new@example.com").Should().BeFalse();
    }

    [Test]
    public void US_ACCT_01_S1_TenCharactersIsAcceptable() =>
        PasswordRules.IsAcceptable("abcdefghij", "new@example.com").Should().BeTrue();

    [Test]
    public void US_ACCT_01_S1_Over128CharactersIsRejected()
    {
        PasswordRules.IsAcceptable(new string('a', 128), "new@example.com").Should().BeTrue();
        PasswordRules.IsAcceptable(new string('a', 129), "new@example.com").Should().BeFalse();
    }

    [TestCase("new@example.com")]
    [TestCase("NEW@EXAMPLE.COM")]
    public void US_ACCT_01_S1_PasswordEqualToEmailIsRejected(string password) =>
        PasswordRules.IsAcceptable(password, "new@example.com").Should().BeFalse();

    // score = character classes (lower, upper, digit, symbol) + (length ≥ 14) + (length ≥ 18): Weak ≤ 1, Fair 2–3, Strong ≥ 4
    [TestCase("abcdefghij", PasswordStrength.Weak)]            // 1 class
    [TestCase("abcdefghiJ", PasswordStrength.Fair)]            // 2 classes
    [TestCase("abcdefghiJ1", PasswordStrength.Fair)]           // 3 classes
    [TestCase("abcdefghiJ1!", PasswordStrength.Strong)]        // 4 classes
    [TestCase("abcdefghijklmn", PasswordStrength.Fair)]        // 1 class + length 14
    [TestCase("abcdefghijklmnopqr", PasswordStrength.Fair)]    // 1 class + 14 + 18 = 3
    [TestCase("abcdefghijklmnopqR", PasswordStrength.Strong)]  // 2 classes + 14 + 18 = 4
    [TestCase("abcdefghijklmnopq", PasswordStrength.Fair)]     // 17 characters: 1 + 1
    [TestCase("Bakery-Lover-2026", PasswordStrength.Strong)]   // quickstart §5 US-ACCT-01 step 2
    public void US_ACCT_01_S1_StrengthBoundaries(string password, PasswordStrength expected) =>
        PasswordRules.Evaluate(password).Should().Be(expected);

    [TestCase("short", 0)]
    [TestCase("abcdefghij", 1)]
    [TestCase("abcdefghiJ", 2)]
    [TestCase("abcdefghiJ1", 3)]
    [TestCase("Bakery-Lover-2026", 4)]
    public void US_ACCT_01_S1_MeterShowsLevelOutOfFour(string password, int level) =>
        PasswordRules.MeterLevel(password).Should().Be(level);
}
