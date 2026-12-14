namespace HearthCrumb.Data.Mock;

/// <summary>Account (006) mock controls (FCR-5). US-ACCT-01. Also reachable from the DevPanel as scenarios (<c>acct-*</c>).</summary>
public partial interface IMockControl
{
    /// <summary>Mock emails the identity service sent (verification now; reset and export with the later account stories). Newest last.</summary>
    IReadOnlyList<OutboxEmail> AccountOutbox { get; }

    /// <summary>Completes the latest unused verification link (ACCT-FR-002). False when there is none.</summary>
    bool VerifyLatestEmail();
}
