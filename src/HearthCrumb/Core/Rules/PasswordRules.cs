using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Password length and strength for email sign-up (006 data-model "PasswordRules"). US-ACCT-01 S1.
/// Strength is shown as text and a 4-segment bar, never color alone (constitution VI).
/// </summary>
public static class PasswordRules
{
    /// <summary>ACCT-FR-001, US-ACCT-01 S1: minimum 10 characters.</summary>
    public const int MinLength = 10;

    /// <summary>ACCT-FR-001: upper bound so the identity service can hash safely.</summary>
    public const int MaxLength = 128;

    /// <summary>Segments in the strength meter ("Strength: Fair (2 of 4)").</summary>
    public const int MeterSegments = 4;

    /// <summary>
    /// TooShort under <see cref="MinLength"/>; otherwise score = character classes (lower, upper, digit, symbol)
    /// + (length ≥ 14) + (length ≥ 18): Weak ≤ 1, Fair 2–3, Strong ≥ 4.
    /// </summary>
    public static PasswordStrength Evaluate(string? password)
    {
        // ACCT-FR-001
        var pw = password ?? "";
        if (pw.Length < MinLength) return PasswordStrength.TooShort;
        var score = Score(pw);
        return score switch
        {
            <= 1 => PasswordStrength.Weak,
            <= 3 => PasswordStrength.Fair,
            _ => PasswordStrength.Strong,
        };
    }

    /// <summary>Filled meter segments, 0–4: TooShort 0, Weak 1, Fair 2 or 3 (by score), Strong 4.</summary>
    public static int MeterLevel(string? password)
    {
        // ACCT-FR-001
        var pw = password ?? "";
        return Evaluate(pw) switch
        {
            PasswordStrength.TooShort => 0,
            PasswordStrength.Weak => 1,
            PasswordStrength.Fair => Score(pw) >= 3 ? 3 : 2,
            _ => MeterSegments,
        };
    }

    /// <summary>Length within 10–128 and not the same as the email (case-insensitive). US-ACCT-01 S1.</summary>
    public static bool IsAcceptable(string? password, string? email)
    {
        // ACCT-FR-001
        var pw = password ?? "";
        if (pw.Length is < MinLength or > MaxLength) return false;
        return !string.Equals(pw.Trim(), (email ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static int Score(string pw)
    {
        var classes = 0;
        if (pw.Any(char.IsLower)) classes++;
        if (pw.Any(char.IsUpper)) classes++;
        if (pw.Any(char.IsDigit)) classes++;
        if (pw.Any(c => !char.IsLetterOrDigit(c))) classes++;
        return classes + (pw.Length >= 14 ? 1 : 0) + (pw.Length >= 18 ? 1 : 0);
    }
}
