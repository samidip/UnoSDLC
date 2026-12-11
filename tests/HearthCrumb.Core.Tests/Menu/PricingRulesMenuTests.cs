using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Menu.MenuTestData;

namespace HearthCrumb.Core.Tests.Menu;

/// <summary>US-MENU-01 S2 card price and US-MENU-02 detail price. MENU-FR-002, MENU-FR-006.</summary>
public class PricingRulesMenuTests
{
    [Test]
    public void US_MENU_01_S2_ItemWithoutOptions_ShowsBasePrice()
    {
        var (price, isFrom) = PricingRules.FromPrice(Item("almond-croissant", "pastries", 4.75m));
        price.Should().Be(Money.Usd(4.75m));
        isFrom.Should().BeFalse();
        price.Format(System.Globalization.CultureInfo.GetCultureInfo("en-US")).Should().Be("$4.75");
    }

    [Test]
    public void US_MENU_01_S2_ItemWhoseOptionsChangePrice_ShowsFromPrice()
    {
        var (price, isFrom) = PricingRules.FromPrice(Item("latte", "drinks", 4.25m, groups: LatteGroups));
        price.Should().Be(Money.Usd(4.25m));
        isFrom.Should().BeTrue("Large and oat milk cost more (\"from $4.25\")");
    }

    [Test]
    public void FromPrice_AddsTheCheapestRequiredModifier()
    {
        var item = Item("x", "drinks", 3m, groups: [Group("size", 1, 1, Opt("m", 0.50m), Opt("l", 1m))]);
        PricingRules.FromPrice(item).Should().Be((Money.Usd(3.50m), true));
    }

    [Test]
    public void US_MENU_02_UnitPriceAndTotal_AddSelectedModifiers()
    {
        var latte = Item("latte", "drinks", 4.25m, groups: LatteGroups);
        OptionSelection[] large_oat = [new("latte-size", "latte-size-large"), new("latte-milk", "latte-milk-oat")];

        PricingRules.UnitPrice(latte, large_oat).Should().Be(Money.Usd(5.60m));
        PricingRules.Total(latte, large_oat, 2).Should().Be(Money.Usd(11.20m));
        PricingRules.Total(latte, [], 3).Should().Be(Money.Usd(12.75m));
    }
}

/// <summary>US-MENU-03 live total (task T046). MENU-FR-006.</summary>
public class PricingRulesOptionTests
{
    [Test]
    public void US_MENU_03_S2_TotalFollowsOptionsAndQuantity()
    {
        var latte = Item("latte", "drinks", 4.25m, groups: LatteGroups);
        OptionSelection[] small_whole = [new("latte-size", "latte-size-small"), new("latte-milk", "latte-milk-whole")];
        OptionSelection[] large_oat = [new("latte-size", "latte-size-large"), new("latte-milk", "latte-milk-oat")];
        OptionSelection[] large_oat_addons = [.. large_oat, new("latte-addons", "latte-addon-shot", "latte-addon-vanilla")];

        PricingRules.Total(latte, small_whole, 1).Should().Be(Money.Usd(4.25m));
        PricingRules.Total(latte, large_oat, 1).Should().Be(Money.Usd(5.60m));
        PricingRules.Total(latte, large_oat, 2).Should().Be(Money.Usd(11.20m));
        PricingRules.Total(latte, large_oat_addons, 1).Should().Be(Money.Usd(7.10m));
    }

    [Test]
    public void StorePrice_IsTheBase()
    {
        var harbor = Item("latte", "drinks", 4.50m, groups: LatteGroups);
        PricingRules.UnitPrice(harbor, [new("latte-size", "latte-size-large"), new("latte-milk", "latte-milk-oat")]).Should().Be(Money.Usd(5.85m));
    }
}
