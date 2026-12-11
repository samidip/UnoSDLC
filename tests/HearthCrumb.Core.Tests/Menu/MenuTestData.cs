using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Core.Tests.Menu;

/// <summary>Small hand-built menu for rule tests (mirrors the seed fixtures).</summary>
internal static class MenuTestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 7, 9, 30, 0, TimeSpan.FromHours(-8));
    public static readonly DateOnly Today = DateOnly.FromDateTime(Now.DateTime);

    public static MenuItem Item(string id, string category, decimal price, int sort = 0,
        Allergen[]? allergens = null, Allergen[]? mayContain = null, DietaryTag[]? tags = null, OptionGroup[]? groups = null) =>
        new(id, category, id, $"{id} short", $"{id} long", ImmutableList<string>.Empty, Money.Usd(price),
            ImmutableList.Create("flour"), (allergens ?? []).ToImmutableHashSet(), (mayContain ?? []).ToImmutableHashSet(),
            (tags ?? []).ToImmutableHashSet(), 100, (groups ?? []).ToImmutableList(), sort);

    public static OptionGroup Group(string id, int min, int max, params Option[] options) =>
        new(id, id, min >= 1, min, max, options.ToImmutableList());

    public static Option Opt(string id, decimal delta, bool isDefault = false) => new(id, id, Money.Usd(delta), isDefault);

    public static readonly OptionGroup[] LatteGroups =
    [
        Group("latte-size", 1, 1, Opt("latte-size-small", 0, true), Opt("latte-size-large", 0.75m)),
        Group("latte-milk", 1, 1, Opt("latte-milk-whole", 0), Opt("latte-milk-oat", 0.60m), Opt("latte-milk-almond", 0.60m)),
        Group("latte-addons", 0, 3, Opt("latte-addon-shot", 1.00m), Opt("latte-addon-vanilla", 0.50m)),
    ];

    public static StoreMenu BuildMenu(params MenuItem[] items) => new(
        "elm-street",
        ImmutableList.Create(
            new Category("seasonal", "Seasonal", 6, null, new DateOnly(2026, 11, 20), new DateOnly(2027, 1, 6)),
            new Category("breads", "Breads", 0),
            new Category("drinks", "Drinks", 5),
            new Category("pastries", "Pastries", 1),
            new Category("savory", "Savory", 4)),
        items.ToImmutableList(),
        Now);

    public static StoreMenu Sample() => BuildMenu(
        Item("sourdough-loaf", "breads", 9.00m, 0, [Allergen.Wheat], tags: [DietaryTag.Vegan]),
        Item("baguette", "breads", 4.50m, 1, [Allergen.Wheat], tags: [DietaryTag.Vegan]),
        Item("butter-croissant", "pastries", 3.75m, 0, [Allergen.Milk, Allergen.Eggs, Allergen.Wheat], tags: [DietaryTag.Vegetarian, DietaryTag.NutFree]),
        Item("almond-croissant", "pastries", 4.75m, 1, [Allergen.Milk, Allergen.Eggs, Allergen.Wheat, Allergen.TreeNuts], tags: [DietaryTag.Vegetarian]),
        Item("pain-au-chocolat", "pastries", 4.25m, 2, [Allergen.Milk, Allergen.Eggs, Allergen.Wheat], tags: [DietaryTag.Vegetarian, DietaryTag.NutFree]),
        Item("pistachio-macaron", "savory", 2.50m, 0, [Allergen.Eggs, Allergen.TreeNuts]),
        Item("latte", "drinks", 4.25m, 0, [Allergen.Milk], [Allergen.TreeNuts], [DietaryTag.Vegetarian], LatteGroups),
        Item("gingerbread-cookie", "seasonal", 3.25m, 0, [Allergen.Wheat]));

    public static StoreAvailability Row(string item, Availability status, DateTimeOffset? from = null) =>
        new(item, "elm-street", status, from, Now);

    public static IReadOnlyDictionary<string, StoreAvailability> ByItem(params StoreAvailability[] rows) =>
        rows.ToDictionary(r => r.MenuItemId);
}
