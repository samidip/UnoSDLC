namespace HearthCrumb.Data.Mock;

/// <summary>Order (005) mock controls (FCR-02). US-ORDER-01, US-ORDER-02. Also reachable from the DevPanel as scenarios.</summary>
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
}
