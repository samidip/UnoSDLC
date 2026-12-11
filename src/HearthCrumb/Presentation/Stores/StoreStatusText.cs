using System.Globalization;
using HearthCrumb.Presentation.Controls;

namespace HearthCrumb.Presentation.Stores;

/// <summary>
/// Localized status text from <see cref="StoreStatus"/>, in the store's local time (STORE-FR-004):
/// "Open until 7pm", "Closing soon · 3pm", "Closed · Opens 7am", "Closed · Opens 6am Sat", "Closed until further notice".
/// Used by StorePicker rows (US-STORE-03, US-STORE-02) and StoreChip hosts.
/// </summary>
internal static class StoreStatusText
{
    public static string Format(StoreStatus status, DateTime storeLocalNow)
    {
        if (status.State == StoreOpenState.Open) return Strings.Format("StoreStatus.OpenUntil.Format", Time(status.ClosesAtLocal));
        if (status.State == StoreOpenState.ClosingSoon) return Strings.Format("StoreStatus.ClosingSoon.Format", Time(status.ClosesAtLocal));
        if (status.NextOpenLocal is not { } next) return Strings.Get("StoreStatus.ClosedUntilFurtherNotice");
        return next.Date == storeLocalNow.Date
            ? Strings.Format("StoreStatus.OpensToday.Format", Time(next))
            : Strings.Format("StoreStatus.OpensDay.Format", Time(next), next.ToString("ddd", CultureInfo.CurrentCulture));
    }

    /// <summary>Compact time: "7pm", "7:30am" where the culture uses AM/PM, else "19:00".</summary>
    public static string Time(DateTime? value)
    {
        if (value is not { } t) return string.Empty;
        var culture = CultureInfo.CurrentCulture;
        if (string.IsNullOrEmpty(culture.DateTimeFormat.AMDesignator)) return t.ToString("t", culture);
        var text = t.ToString(t.Minute == 0 ? "h tt" : "h:mm tt", culture);
        return text.Replace(" ", string.Empty, StringComparison.Ordinal).ToLower(culture);
    }
}
