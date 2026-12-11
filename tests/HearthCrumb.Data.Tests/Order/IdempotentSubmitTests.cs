using HearthCrumb.Models;
using HearthCrumb.Rules;

namespace HearthCrumb.Data.Tests.Order;

/// <summary>US-ORDER-01 S7: at most one Order and one charge per attempt (NFR-REL-03, ORDER-FR-005, SC-ORDER-002).</summary>
public class IdempotentSubmitTests : OrderFixture
{
    [Test]
    public async Task US_ORDER_01_S7_SameKeyTwiceReturnsTheSameOrderReplayed()
    {
        var submission = await SubmissionAsync();
        var key = Guid.NewGuid();
        var first = await Checkout.SubmitAsync(submission, key, default);
        var second = await Checkout.SubmitAsync(submission, key, default);

        first.Replayed.Should().BeFalse();
        second.Replayed.Should().BeTrue();
        second.Order!.OrderId.Should().Be(first.Order!.OrderId);
        BackOffice.ChargeCount.Should().Be(1);
        BackOffice.Orders.Should().HaveCount(1);
    }

    [Test]
    public async Task US_ORDER_01_S7_ParallelSubmitsWithOneKeyCreateOneOrder()
    {
        var submission = await SubmissionAsync();
        var key = Guid.NewGuid();
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Checkout.SubmitAsync(submission, key, default)));

        results.Select(r => r.Order!.OrderId).Distinct().Should().HaveCount(1);
        BackOffice.ChargeCount.Should().Be(1);
    }

    [Test]
    public async Task US_ORDER_01_S7_LostResponseResolvesToTheSameOrder()
    {
        var submission = await SubmissionAsync();
        var key = Guid.NewGuid();
        Control.DropNextSubmitResponse();

        await FluentActions.Awaiting(() => Checkout.SubmitAsync(submission, key, default)).Should().ThrowAsync<TimeoutException>();
        var resolved = await Checkout.ResolveAttemptAsync(key, default);
        var retried = await Checkout.SubmitAsync(submission, key, default);

        resolved.State.Should().Be(AttemptState.Succeeded);
        retried.Order!.OrderId.Should().Be(resolved.Order!.OrderId);
        BackOffice.ChargeCount.Should().Be(1);
    }

    [Test]
    public async Task US_ORDER_01_S7_NotFoundThenResubmitWithSameKeyCreatesOneOrder()
    {
        var submission = await SubmissionAsync();
        var key = Guid.NewGuid();
        (await Checkout.ResolveAttemptAsync(key, default)).State.Should().Be(AttemptState.NotFound);

        var attempt = new CheckoutAttempt(key, submission.QuoteId, "h", Morning, AttemptState.Pending);
        var next = CheckoutRules.NextAttempt(attempt, new SubmitResult(AttemptState.NotFound, null, null, null, false, null));
        next.IdempotencyKey.Should().Be(key);

        await Checkout.SubmitAsync(submission, next.IdempotencyKey, default);
        await Checkout.SubmitAsync(submission, next.IdempotencyKey, default);
        BackOffice.ChargeCount.Should().Be(1);
    }

    [Test]
    public async Task US_ORDER_01_S7_DeclineThenNewKeyChargesExactlyOnce()
    {
        var submission = await SubmissionAsync();
        var attempt = new CheckoutAttempt(Guid.NewGuid(), submission.QuoteId, "h", Morning, AttemptState.Pending);
        Control.FailNextPayment();

        var declined = await Checkout.SubmitAsync(submission, attempt.IdempotencyKey, default);
        var replayedDecline = await Checkout.SubmitAsync(submission, attempt.IdempotencyKey, default);
        replayedDecline.State.Should().Be(AttemptState.Declined, "the same key replays the decline, it never charges");

        var next = CheckoutRules.NextAttempt(attempt, declined);
        (await Checkout.SubmitAsync(submission, next.IdempotencyKey, default)).State.Should().Be(AttemptState.Succeeded);
        BackOffice.ChargeCount.Should().Be(1);
    }
}
