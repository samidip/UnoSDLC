using System.Text.RegularExpressions;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>
/// Sign-up form validation (006 data-model "SignUpRules"). US-ACCT-01 S1 (name, email, password, terms required)
/// and S5 (marketing consent off by default, separate from terms).
/// </summary>
public static partial class SignUpRules
{
    /// <summary>Profile.Name limit (006 data-model "Profile").</summary>
    public const int NameMaxLength = 80;

    /// <summary>RFC 5321 practical limit.</summary>
    public const int EmailMaxLength = 254;

    /// <summary>ACCT-FR-004: marketing consent is unchecked until the customer checks it.</summary>
    public const bool DefaultMarketingConsent = false;

    /// <summary>Every failure in field order (name, email, password, terms). Empty = the request can be submitted.</summary>
    public static IImmutableList<SignUpError> Validate(SignUpRequest request)
    {
        // ACCT-FR-001
        var errors = ImmutableList.CreateBuilder<SignUpError>();
        if (NameError(request.Name) is { } name) errors.Add(name);
        if (EmailError(request.Email) is { } email) errors.Add(email);
        if (PasswordError(request.Password, request.Email) is { } password) errors.Add(password);
        // ACCT-FR-004: only the terms box satisfies terms; marketing consent is never required.
        if (!request.AcceptTerms) errors.Add(SignUpError.TermsRequired);
        return errors.ToImmutable();
    }

    /// <summary>US-ACCT-01 S1: name required, 1–80 characters after trimming.</summary>
    public static SignUpError? NameError(string? name)
    {
        // ACCT-FR-001
        var n = (name ?? "").Trim();
        if (n.Length == 0) return SignUpError.NameRequired;
        return n.Length > NameMaxLength ? SignUpError.NameTooLong : null;
    }

    /// <summary>US-ACCT-01 S1: email required and valid.</summary>
    public static SignUpError? EmailError(string? email)
    {
        // ACCT-FR-001
        var e = (email ?? "").Trim();
        if (e.Length == 0) return SignUpError.EmailRequired;
        return IsValidEmail(e) ? null : SignUpError.EmailInvalid;
    }

    /// <summary>US-ACCT-01 S1: password 10–128 characters, not equal to the email.</summary>
    public static SignUpError? PasswordError(string? password, string? email)
    {
        // ACCT-FR-001
        var pw = password ?? "";
        if (pw.Length == 0) return SignUpError.PasswordRequired;
        if (pw.Length < PasswordRules.MinLength) return SignUpError.PasswordTooShort;
        if (pw.Length > PasswordRules.MaxLength) return SignUpError.PasswordTooLong;
        return PasswordRules.IsAcceptable(pw, email) ? null : SignUpError.PasswordSameAsEmail;
    }

    /// <summary>Simplified RFC 5322: local@domain.tld, no spaces, at most 254 characters.</summary>
    public static bool IsValidEmail(string? email)
    {
        // ACCT-FR-001
        var e = (email ?? "").Trim();
        return e.Length is > 0 and <= EmailMaxLength && EmailPattern().IsMatch(e);
    }

    /// <summary>Trims the name and the email and lowercases the email (the identity key).</summary>
    public static SignUpRequest Normalize(SignUpRequest request) => request with
    {
        Name = (request.Name ?? "").Trim(),
        Email = (request.Email ?? "").Trim().ToLowerInvariant(),
    };

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();
}
