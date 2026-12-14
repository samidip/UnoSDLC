namespace HearthCrumb.Data.Mock;

/// <summary>Order (005) mock controls (FCR-02). US-ORDER-01 (WI-ORDER-01a, WI-ORDER-01b), US-ORDER-02. Also reachable from the DevPanel as scenarios.</summary>
public partial interface IMockControl
{
    /// <summary>Decline code the mock processor returns for the next charge, or null.</summary>
    string? PendingPaymentDecline { get; }

    /// <summary>True when the next submit is processed but its response is lost (NFR-REL-03).</summary>
    bool DropNextSubmit { get; }

    /// <summary>The next charge is declined with <paramref name="declineCode"/> (US-ORDER-01 S6).</summary>
    void FailNextPayment(string declineCode = "card_declined");

    /// <summary>The back-office processes the next submit, but the client sees a timeout (US-ORDER-01 S7, NFR-REL-03).</summary>
    void DropNextSubmitResponse();

    /// <summary>
    /// Moves an order one valid step (Received → Preparing → Ready for pickup → Picked up). Null = the most recent
    /// active order. Returns false when there is nothing to advance (US-ORDER-02 S2).
    /// </summary>
    bool AdvanceOrderStatus(string? orderNumber = null);

    /// <summary>
    /// Wallets the mock processor offers regardless of platform, or null for the platform default (research R-01).
    /// US-ORDER-01 S4 (WI-ORDER-01b).
    /// </summary>
    IReadOnlyList<HearthCrumb.Models.PaymentMethodType>? WalletOverride { get; }

    /// <summary>True when the customer will dismiss the next wallet sheet (US-ORDER-01 S6).</summary>
    bool CancelNextWallet { get; }

    /// <summary>Offers exactly these wallets on any platform (empty = card only); null returns to the platform default. US-ORDER-01 S4.</summary>
    void SetAvailableWallets(IEnumerable<HearthCrumb.Models.PaymentMethodType>? wallets);

    /// <summary>The next Apple Pay / Google Pay sheet is dismissed by the customer (one sheet only). US-ORDER-01 S6.</summary>
    void CancelNextWalletPayment();
}
