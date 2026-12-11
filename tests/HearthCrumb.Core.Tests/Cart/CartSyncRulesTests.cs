using System.Collections.Immutable;
using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Carts.CartTestData;

namespace HearthCrumb.Core.Tests.Carts;

/// <summary>US-CART-03 S2: per-line last-write-wins reconciliation (CART-FR-008). Task T045.</summary>
public class CartSyncRulesTests
{
    private static Models.Cart Server(Models.Cart local, params CartLine[] lines) =>
        local with { CartId = "server-maya", Owner = new MemberOwner("maya"), Lines = lines.ToImmutableList(), UpdatedAt = Now.AddMinutes(5), ETag = "v2" };

    private static PendingCartOperation Op(CartOperationKind kind, CartLine line, DateTimeOffset baseAt) =>
        new(Guid.NewGuid(), kind, line.LineId, kind == CartOperationKind.RemoveLine ? null : line, baseAt);

    [Test]
    public void US_CART_03_S2_RemoteChangeIsApplied()
    {
        var local = Shared();
        var remoteLatte = local.Lines[0] with { Quantity = 5, UpdatedAt = Now.AddMinutes(5) };
        var cinnamon = Line("cinnamon-roll", 2, 4.25m) with { UpdatedAt = Now.AddMinutes(5) };

        var (cart, conflicted) = CartSyncRules.Reconcile(local, Server(local, remoteLatte, local.Lines[1], local.Lines[2], cinnamon), []);

        conflicted.Should().BeFalse();
        cart.CartId.Should().Be("cart-1", "the device keeps its id so observers follow");
        cart.ETag.Should().Be("v2");
        cart.Lines.Select(l => (l.MenuItemId, l.Quantity)).Should().Equal(("latte", 5), ("almond-croissant", 2), ("sourdough-loaf", 1), ("cinnamon-roll", 2));
    }

    [Test]
    public void NewerLocalLineWins()
    {
        var local = Shared();
        var mine = local.Lines[0] with { Quantity = 4, UpdatedAt = Now.AddMinutes(10) };
        local = local with { Lines = local.Lines.SetItem(0, mine) };
        var remote = mine with { Quantity = 1, UpdatedAt = Now.AddMinutes(5) };

        var (cart, conflicted) = CartSyncRules.Reconcile(local, Server(local, remote, local.Lines[1], local.Lines[2]), []);

        cart.Lines[0].Quantity.Should().Be(4);
        conflicted.Should().BeFalse();
    }

    [Test]
    public void ConflictOnlyWhenAPendingLocalEditIsOverridden()
    {
        var local = Shared();
        var mine = local.Lines[0] with { Quantity = 4, UpdatedAt = Now.AddMinutes(1) };
        local = local with { Lines = local.Lines.SetItem(0, mine) };
        var remote = mine with { Quantity = 7, UpdatedAt = Now.AddMinutes(5) };
        var server = Server(local, remote, local.Lines[1], local.Lines[2]);

        CartSyncRules.Reconcile(local, server, [Op(CartOperationKind.UpdateLine, mine, Now)]).Conflicted.Should().BeTrue();
        CartSyncRules.Reconcile(local, server, []).Conflicted.Should().BeFalse();
        CartSyncRules.Reconcile(local, server, []).Cart.Lines[0].Quantity.Should().Be(7);
    }

    [Test]
    public void RemoteDeleteWinsOverOlderPendingEditAndUnsentAddsAreKept()
    {
        var local = Shared();
        var edited = local.Lines[1] with { Quantity = 3, UpdatedAt = Now.AddMinutes(1) };
        var added = Line("cinnamon-roll", 1, 4.25m) with { UpdatedAt = Now.AddMinutes(2) };
        local = local with { Lines = local.Lines.SetItem(1, edited).Add(added) };
        var server = Server(local, local.Lines[0], local.Lines[2]); // almond removed on the other device at +5 min

        var (cart, conflicted) = CartSyncRules.Reconcile(local, server,
            [Op(CartOperationKind.UpdateLine, edited, Now), Op(CartOperationKind.AddLine, added, Now)]);

        cart.Lines.Select(l => l.MenuItemId).Should().Equal("latte", "sourdough-loaf", "cinnamon-roll");
        conflicted.Should().BeTrue();
    }

    [Test]
    public void LinesRemovedElsewhereWithoutPendingOpsGo()
    {
        var local = Shared();
        var (cart, conflicted) = CartSyncRules.Reconcile(local, Server(local, local.Lines[0]), []);
        cart.Lines.Should().ContainSingle();
        conflicted.Should().BeFalse();
    }

    [Test]
    public void PendingRemovalStaysRemoved()
    {
        var local = Shared();
        var gone = local.Lines[2];
        local = local with { Lines = local.Lines.RemoveAt(2) };
        var server = Server(local, local.Lines[0], local.Lines[1], gone);

        CartSyncRules.Reconcile(local, server, [Op(CartOperationKind.RemoveLine, gone, gone.UpdatedAt)]).Cart.Lines.Should().HaveCount(2);
    }
}
