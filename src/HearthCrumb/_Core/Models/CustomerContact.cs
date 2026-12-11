namespace HearthCrumb.Models;

/// <summary>
/// Contact for one order; validated by <c>CheckoutRules.ValidateContact</c>. Guest contact is used only for this
/// order (D-02); Members are pre-filled from Profile (006). ORDER-FR-003.
/// </summary>
/// <param name="Name">Trimmed, 1–80 chars.</param>
/// <param name="Email">Simplified RFC 5322, ≤ 254 chars.</param>
/// <param name="MobileNumber">US E.164 after normalization (<c>+1</c> + 10 digits, D-11).</param>
public sealed record CustomerContact(string Name, string Email, string MobileNumber);
