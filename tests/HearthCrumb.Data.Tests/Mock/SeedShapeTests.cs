using System.Collections.Immutable;
using HearthCrumb.Data.Mock.Seed;
using HearthCrumb.Models;

namespace HearthCrumb.Data.Tests.Mock;

/// <summary>
/// CR-05 / visual-QA RC-5: every seed file deserializes directly into the Core records, and they all describe the
/// one shared scenario (Elm Street Pickup Store, tax 0.1025, mockup prices).
/// </summary>
public class SeedShapeTests
{
    private static readonly DateOnly ChristmasEve = new(2026, 12, 24);
    private static readonly DateOnly ChristmasDay = new(2026, 12, 25);

    [Test]
    public void Stores_Load_AsCoreStores_WithTheSharedScenario()
    {
        var stores = SeedLoader.Load<IImmutableList<Store>>("stores.json");
        var scenario = SeedLoader.Load<System.Text.Json.JsonElement>("scenario.json");

        stores.Should().HaveCount(12);
        stores.Select(s => s.Id).Should().OnlyHaveUniqueItems();
        stores.Should().OnlyContain(s => s.WeeklyHours.Count == 7 && s.TimeZoneId == "America/Los_Angeles");

        var elm = stores.Single(s => s.Id == scenario.GetProperty("pickupStoreId").GetString());
        elm.Name.Should().Be("Elm Street");
        elm.Address.City.Should().Be("Seattle");
        elm.Address.PostalCode.Should().Be("98101");
        elm.TaxRate.Should().Be(scenario.GetProperty("taxRate").GetDecimal()).And.Be(0.1025m);
        elm.IsAcceptingOrders.Should().BeTrue();
        elm.IsActive.Should().BeTrue();
        elm.Amenities.Should().HaveFlag(StoreAmenity.AccessibleEntrance);
        elm.WeeklyHours.Should().OnlyContain(h => h.Opens == new TimeOnly(7, 0) && h.Closes == new TimeOnly(19, 0));
        elm.SpecialHours.Should().ContainSingle(h => h.Date == ChristmasEve)
            .Which.Should().BeEquivalentTo(new SpecialHours(ChristmasEve, false, new TimeOnly(7, 0), new TimeOnly(14, 0), "Christmas Eve"));
        elm.SpecialHours.Should().ContainSingle(h => h.Date == ChristmasDay).Which.IsClosed.Should().BeTrue();

        var queenAnne = stores.Single(s => s.Id == "queen-anne");
        queenAnne.IsAcceptingOrders.Should().BeFalse();
        queenAnne.NotAcceptingOrdersReason.Should().Be("Oven maintenance: back tomorrow");

        stores.Single(s => s.Id == "capitol-hill").WeeklyHours.Single(h => h.Day == DayOfWeek.Friday).Closes.Should().Be(new TimeOnly(1, 0));
        stores.Single(s => s.Id == "ballard").WeeklyHours.Single(h => h.Day == DayOfWeek.Sunday).Opens.Should().BeNull();
        stores.Single(s => s.Id == "fremont").SpecialHours.Count(h => h.Reason == "Renovation").Should().Be(3);
    }

    [Test]
    public void Places_Load_AsGeoPoints()
    {
        var places = SeedLoader.Load<IReadOnlyDictionary<string, GeoPoint>>("places.json");

        places.Keys.Should().Contain(["98101", "98103", "98004", "98033", "98402", "Seattle", "Bellevue", "Kirkland", "Tacoma", "99201"]);
    }

    [Test]
    public void Menu_Loads_AsCoreStoreMenu_WithMockupPrices()
    {
        var menu = SeedLoader.Load<StoreMenu>("menu.json");

        menu.StoreId.Should().BeNull();
        menu.Categories.Select(c => c.Id).Should().Equal("breads", "pastries", "cakes-tarts", "cookies-bars", "savory", "drinks", "seasonal");
        menu.MenuItems.Should().HaveCount(61);
        menu.MenuItems.Select(i => i.Id).Should().OnlyHaveUniqueItems();
        menu.MenuItems.GroupBy(i => i.CategoryId).ToDictionary(g => g.Key, g => g.Count()).Should().BeEquivalentTo(new Dictionary<string, int>
        {
            ["breads"] = 9, ["pastries"] = 10, ["cakes-tarts"] = 8, ["cookies-bars"] = 9, ["savory"] = 8, ["drinks"] = 12, ["seasonal"] = 5,
        });

        Price(menu, "almond-croissant").Should().Be(4.75m);
        Price(menu, "cinnamon-roll").Should().Be(4.25m);
        Price(menu, "sourdough-loaf").Should().Be(9.00m);
        Price(menu, "butter-croissant").Should().Be(3.75m);
        Price(menu, "latte").Should().Be(4.25m);
        Price(menu, "flourless-chocolate-cake").Should().Be(6.50m);
        Price(menu, "vegan-gf-brownie").Should().Be(3.95m);
        Price(menu, "snickerdoodle").Should().Be(2.75m);

        var seasonal = menu.Categories.Single(c => c.Id == "seasonal");
        seasonal.ActiveFrom.Should().Be(new DateOnly(2026, 11, 20));
        seasonal.ActiveUntil.Should().Be(new DateOnly(2027, 1, 6));
    }

