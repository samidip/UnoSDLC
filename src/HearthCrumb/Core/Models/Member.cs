namespace HearthCrumb.Models;

/// <summary>
/// The signed-in Customer as the rest of the app sees it (006 data-model "Member"): the <c>SignIn</c> route result
/// and the <c>EntityMessage&lt;Member&gt;</c> payload. US-ACCT-01, US-ACCT-02. ACCT-FR-001, ACCT-FR-002.
/// </summary>
/// <param name="Id">Equals <see cref="CustomerAccount.Id"/>. Never sent in telemetry (constitution VII).</param>
/// <param name="DisplayName">From Profile.Name.</param>
/// <param name="Email">Primary email (for Apple "Hide my email", the relay address).</param>
/// <param name="IsEmailVerified">False shows the verification reminder (ACCT-FR-002 edge case).</param>
/// <param name="PreferredStoreId">003 default Pickup Store (US-ACCT-04 S4).</param>
/// <param name="SignInMethod">How this session signed in (D-08).</param>
public sealed partial record Member(
    string Id,
    string DisplayName,
    string Email,
    bool IsEmailVerified,
    string? PreferredStoreId,
    AuthProvider SignInMethod);
