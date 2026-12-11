using System.Collections.Immutable;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Menu.MenuTestData;

namespace HearthCrumb.Core.Tests.Menu;

/// <summary>US-MENU-01: categories in bakery order, items per category, catalog validation. MENU-FR-001, MENU-FR-002, MENU-FR-009.</summary>
public class MenuCatalogRulesTests
{
    [Test]
    public void US_MENU_01_S1_CategoriesInBakeryOrder_FirstIsBreads()
    {
        var categories = MenuCatalogRules.VisibleCategories(Sample(), null, Today);

        categories.Select(c => c.Id).Should().Equal("breads", "pastries", "savory", "drinks", "seasonal");
        categories[0].Id.Should().Be("breads", "the first category is selected on load");
    }

    [Test]
    public void US_MENU_01_S2_SelectingACategory_ListsItsItemsInOrder()
    {
        MenuCatalogRules.ItemsInCategory(Sample(), "pastries", null).Select(i => i.Id)
            .Should().Equal("butter-croissant", "almond-croissant", "pain-au-chocolat");
    }

    [Test]
    public void US_MENU_01_S4_WithoutPickupStore_NoItemsAreHidden()
    {
        // No availability (catalog): nothing is filtered by store.
        MenuCatalogRules.ItemsInCategory(Sample(), "savory", null).Select(i => i.Id).Should().Equal("pistachio-macaron");
    }

    [Test]
    public void NotOfferedItems_AreHidden_AndAnEmptiedCategoryDisappears()
    {
        var availability = ByItem(Row("pistachio-macaron", Availability.NotOffered));

        MenuCatalogRules.ItemsInCategory(Sample(), "savory", availability).Should().BeEmpty();
        MenuCatalogRules.VisibleCategories(Sample(), availability, Today).Select(c => c.Id).Should().NotContain("savory");
    }

    [Test]
    public void SoldOutAndAvailableFromItems_StayVisible()
    {
        var availability = ByItem(Row("butter-croissant", Availability.SoldOut), Row("sourdough-loaf", Availability.AvailableFrom, Now.AddHours(2)));

        MenuCatalogRules.ItemsInCategory(Sample(), "pastries", availability).Should().HaveCount(3);
        MenuCatalogRules.ItemsInCategory(Sample(), "breads", availability).Should().HaveCount(2);
    }

    [TestCase(2026, 11, 19, false)]
    [TestCase(2026, 11, 20, true)]
    [TestCase(2027, 1, 6, true)]
    [TestCase(2027, 1, 7, false)]
    public void Seasonal_IsShownOnlyInsideItsWindow(int y, int m, int d, bool shown)
    {
        MenuCatalogRules.VisibleCategories(Sample(), null, new DateOnly(y, m, d)).Any(c => c.Id == "seasonal").Should().Be(shown);
    }

    [Test]
    public void Validate_AcceptsAConsistentMenu()
    {
        MenuCatalogRules.Validate(Sample()).Should().BeEmpty();
    }

    [Test]
    public void Validate_ReportsTagAllergenAndOptionGroupContradictions()
    {
        var menu = BuildMenu(
            Item("bad-gf", "breads", 1m, allergens: [Allergen.Wheat], tags: [DietaryTag.GlutenFree]),
            Item("bad-nut", "breads", 1m, mayContain: [Allergen.Peanuts], tags: [DietaryTag.NutFree]),
            Item("bad-overlap", "breads", 1m, allergens: [Allergen.Milk], mayContain: [Allergen.Milk]),
            Item("bad-group", "breads", 1m, groups: [new OptionGroup("g", "g", false, 1, 1, [Opt("o", 0)])]),
            Item("bad-category", "nope", 1m));

        var errors = MenuCatalogRules.Validate(menu);

        errors.Should().Contain(e => e.StartsWith("item bad-gf:"));
        errors.Should().Contain(e => e.StartsWith("item bad-nut:"));
        errors.Should().Contain(e => e.StartsWith("item bad-overlap:"));
        errors.Should().Contain(e => e.StartsWith("item bad-group:"));
        errors.Should().Contain(e => e.StartsWith("item bad-category:"));
    }
}

/// <summary>US-MENU-01 S1 category choice across Pickup Store changes (I1 open item O-2, I2 integration blank-menu bug).</summary>
public class MenuCategorySelectionTests
{
    private static readonly IImmutableList<Category> All = ImmutableList.Create(
        new Category("breads", "Breads", 0), new Category("pastries", "Pastries", 1), new Category("drinks", "Drinks", 5));

    private static readonly IImmutableList<Category> NoDrinks = ImmutableList.Create(
        new Category("breads", "Breads", 0), new Category("pastries", "Pastries", 1));

    [Test]
    public void US_MENU_01_S1_StoreChange_KeepsTheChosenCategory_WhenTheNewStoreHasIt()
    {
        MenuCatalogRules.ResolveCategory(All, "drinks")!.Id.Should().Be("drinks");
    }

    [Test]
    public void US_MENU_01_S1_StoreChange_FallsBackToFirst_AndKeepsTheChoiceForLater()
    {
        var shown = MenuCatalogRules.ResolveCategory(NoDrinks, "drinks")!;
        shown.Id.Should().Be("breads");
        // The selectors then display Breads: that echo must not replace the customer's choice.
        MenuCatalogRules.ClassifySelectorWrite("breads", shown.Id, "drinks").Should().Be(MenuCatalogRules.SelectorWrite.Ignore);
        MenuCatalogRules.ResolveCategory(All, "drinks")!.Id.Should().Be("drinks");
    }

    [Test]
    public void US_MENU_01_S1_NoChoiceYet_ShowsFirst_AndNoCategories_ShowsNone()
    {
        MenuCatalogRules.ResolveCategory(All, null)!.Id.Should().Be("breads");
        MenuCatalogRules.ResolveCategory(ImmutableList<Category>.Empty, "drinks").Should().BeNull();
    }

    [Test]
    public void SelectorClearingItsSelection_DuringARefresh_IsRestored_NotSaved()
    {
        MenuCatalogRules.ClassifySelectorWrite(null, "drinks", "drinks").Should().Be(MenuCatalogRules.SelectorWrite.Restore);
        MenuCatalogRules.ClassifySelectorWrite(null, null, "drinks").Should().Be(MenuCatalogRules.SelectorWrite.Ignore, "nothing to restore when the store has no categories");
    }

    [Test]
    public void SelectorWrites_EchoesAreIgnored_ChoicesAreSaved()
    {
        MenuCatalogRules.ClassifySelectorWrite("drinks", "drinks", "drinks").Should().Be(MenuCatalogRules.SelectorWrite.Ignore);
        MenuCatalogRules.ClassifySelectorWrite("pastries", "drinks", "drinks").Should().Be(MenuCatalogRules.SelectorWrite.Choose);
    }

    [Test]
    public void SameCategories_ByValueAndOrder()
    {
        var copy = ImmutableList.Create(new Category("breads", "Breads", 0), new Category("pastries", "Pastries", 1), new Category("drinks", "Drinks", 5));
        MenuCatalogRules.SameCategories(All, copy).Should().BeTrue("a store switch with the same categories must not rebuild the chips");
        MenuCatalogRules.SameCategories(All, NoDrinks).Should().BeFalse();
        MenuCatalogRules.SameCategories(All, copy.Reverse().ToImmutableList()).Should().BeFalse();
    }
}
