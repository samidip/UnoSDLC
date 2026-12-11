using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HearthCrumb.Models;

namespace HearthCrumb.Rules;

/// <summary>Checkout validation and idempotent attempts. US-ORDER-01. ORDER-FR-001..005, ORDER-FR-019, D-09, D-11, D-12, NFR-REL-03.</summary>
public static partial class CheckoutRules
{
    public const int MaxNameLength = 80;
    public const int MaxEmailLength = 254;

    private static readonly Regex EmailPattern =
        new(@"^[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)+$",
            RegexOptions.CultureInvariant);

    /// <summary>Validates Guest contact fields. ORDER-FR-003.</summary>
    public static ContactValidation ValidateContact(CustomerContact contact)
    {
        var name = (contact.Name ?? "").Trim();
        var nameError = name.Length == 0 ? ContactFieldError.Required
            : name.Length > MaxNameLength ? ContactFieldError.TooLong
            : ContactFieldError.None;

        var email = (contact.Email ?? "").Trim();
        var emailError = email.Length == 0 ? ContactFieldError.Required
            : email.Length > MaxEmailLength || !EmailPattern.IsMatch(email) ? ContactFieldError.Invalid
            : ContactFieldError.None;

        var phone = (contact.MobileNumber ?? "").Trim();
        var phoneError = phone.Length == 0 ? ContactFieldError.Required
            : NormalizeMobile(phone) is null ? ContactFieldError.Invalid
            : ContactFieldError.None;

        return new ContactValidation(nameError, emailError, phoneError);
    }

    /// <summary>Trimmed name and email, E.164 mobile. ORDER-FR-003.</summary>
    public static CustomerContact Normalize(CustomerContact contact) =>
        new(contact.Name.Trim(), contact.Email.Trim(), NormalizeMobile(contact.MobileNumber) ?? contact.MobileNumber.Trim());

    /// <summary>US E.164 (+1 + 10 digits) or null when invalid. ORDER-FR-003, D-11.</summary>
    public static string? NormalizeMobile(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var trimmed = input.Trim();
        foreach (var ch in trimmed)
        {
            if (!(char.IsAsciiDigit(ch) || ch is ' ' or '-' or '.' or '(' or ')' or '+')) return null;
        }
        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());
        if (trimmed.StartsWith('+') && !digits.StartsWith('1')) return null;
        if (digits.Length == 11 && digits[0] == '1') digits = digits[1..];
        if (digits.Length != 10) return null;
        if (digits[0] < '2' || digits[3] < '2') return null;
        return "+1" + digits;
    }

    /// <summary>New attempt with a fresh idempotency key. ORDER-FR-005.</summary>
    public static CheckoutAttempt BeginAttempt(CheckoutQuote quote, string cartHash, DateTimeOffset now) =>
        new(Guid.NewGuid(), quote.QuoteId, cartHash, now, AttemptState.Pending);

    /// <summary>A new key only after a terminal decline; otherwise the same key is reused. ORDER-FR-005.</summary>
    public static CheckoutAttempt NextAttempt(CheckoutAttempt previous, SubmitResult result)
    {
        return result.State == AttemptState.Declined
            ? previous with { IdempotencyKey = Guid.NewGuid(), State = AttemptState.Pending }
            : previous with { State = result.State };
    }

    /// <summary>Online, quote for the same store with valid totals, valid contact and a payment method.</summary>
    public static bool CanSubmit(CheckoutDraft draft, CheckoutQuote? quote, bool isOnline)
    {
        if (!isOnline) return false;
        if (quote is null || quote.StoreId != draft.StoreId || quote.Lines.Count == 0) return false;
        if (!ValidateTotals(quote)) return false;
        if (draft.CustomerContact is null || !ValidateContact(draft.CustomerContact).IsValid) return false;
        return draft.PaymentMethodType is not null;
    }

    /// <summary>Total = Subtotal − Discount + Tax (+ DeliveryFee); no tip. ORDER-FR-002, ORDER-FR-019, D-12.</summary>
    public static bool ValidateTotals(CheckoutQuote quote)
    {
        if (quote.Subtotal.Amount < 0 || quote.Discount.Amount < 0 || quote.Tax.Amount < 0) return false;
        if (quote.Discount > quote.Subtotal) return false;
        var expected = quote.Subtotal - quote.Discount + quote.Tax + (quote.DeliveryFee ?? Money.Zero);
        return expected.Round() == quote.Total.Round();
    }

    /// <summary>Stable hash of the Cart's store and lines. ORDER-FR-005.</summary>
    public static string ComputeCartHash(Cart cart)
    {
        var sb = new StringBuilder(cart.StoreId);
        foreach (var line in cart.Lines.OrderBy(l => l.LineId))
        {
            sb.Append('|').Append(line.LineId).Append(':').Append(line.ConfigurationKey)
              .Append('x').Append(line.Quantity).Append('@').Append(line.UnitPrice.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture))
              .Append('#').Append(line.Note);
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())))[..16];
    }
}

/// <summary>Per-field result of CheckoutRules.ValidateContact. ORDER-FR-003.</summary>
public sealed record ContactValidation(ContactFieldError Name, ContactFieldError Email, ContactFieldError Phone)
{
    public bool IsValid => Name == ContactFieldError.None && Email == ContactFieldError.None && Phone == ContactFieldError.None;
}

/// <summary>Why a contact field is invalid. ORDER-FR-003.</summary>
public enum ContactFieldError
{
    None,
    Required,
    TooLong,
    Invalid,
}
