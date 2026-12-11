using System.Globalization;
using HearthCrumb.Data.Mock;
using HearthCrumb.Models;
using HearthCrumb.Rules;

namespace HearthCrumb.Data.Tests.Order;

/// <summary>
/// PCR-01: the mock snapshots the seeded store's zone onto the quote and the Order, so every order time reads on the
/// store's clock without its Store. US-ORDER-01 S5, US-ORDER-02 S1. STORE-FR-004, SC-STORE-004.
/// </summary>
public class StoreTimeZoneSnapshotTests : OrderFixture
{
    private static readonly DateTimeOffset SeattleQuarterTo8 = new(2026, 12, 7, 7, 45, 0, TimeSpan.FromHours(-8));

    [Test]
    public async Task US_ORDER_02_S1_QuoteAndOrderCarryTheStoreTimeZone()
    {
        Control.SetNow(SeattleQuarterTo8);
        var quote = await QuoteAsync();
        quote.StoreTimeZoneId.Should().Be("America/Los_Angeles");

        var result = await Checkout.SubmitAsync(await SubmissionAsync(quote), Guid.NewGuid(), default);

        result.Order!.StoreTimeZoneId.Should().Be("America/Los_Angeles");
        StoreTime.ToStoreLocal(result.Order.EstimatedReadyAt, result.Order.StoreTimeZoneId)
            .ToString("h:mm tt", CultureInfo.InvariantCulture).Should().Be("8:00 AM");
    }

    [TestCase("active-order")]
    [TestCase("order-ready")]
    public async Task US_ORDER_02_S1_ScenarioOrderCarriesTheStoreTimeZone(string scenario)
    {
        await Control.ApplyScenarioAsync(scenario);
        var order = await Orders.GetOrderAsync(MockOrderBackOffice.ActiveOrderId, default);
        order.StoreTimeZoneId.Should().Be("America/Los_Angeles");
    }
}
