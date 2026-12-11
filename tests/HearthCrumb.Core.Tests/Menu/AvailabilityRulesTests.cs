using HearthCrumb.Models;
using HearthCrumb.Rules;
using static HearthCrumb.Core.Tests.Menu.MenuTestData;

namespace HearthCrumb.Core.Tests.Menu;

/// <summary>Availability shown on cards (US-MENU-01) and add gating on ItemDetail (US-MENU-02). MENU-FR-009..012.</summary>
public class AvailabilityRulesTests
{
    [Test]
    public void MissingRow_IsAvailable()
    {
        AvailabilityRules.Effective(null, Now).Should().Be(Availability.Available);
        AvailabilityRules.EvaluateAdd(null, null, Now).Should().BeOfType<AddDecision.Allowed>();
    }

    [Test]
    public void AvailableFrom_BecomesAvailable_OnceTheTimeHasPassed()
    {
        var row = Row("sourdough-loaf", Availability.AvailableFrom, Now.AddMinutes(90));
        AvailabilityRules.Effective(row, Now).Should().Be(Availability.AvailableFrom);
        AvailabilityRules.Effective(row, Now.AddMinutes(90)).Should().Be(Availability.Available);
    }

    [Test]
    public void NotOffered_IsHidden_OthersVisible()
    {
        AvailabilityRules.IsVisible(Row("pistachio-macaron", Availability.NotOffered), Now).Should().BeFalse();
        AvailabilityRules.IsVisible(Row("butter-croissant", Availability.SoldOut), Now).Should().BeTrue();
    }

    [Test]
    public void US_MENU_02_AddDecision_PerStatus()
    {
        var eleven = Now.AddMinutes(90);
        AvailabilityRules.EvaluateAdd(Row("a", Availability.LowStock), null, Now).Should().BeOfType<AddDecision.Allowed>();
        AvailabilityRules.EvaluateAdd(Row("a", Availability.SoldOut), null, Now).Should().BeOfType<AddDecision.SoldOut>();
        AvailabilityRules.EvaluateAdd(Row("a", Availability.NotOffered), null, Now).Should().BeOfType<AddDecision.NotOffered>();
        AvailabilityRules.EvaluateAdd(Row("a", Availability.AvailableFrom, eleven), null, Now)
            .Should().Be(new AddDecision.RequiresScheduledPickup(eleven));
        AvailabilityRules.EvaluateAdd(Row("a", Availability.AvailableFrom, eleven), eleven.AddMinutes(15), Now).Should().BeOfType<AddDecision.Allowed>();
    }

    [Test]
    public void SuggestAlternative_PicksAnOrderableItemInTheSameCategory_SharingMostTags()
    {
        var menu = Sample();
        var croissant = menu.MenuItems.Single(i => i.Id == "butter-croissant");
        var availability = ByItem(Row("butter-croissant", Availability.SoldOut));

        AvailabilityRules.SuggestAlternative(croissant, menu, availability)!.Id.Should().Be("pain-au-chocolat");

        var allGone = ByItem(Row("almond-croissant", Availability.SoldOut), Row("pain-au-chocolat", Availability.AvailableFrom, Now.AddHours(1)));
        AvailabilityRules.SuggestAlternative(croissant, menu, allGone).Should().BeNull();
    }
}

/// <summary>US-MENU-04 (task T055). MENU-FR-009..012.</summary>
public class AvailabilityRulesUs04Tests
{
    [Test]
    public void US_MENU_04_S1_EffectiveStatusPerItem()
    {
        AvailabilityRules.Effective(Row("a", Availability.LowStock), Now).Should().Be(Availability.LowStock);
        AvailabilityRules.Effective(Row("a", Availability.SoldOut), Now).Should().Be(Availability.SoldOut);
        AvailabilityRules.Effective(Row("a", Availability.AvailableFrom, Now.AddMinutes(90)), Now).Should().Be(Availability.AvailableFrom);
        AvailabilityRules.Effective(null, Now).Should().Be(Availability.Available);
    }

    [Test]
    public void US_MENU_04_S2_SoldOut_BlockedWithSameCategoryAlternative()
    {
        var menu = Sample();
        var croissant = menu.MenuItems.Single(i => i.Id == "butter-croissant");
        var rows = ByItem(Row("butter-croissant", Availability.SoldOut));
        AvailabilityRules.EvaluateAdd(rows["butter-croissant"], null, Now).Should().BeOfType<AddDecision.SoldOut>();
        AvailabilityRules.SuggestAlternative(croissant, menu, rows)!.CategoryId.Should().Be("pastries");
    }

    [Test]
    public void US_MENU_04_S3_AvailableFrom_AsapBeforeTime_RequiresScheduledPickup()
    {
        var eleven = Now.AddMinutes(90);
        AvailabilityRules.EvaluateAdd(Row("sourdough-loaf", Availability.AvailableFrom, eleven), null, Now)
            .Should().Be(new AddDecision.RequiresScheduledPickup(eleven));
    }

    [Test]
    public void US_MENU_04_S4_NotOffered_Hidden()
    {
        AvailabilityRules.IsVisible(Row("pistachio-macaron", Availability.NotOffered), Now).Should().BeFalse();
    }

    [Test]
    public void US_MENU_04_S5_RefreshWithin60Seconds()
    {
        AvailabilityRules.RefreshInterval.Should().BeLessThanOrEqualTo(TimeSpan.FromSeconds(60));
        AvailabilityRules.RefreshInterval.Should().BeLessThanOrEqualTo(AvailabilityRules.MaxStaleness);
    }
}
