using Microsoft.Extensions.DependencyInjection;

namespace HearthCrumb.Data.Mock;

/// <summary>Order (005) mock controls (FCR-02). US-ORDER-01 (WI-ORDER-01a, WI-ORDER-01b), US-ORDER-02.</summary>
public sealed partial class MockControl
{
    private string? _pendingPaymentDecline;
    private bool _dropNextSubmit;
    private IReadOnlyList<HearthCrumb.Models.PaymentMethodType>? _walletOverride;
    private bool _cancelNextWallet;

    public string? PendingPaymentDecline => _pendingPaymentDecline;

    public bool DropNextSubmit => _dropNextSubmit;

    public IReadOnlyList<HearthCrumb.Models.PaymentMethodType>? WalletOverride => _walletOverride;

    public bool CancelNextWallet => _cancelNextWallet;

    public void SetAvailableWallets(IEnumerable<HearthCrumb.Models.PaymentMethodType>? wallets) =>
        Update(() => _walletOverride = wallets?.Where(HearthCrumb.Rules.PaymentMethodRules.IsWallet).Distinct().ToArray());

    public void CancelNextWalletPayment() => Update(() => _cancelNextWallet = true);

    public void FailNextPayment(string declineCode = "card_declined") =>
        Update(() => _pendingPaymentDecline = string.IsNullOrWhiteSpace(declineCode) ? "card_declined" : declineCode);

    public void DropNextSubmitResponse() => Update(() => _dropNextSubmit = true);

    public bool AdvanceOrderStatus(string? orderNumber = null)
    {
        var advanced = services.GetRequiredService<MockOrderBackOffice>().Advance(orderNumber);
        if (advanced) Changed?.Invoke(this, EventArgs.Empty);
        return advanced;
    }

    /// <summary>Seeds the shared scenario's active order (A142 at Elm Street) in <paramref name="status"/>.</summary>
    internal void SeedActiveOrder(HearthCrumb.Models.OrderStatus status) =>
        services.GetRequiredService<MockOrderBackOffice>().SeedActiveOrder(status);

    /// <summary>Consumes a pending decline (one charge only).</summary>
    internal string? TakePaymentDecline()
    {
        string? code = null;
        Update(() => { code = _pendingPaymentDecline; _pendingPaymentDecline = null; });
        return code;
    }

    /// <summary>Consumes a pending dropped response (one submit only).</summary>
    internal bool TakeDropSubmit()
    {
        var drop = false;
        Update(() => { drop = _dropNextSubmit; _dropNextSubmit = false; });
        return drop;
    }

    /// <summary>Consumes a pending wallet cancel (one wallet sheet only).</summary>
    internal bool TakeWalletCancel()
    {
        var cancel = false;
        Update(() => { cancel = _cancelNextWallet; _cancelNextWallet = false; });
        return cancel;
    }

    partial void ResetOrder()
    {
        _walletOverride = null;
        _cancelNextWallet = false;
        _pendingPaymentDecline = null;
        _dropNextSubmit = false;
        services.GetService<MockOrderBackOffice>()?.Reset();
    }
}
