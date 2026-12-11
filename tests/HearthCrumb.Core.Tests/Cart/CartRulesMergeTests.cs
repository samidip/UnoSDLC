using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Carts.CartTestData;

namespace HearthCrumb.Core.Tests.Carts;

/// <summary>US-CART-03 S3: Guest → Member merge on sign-in (CART-FR-009). Task T043.</summary>
public class CartRulesMergeTests
{
    private static Models.Cart Member(params CartLine[] lines) =>
        Cart(lines) with { CartId = "server-maya", Owner = new MemberOwner("maya"), UpdatedAt = Now.AddDays(-1) };

    [Test]
    public void US_CART_03_S3_IdenticalLinesCombineAndOthersAreAdded()
    {
        var guest = Shared() with { UpdatedAt = Now };
        var member = Member(Latte(1), Line("almond-croissant", 1, 4.75m));

        var result = CartRules.Merge(guest, member, CartLimits.Default, Now);

        result.CombinedLines.Should().Be(2);
        result.AddedLines.Should().Be(1);
        result.Cart.Owner.Should().Be(new MemberOwner("maya"));
        result.Cart.Lines.Select(l => (l.MenuItemId, l.Quantity)).Should().Equal(("latte", 3), ("almond-croissant", 3), ("sourdough-loaf", 1));
        result.ToNotice(Now).Kind.Should().Be(CartNoticeKind.Merged);
        result.ToNotice(Now).Args.Should().Equal("2", "1", "", "");
    }

    [Test]
    public void US_CART_03_S3_CombinedQuantityCappedAt24()
    {
        var result = CartRules.Merge(Cart(Latte(10)), Member(Latte(20)), CartLimits.Default, Now);

        result.Cart.Lines.Should().ContainSingle().Which.Quantity.Should().Be(24);
        result.CappedItemNames.Should().Equal("Latte");
    }

    [Test]
    public void US_CART_03_S3_TotalCappedAt100DroppingNewestOverflow()
    {
        var member = Member(Line("a", 24, 1m), Line("b", 24, 1m), Line("c", 24, 1m), Line("d", 20, 1m));
        var newest = Line("e", 12, 1m) with { UpdatedAt = Now };
        var guest = Cart(newest);

        var result = CartRules.Merge(guest, member, CartLimits.Default, Now);

        result.Cart.ItemCount.Should().Be(100);
        result.Cart.Lines.Single(l => l.MenuItemId == "e").Quantity.Should().Be(8);
        result.CappedItemNames.Should().Contain("e");

        var tooMuch = CartRules.Merge(Cart(Line("f", 8, 1m) with { UpdatedAt = Now }), member with { Lines = member.Lines.Add(Line("g", 8, 1m)) }, CartLimits.Default, Now);
        tooMuch.DroppedItemNames.Should().Equal("f");
        tooMuch.Cart.ItemCount.Should().Be(100);
    }

    [Test]
    public void US_CART_03_S3_NewestCartStoreWins()
    {
        var guest = Shared() with { StoreId = "pike-place", UpdatedAt = Now };
        CartRules.Merge(guest, Member(Latte(1)), CartLimits.Default, Now).Cart.StoreId.Should().Be("pike-place");
        CartRules.Merge(guest with { UpdatedAt = Now.AddDays(-2) }, Member(Latte(1)), CartLimits.Default, Now).Cart.StoreId.Should().Be("elm-street");
    }

    [Test]
    public void EmptyGuestCartChangesNothing()
    {
        var result = CartRules.Merge(Cart(), Member(Latte(1)), CartLimits.Default, Now);
        result.HasChanges.Should().BeFalse();
        result.Cart.Lines.Should().ContainSingle();
    }
}