    [Test]
    public void Menu_Fixtures_HaveTheShapesTheAcceptanceTestsNeed()
    {
        var menu = SeedLoader.Load<StoreMenu>("menu.json");
        MenuItem Item(string id) => menu.MenuItems.Single(i => i.Id == id);

        var latte = Item("latte");
        latte.Allergens.Should().BeEquivalentTo([Allergen.Milk]);
        latte.MayContain.Should().BeEquivalentTo([Allergen.TreeNuts]);
        latte.OptionGroups.Select(g => g.Id).Should().Equal("latte-size", "latte-milk", "latte-addons");
        var milk = latte.OptionGroups.Single(g => g.Id == "latte-milk");
        milk.IsRequired.Should().BeTrue();
        milk.IsSingleSelect.Should().BeTrue();
        milk.Options.Should().NotContain(o => o.IsDefault);
        milk.Options.Single(o => o.Id == "latte-milk-oat").PriceModifier.Should().Be(Money.Usd(0.60m));
        latte.OptionGroups.Single(g => g.Id == "latte-size").Options.Single(o => o.IsDefault).Id.Should().Be("latte-size-small");
        latte.OptionGroups.Single(g => g.Id == "latte-addons").MaxSelections.Should().Be(3);

        Item("butter-croissant").Allergens.Should().BeEquivalentTo([Allergen.Milk, Allergen.Eggs, Allergen.Wheat]);
        Item("flourless-chocolate-cake").DietaryTags.Should().Contain([DietaryTag.GlutenFree, DietaryTag.Vegetarian]);
        Item("vegan-gf-brownie").DietaryTags.Should().BeEquivalentTo([DietaryTag.Vegan, DietaryTag.GlutenFree, DietaryTag.DairyFree]);
        Item("vegan-gf-brownie").MayContain.Should().BeEquivalentTo([Allergen.TreeNuts]);
        Item("sparkling-water").Allergens.Should().BeEmpty();
        Item("sparkling-water").MayContain.Should().BeEmpty();

        menu.MenuItems
            .Where(i => (i.Name + i.Description + string.Join(' ', i.Ingredients)).Contains("cinnamon", StringComparison.OrdinalIgnoreCase))
            .Select(i => i.Id)
            .Should().BeEquivalentTo(["cinnamon-roll", "cinnamon-raisin-bread", "snickerdoodle"]);
    }

    [Test]
    public void Availability_Loads_AsCoreRecords_ForElmStreet()
    {
        var availability = SeedLoader.Load<IImmutableList<StoreAvailability>>("availability.json");
        var menuIds = SeedLoader.Load<StoreMenu>("menu.json").MenuItems.Select(i => i.Id).ToHashSet();
        var storeIds = SeedLoader.Load<IImmutableList<Store>>("stores.json").Select(s => s.Id).ToHashSet();
        StoreAvailability At(string item) => availability.Single(a => a.StoreId == "elm-street" && a.MenuItemId == item);

        availability.Should().OnlyContain(a => menuIds.Contains(a.MenuItemId) && storeIds.Contains(a.StoreId));
        availability.Should().OnlyContain(a => (a.AvailableFrom != null) == (a.Status == Availability.AvailableFrom));

        At("butter-croissant").Status.Should().Be(Availability.SoldOut);
        At("cinnamon-roll").Status.Should().Be(Availability.LowStock);
        At("pistachio-macaron").Status.Should().Be(Availability.NotOffered);
        var sourdough = At("sourdough-loaf");
        sourdough.Status.Should().Be(Availability.AvailableFrom);
        sourdough.AvailableFrom!.Value.TimeOfDay.Should().Be(TimeSpan.FromHours(11));
        availability.Count(a => a.StoreId == "elm-street" && a.Status == Availability.LowStock).Should().Be(2);
    }

    private static decimal Price(StoreMenu menu, string id) => menu.MenuItems.Single(i => i.Id == id).BasePrice.Amount;
}
