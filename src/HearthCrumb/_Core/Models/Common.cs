using System.Globalization;

namespace HearthCrumb.Models;

/// <summary>
/// An amount of money in USD (glossary: prices are tax-exclusive). Arithmetic keeps full precision;
/// <see cref="Round"/> applies half-away-from-zero to the cent, the rounding receipts use (F012).
/// </summary>
[Uno.Extensions.Reactive.ReactiveBindable(false)]
public sealed record Money(decimal Amount, string Currency = "USD") : IComparable<Money>
{
    public static Money Zero { get; } = new(0m);

    public static Money Usd(decimal amount) => new(amount);

    public Money Round() => this with { Amount = Math.Round(Amount, 2, MidpointRounding.AwayFromZero) };

    public static Money operator +(Money a, Money b) => new(a.Amount + b.Amount, Same(a, b));

    public static Money operator -(Money a, Money b) => new(a.Amount - b.Amount, Same(a, b));

    public static Money operator *(Money a, decimal factor) => a with { Amount = a.Amount * factor };

    public static Money operator *(Money a, int quantity) => a with { Amount = a.Amount * quantity };

    public static bool operator <(Money a, Money b) => a.CompareTo(b) < 0;

    public static bool operator >(Money a, Money b) => a.CompareTo(b) > 0;

    public static bool operator <=(Money a, Money b) => a.CompareTo(b) <= 0;

    public static bool operator >=(Money a, Money b) => a.CompareTo(b) >= 0;

    public int CompareTo(Money? other)
    {
        if (other is null) return 1;
        Same(this, other);
        return Amount.CompareTo(other.Amount);
    }

    /// <summary>Formats as currency for the given culture, e.g. "$4.25".</summary>
    public string Format(CultureInfo? culture = null)
    {
        var nf = (NumberFormatInfo)(culture ?? CultureInfo.CurrentCulture).NumberFormat.Clone();
        nf.CurrencySymbol = Currency == "USD" ? "$" : Currency;
        return Round().Amount.ToString("C", nf);
    }

    public override string ToString() => Format(CultureInfo.InvariantCulture);

    private static string Same(Money a, Money b) =>
        a.Currency == b.Currency ? a.Currency : throw new InvalidOperationException($"Currency mismatch: {a.Currency} vs {b.Currency}");
}

/// <summary>Content text with per-culture values (NFR-L10N-01). Falls back to the default text.</summary>
public sealed record LocalizedText(string Default, IReadOnlyDictionary<string, string>? Translations = null)
{
    public string For(CultureInfo culture)
    {
        if (Translations is null) return Default;
        if (Translations.TryGetValue(culture.Name, out var exact)) return exact;
        if (Translations.TryGetValue(culture.TwoLetterISOLanguageName, out var lang)) return lang;
        return Default;
    }

    public override string ToString() => Default;

    public static implicit operator LocalizedText(string text) => new(text);
}
