using System.Collections.Immutable;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Menu.MenuTestData;

namespace HearthCrumb.Core.Tests.Menu;

/// <summary>US-MENU-03 option selection and quantity on ItemDetail (task T045). MENU-FR-005, MENU-FR-007, MENU-FR-008, D-06.</summary>
public class ItemSelectionRulesTests
{
    private static readonly OptionGroup[] Groups =
    [
        .. LatteGroups[..2],
        Group("latte-addons", 0, 3, Opt("latte-addon-shot", 1.00m), Opt("latte-addon-vanilla", 0.50m), Opt("latte-addon-caramel", 0.50m), Opt("latte-addon-hazelnut", 0.50m)),
    ];

    private static readonly MenuItem Latte = Item("latte", "drinks", 4.25m, groups: Groups);

    private static IImmutableList<OptionSelection> Pick(IImmutableList<OptionSelection> s, string group, string option) =>
        ItemSelectionRules.Toggle(Latte, s, group, option).Selections;

    [Test]
    public void US_MENU_03_S4_DefaultIsPreselected()
    {
        ItemSelectionRules.Defaults(Latte).Should().Equal(new OptionSelection("latte-size", "latte-size-small"));
    }

    [Test]
    public void US_MENU_03_S1_RequiredGroupWithoutChoice_BlocksAdd()
    {
        var s = ItemSelectionRules.Defaults(Latte);
        ItemSelectionRules.UnsatisfiedRequiredGroups(Latte, s).Select(g => g.Id).Should().Equal("latte-milk");
        ItemSelectionRules.CanAdd(Latte, s, 1).Should().BeFalse();

        s = Pick(s, "latte-milk", "latte-milk-oat");
        ItemSelectionRules.UnsatisfiedRequiredGroups(Latte, s).Should().BeEmpty();
        ItemSelectionRules.CanAdd(Latte, s, 1).Should().BeTrue();
    }

    [Test]
    public void SingleSelect_ReplacesTheChoice_AndReselectingKeepsIt()
    {
        var s = Pick(ItemSelectionRules.Defaults(Latte), "latte-size", "latte-size-large");
        ItemSelectionRules.Selected(s, "latte-size").Should().Equal("latte-size-large");
        s = Pick(s, "latte-size", "latte-size-large");
        ItemSelectionRules.Selected(s, "latte-size").Should().Equal("latte-size-large");
    }

    [Test]
    public void US_MENU_03_S3_MultiSelectMax_RefusesFurtherChoices_AndDisablesThem()
    {
        var s = ItemSelectionRules.Defaults(Latte);
        s = Pick(s, "latte-addons", "latte-addon-shot");
        s = Pick(s, "latte-addons", "latte-addon-vanilla");
        var third = ItemSelectionRules.Toggle(Latte, s, "latte-addons", "latte-addon-caramel");
        third.MaxReached.Should().BeTrue("the third add-on fills the group");
        s = third.Selections;

        var fourth = ItemSelectionRules.Toggle(Latte, s, "latte-addons", "latte-addon-hazelnut");
        fourth.MaxReached.Should().BeTrue();
        fourth.Selections.Should().Equal(s);
        ItemSelectionRules.IsOptionEnabled(Latte, s, "latte-addons", "latte-addon-hazelnut").Should().BeFalse();
        ItemSelectionRules.IsOptionEnabled(Latte, s, "latte-addons", "latte-addon-shot").Should().BeTrue("selected options can be cleared");

        s = Pick(s, "latte-addons", "latte-addon-shot");
        ItemSelectionRules.Selected(s, "latte-addons").Should().HaveCount(2);
        ItemSelectionRules.IsOptionEnabled(Latte, s, "latte-addons", "latte-addon-hazelnut").Should().BeTrue();
    }

    [Test]
    public void UnavailableOption_IsDisabled_AndCannotBeChosen()
    {
        var item = Item("x", "drinks", 3m, groups: [Group("milk", 1, 1, Opt("whole", 0), new Option("oat", "oat", Money.Usd(0.6m), IsAvailable: false))]);
        ItemSelectionRules.IsOptionEnabled(item, [], "milk", "oat").Should().BeFalse();
        ItemSelectionRules.Toggle(item, [], "milk", "oat").Selections.Should().BeEmpty();
    }

    [Test]
    public void CartLineOptions_RoundTrip_InGroupOrder()
    {
        var s = Pick(Pick(ItemSelectionRules.Defaults(Latte), "latte-milk", "latte-milk-oat"), "latte-size", "latte-size-large");
        var options = ItemSelectionRules.ToCartLineOptions(Latte, s);
        options.Select(o => o.OptionId).Should().Equal("latte-size-large", "latte-milk-oat");
        options.Sum(o => o.PriceDelta.Amount).Should().Be(1.35m);
        ItemSelectionRules.Sanitize(Latte, ItemSelectionRules.FromCartLineOptions(options)).Should().Equal(s);
    }

    [Test]
    public void Sanitize_DropsUnknownOptions()
    {
        ItemSelectionRules.Sanitize(Latte, [new OptionSelection("latte-milk", "latte-milk-soy"), new OptionSelection("gone", "x")]).Should().BeEmpty();
    }

    [TestCase(0, 1, false)]
    [TestCase(1, 1, false)]
    [TestCase(24, 24, false)]
    [TestCase(25, 24, true)]
    public void US_MENU_03_S5_ClampQuantity_KeepsOneTo24(int input, int expected, bool limited)
    {
        ItemSelectionRules.ClampQuantity(input).Should().Be((expected, limited));
        ItemSelectionRules.CanAdd(Item("a", "pastries", 4.75m), [], input).Should().Be(input is >= 1 and <= 24);
    }
}
