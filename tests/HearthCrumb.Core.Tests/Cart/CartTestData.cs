using System.Collections.Immutable;
using HearthCrumb.Models;

namespace HearthCrumb.Core.Tests.Carts;

/// <summary>Shared Cart fixtures (shared scenario: Elm Street, tax 0.1025). US-CART-02, US-CART-03, US-CART-04.</summary>
internal static class CartTestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 7, 8, 0, 0, TimeSpan.FromHours(-8));

    public static readonly CartLineOption Large = new("latte-size", "latte-size-large", "Large", Money.Usd(0.75m));
    public static readonly CartLineOption Small = new("latte-size", "latte-size-small", "Small", Money.Zero);
    public static readonly CartLineOption Oat = new("latte-milk", "latte-milk-oat", "Oat", Money.Usd(0.60m));
    public static readonly CartLineOption Whole = new("latte-milk", "latte-milk-whole", "Whole", Money.Zero);

    public static CartLine Line(string id, int quantity, decimal price, params CartLineOption[] options) =>
        new(Guid.NewGuid(), id, Name(id), null, options.ToImmutableList(), quantity, Money.Usd(price), null, null,
            CartLineValidation.Valid, null, null, Now.AddHours(-1));

    public static CartLine Latte(int quantity = 2) => Line("latte", quantity, 5.60m, Large, Oat);

    public static Models.Cart Cart(params CartLine[] lines) =>
        new("cart-1", new GuestOwner("device-1"), "elm-street", lines.ToImmutableList(), null,
            ImmutableList<CartNotice>.Empty, ImmutableList<Guid>.Empty, Now.AddHours(-1));

    /// <summary>Latte ×2, Almond croissant ×2, Sourdough loaf ×1 (the shared scenario).</summary>
    public static Models.Cart Shared() => Cart(Latte(), Line("almond-croissant", 2, 4.75m), Line("sourdough-loaf", 1, 9.00m));

    public static string Name(string id) => id switch
    {
        "latte" => "Latte",
        "almond-croissant" => "Almond croissant",
        "butter-croissant" => "Butter croissant",
        "sourdough-loaf" => "Sourdough loaf",
        "cinnamon-roll" => "Cinnamon roll",
        _ => id,
    };

    public static MenuItem Item(string id, string category, decimal price, params OptionGroup[] groups) =>
        new(id, category, Name(id), "", "", ImmutableList<string>.Empty, Money.Usd(price), ImmutableList.Create("flour"),
            ImmutableHashSet<Allergen>.Empty, ImmutableHashSet<Allergen>.Empty, ImmutableHashSet<DietaryTag>.Empty, 100,
            groups.ToImmutableList(), 0);

    public static MenuItem LatteItem(bool oatAvailable = true) => Item("latte", "drinks", 4.25m,
        new OptionGroup("latte-size", "Size", true, 1, 1, ImmutableList.Create(
            new Option("latte-size-small", "Small", Money.Zero, true), new Option("latte-size-large", "Large", Money.Usd(0.75m)))),
        new OptionGroup("latte-milk", "Milk", true, 1, 1, ImmutableList.Create(
            new Option("latte-milk-whole", "Whole", Money.Zero), new Option("latte-milk-oat", "Oat", Money.Usd(0.60m), IsAvailable: oatAvailable))));

    /// <summary>The Elm Street menu items the shared Cart uses, plus Butter croissant and Cinnamon roll (pastries).</summary>
    public static Dictionary<string, MenuItem> MenuItems(bool oatAvailable = true) => new[]
    {
        LatteItem(oatAvailable),
        Item("almond-croissant", "pastries", 4.75m),
        Item("butter-croissant", "pastries", 3.75m),
        Item("cinnamon-roll", "pastries", 4.25m),
        Item("sourdough-loaf", "breads", 9.00m),
    }.ToDictionary(i => i.Id);

    public static StoreAvailability Row(string id, Availability status, DateTimeOffset? from = null) =>
        new(id, "elm-street", status, from, Now);
}
