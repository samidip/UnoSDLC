using System.Globalization;
using HearthCrumb.Models;
using HearthCrumb.Rules;

namespace HearthCrumb.Core.Tests.Common;

/// <summary>F037: Money is the base of every price, tax and total (CART-FR / ORDER-FR pricing rules).</summary>
public class MoneyTests
{
    [Test]
    public void Addition_KeepsFullPrecision_UntilRounded()
    {
        var sum = Money.Usd(0.005m) + Money.Usd(0.005m);
        sum.Amount.Should().Be(0.010m);
        sum.Round().Amount.Should().Be(0.01m);
    }

    [TestCase(1.005, 1.01)]
    [TestCase(1.004, 1.00)]
    [TestCase(-1.005, -1.01)]
    [TestCase(2.675, 2.68)]
    public void Round_IsHalfAwayFromZero_ToTheCent(decimal input, decimal expected) =>
        Money.Usd(input).Round().Amount.Should().Be(expected);

    [Test]
    public void Multiply_ByQuantity()
    {
        (Money.Usd(4.25m) * 3).Should().Be(Money.Usd(12.75m));
    }

    [Test]
    public void Mixing_Currencies_Throws()
    {
        var act = () => Money.Usd(1m) + new Money(1m, "EUR");
        act.Should().Throw<InvalidOperationException>();
    }

    [Test]
    public void Comparison_Operators()
    {
        (Money.Usd(4.75m) > Money.Usd(3.75m)).Should().BeTrue();
        (Money.Usd(3.75m) <= Money.Usd(3.75m)).Should().BeTrue();
    }

    [Test]
    public void Format_UsesDollarSign_AndTwoDecimals()
    {
        Money.Usd(24.85m).Format(CultureInfo.GetCultureInfo("en-US")).Should().Be("$24.85");
        Money.Usd(4.255m).Format(CultureInfo.GetCultureInfo("en-US")).Should().Be("$4.26");
    }

    [Test]
    public void Tax_At_SharedScenarioRate_RoundsOnce()
    {
        // Shared scenario (visual-qa RC-5): Elm Street tax rate 10.25 %
        PricingRules.Tax(Money.Usd(10.40m), 0.1025m).Should().Be(Money.Usd(1.07m));
    }

    [Test]
    public void Sum_RoundsOnlyAtTheEnd()
    {
        PricingRules.Sum([Money.Usd(0.333m), Money.Usd(0.333m), Money.Usd(0.333m)]).Should().Be(Money.Usd(1.00m));
    }
}

public class LocalizedTextTests
{
    [Test]
    public void Falls_Back_FromRegion_ToLanguage_ToDefault()
    {
        var text = new LocalizedText("Croissant", new Dictionary<string, string> { ["fr"] = "Croissant au beurre", ["es-MX"] = "Cuernito" });
        text.For(CultureInfo.GetCultureInfo("es-MX")).Should().Be("Cuernito");
        text.For(CultureInfo.GetCultureInfo("fr-CA")).Should().Be("Croissant au beurre");
        text.For(CultureInfo.GetCultureInfo("de-DE")).Should().Be("Croissant");
    }
}
