using System.Collections.Concurrent;
using System.Globalization;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Rules;

namespace HearthCrumb.Presentation.Orders;

/// <summary>Display text for Order screens, from Strings/en/Resources.resw. US-ORDER-01, US-ORDER-02.</summary>
internal static class OrderText
{
    private static readonly ConcurrentDictionary<string, bool> ReportedZones = new(StringComparer.Ordinal);

    /// <summary>
    /// A clock time on the store's clock (PCR-01, STORE-FR-004), never the device's: every order time goes through here
    /// with the order's or quote's <c>StoreTimeZoneId</c>. An unknown zone shows UTC and is logged once per id.
    /// </summary>
    public static string Time(DateTimeOffset at, string? timeZoneId) =>
        StoreLocal(at, timeZoneId).ToString("t", CultureInfo.CurrentCulture);

    /// <summary>
    /// "Ready about 8:00 AM today" / "… tomorrow" / "… on Thu, Dec 10": the day is judged on the store's clock
    /// relative to <paramref name="now"/>. US-ORDER-01 S5, STORE-FR-004.
    /// </summary>
    public static string PickupTime(DateTimeOffset at, DateTimeOffset now, string? timeZoneId)
    {
        var time = Time(at, timeZoneId);
        return StoreTime.DaysFrom(now, at, timeZoneId) switch
        {
            0 => Strings.Format("OrderConfirmation.PickupTime.Format", time),
            1 => Strings.Format("OrderConfirmation.PickupTimeTomorrow.Format", time),
            _ => Strings.Format("OrderConfirmation.PickupTimeOn.Format", time,
                StoreLocal(at, timeZoneId).ToString(Strings.Get("OrderConfirmation.PickupTimeOn.DatePattern"), CultureInfo.CurrentCulture)),
        };
    }

    private static DateTimeOffset StoreLocal(DateTimeOffset at, string? timeZoneId)
    {
        var local = StoreTime.ToStoreLocal(at, timeZoneId, out var usedFallback);
        if (usedFallback && ReportedZones.TryAdd(timeZoneId ?? "", true))
        {
            App.RootServices?.GetService<ILoggerFactory>()?.CreateLogger("HearthCrumb.Presentation.Orders.OrderText")
                .LogWarning("Unknown store time zone {TimeZoneId}: order times are shown in UTC (PCR-01)", timeZoneId ?? "(none)");
        }
        return local;
    }

    public static string Money(Money amount) => amount.Format(CultureInfo.CurrentCulture);

    /// <summary>"Received", "Preparing", "Ready for pickup", "Picked up", "Cancelled". ORDER-FR-007.</summary>
    public static string Status(OrderStatus status) => Strings.Get($"Order.Status.{status}");

    public static string Phone(string e164) =>
        e164.Length == 12 && e164.StartsWith("+1", StringComparison.Ordinal)
            ? $"({e164[2..5]}) {e164[5..8]}-{e164[8..]}"
            : e164;

    /// <summary>
    /// Plain decline reason (US-ORDER-01 S6). Card codes keep their card wording; a wallet payment names the wallet and
    /// points to the card form as the other method (WI-ORDER-01b).
    /// </summary>
    public static string DeclineReason(string? code, PaymentMethodType method) =>
        PaymentMethodRules.IsWallet(method)
            ? Strings.Format(code == "wallet_unavailable" ? "Checkout.Decline.WalletUnavailable.Format" : "Checkout.Decline.Wallet.Format", WalletName(method))
            : DeclineReason(code);

    /// <summary>"Apple Pay" / "Google Pay" (brand names, not translated).</summary>
    public static string WalletName(PaymentMethodType method) => Strings.Get($"Checkout.WalletName.{method}");

    public static string DeclineReason(string? code) => code switch
    {
        "card_declined" => Strings.Get("Checkout.Decline.CardDeclined"),
        "insufficient_funds" => Strings.Get("Checkout.Decline.InsufficientFunds"),
        "expired_card" => Strings.Get("Checkout.Decline.ExpiredCard"),
        "incorrect_cvc" => Strings.Get("Checkout.Decline.IncorrectCvc"),
        _ => Strings.Get("Checkout.Decline.Generic"),
    };
}

/// <summary>An itemized line for summaries (Checkout.Line.&lt;lineId&gt;, OrderConfirmation.Line.&lt;lineId&gt;).</summary>
public sealed record OrderLineView(string AutomationId, string QuantityText, string Name, string Details, string PriceText)
{
    public static OrderLineView From(string prefix, OrderLine line) => new(
        $"{prefix}.Line.{line.LineId}",
        Strings.Format("Order.Line.Quantity.Format", line.Quantity),
        line.ItemName,
        string.Join(" · ", line.SelectedOptions.Select(o => o.Name).Append(line.Note).Where(s => !string.IsNullOrWhiteSpace(s))),
        OrderText.Money(line.LineTotal));
}
