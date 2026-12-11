using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Stores.TestStores;

namespace HearthCrumb.Core.Tests.Stores;

/// <summary>US-STORE-02: choose my Pickup Store (STORE-FR-006, STORE-FR-007).</summary>
public class StoreSelectionRulesTests
{
    [Test]
    public void US_STORE_02_S1_FirstSelectionIsAllowedWithoutWarning() =>
        StoreSelectionRules.Check(Make("pike-place"), null, cartLineCount: 2).Should().Be(StoreSelectionCheck.Allowed);

    [Test]
    public void US_STORE_02_S1_SwitchWithEmptyCartIsAllowed() =>
        StoreSelectionRules.Check(Make("pike-place"), "elm-street", cartLineCount: 0).Should().Be(StoreSelectionCheck.Allowed);

    [Test]
    public void US_STORE_02_S1_SameStoreIsAlreadySelected() =>
        StoreSelectionRules.Check(Make("elm-street"), "elm-street", cartLineCount: 2).Should().Be(StoreSelectionCheck.AlreadySelected);

    [Test]
    public void US_STORE_02_S3_SwitchWithNonEmptyCartRequiresWarning() =>
        StoreSelectionRules.Check(Make("pike-place"), "elm-street", cartLineCount: 2).Should().Be(StoreSelectionCheck.RequiresSwitchWarning);

    [Test]
    public void US_STORE_02_S4_NotAcceptingStoreIsBlockedWithItsReason()
    {
        var store = Make("queen-anne", accepting: false, reason: "Oven maintenance: back tomorrow");
        var check = StoreSelectionRules.Check(store, "elm-street", cartLineCount: 0);
        check.Should().Be(StoreSelectionCheck.NotAcceptingOrders);
        StoreSelectionRules.IsBlocked(check).Should().BeTrue();
        store.NotAcceptingOrdersReason.Should().Be("Oven maintenance: back tomorrow");
    }

    [Test]
    public void US_STORE_02_S4_InactiveStoreIsBlocked()
    {
        var check = StoreSelectionRules.Check(Make("gone", active: false), null, 0);
        check.Should().Be(StoreSelectionCheck.Inactive);
        StoreSelectionRules.IsBlocked(check).Should().BeTrue();
    }
}
