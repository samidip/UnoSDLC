using System.Globalization;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Presentation.Menu;

namespace HearthCrumb.Presentation.Home;

/// <summary>
/// What the store section shows (FeedView <c>Home.StoreSection</c>, US-HOME-02): the <see cref="HomeStoreSummary"/> as
/// localized text in the store's local time, and which parts are visible. Offline (D-09) the store and menu are the saved
/// ones, so the card drops the pickup estimate and offers the saved menu. HOME-FR-004, HOME-FR-005, HOME-FR-011.
/// </summary>
/// <param name="LastUpdated">Offline only: when the store details were saved.</param>
public sealed record HomeStoreCard(HomeStoreSummary Summary, DateTimeOffset Now, bool IsOffline, DateTimeOffset? LastUpdated)
{
    private StartOrderMode Mode => Summary.Mode;

    private bool IsOrderable => Mode is StartOrderMode.Asap or StartOrderMode.Scheduled;

    /// <summary><c>Home.ChooseStorePrompt</c> replaces the card when there is no Pickup Store (US-HOME-01 S3, US-HOME-02 S3).</summary>
    public Visibility PromptVisibility => Show(Mode == StartOrderMode.NoStore);

    public Visibility CardVisibility => Show(Mode != StartOrderMode.NoStore);

    public string StoreName => Summary.StoreName ?? string.Empty;

    /// <summary>"Pickup Store: Elm Street, Open until 7:00 PM. Change store": the name button's accessible name (NFR-A11Y-04).</summary>
    public string StoreAutomationName => Strings.Format("Home.Store.AutomationName.Format", StoreName, StatusText);

    /// <summary>Tag color and icon, reusing the Availability styles: green open, amber closing soon, grey closed. Null hides the tag.</summary>
    public object? StatusStyle => IsOffline && IsOrderable ? null
        : Mode != StartOrderMode.Asap ? Availability.SoldOut
        : Summary.IsClosingSoon ? Availability.LowStock
        : Availability.Available;

    public string StatusText => Mode switch
    {
        StartOrderMode.Asap when Summary.ClosesAt is { } closes => Strings.Format(
            Summary.IsClosingSoon ? "Home.Store.Status.ClosingSoon.Format" : "Home.Store.Status.Open.Format", MenuKeys.Time(closes)),
        StartOrderMode.Unavailable when Summary.NextOpening is not null || Summary.IsOpen => Strings.Get("Home.Store.Status.NotTakingOrders"),
        _ => Strings.Get("Home.Store.Status.Closed"),
    };

    /// <summary>S1: "Ready in ~15 min for ASAP pickup".</summary>
    public Visibility EstimateVisibility => Show(Mode == StartOrderMode.Asap && !IsOffline);

    public string EstimateText => Summary.AsapEstimate is { } estimate
        ? Strings.Format("Home.Store.Estimate.Format", (int)estimate.TotalMinutes)
        : string.Empty;

    /// <summary>S4: "Opens tomorrow at 7:00 AM. Schedule a pickup for then."</summary>
    public Visibility NextOpeningVisibility => Show(Mode == StartOrderMode.Scheduled && !IsOffline);

    public string NextOpeningText
    {
        get
        {
            if (Summary.NextOpening is not { } opens) return string.Empty;
            var days = DateOnly.FromDateTime(opens.DateTime).DayNumber - DateOnly.FromDateTime(Now.ToOffset(opens.Offset).DateTime).DayNumber;
            var time = MenuKeys.Time(opens);
            return days switch
            {
                0 => Strings.Format("Home.Store.NextOpening.Today.Format", time),
                1 => Strings.Format("Home.Store.NextOpening.Tomorrow.Format", time),
                _ => Strings.Format("Home.Store.NextOpening.Day.Format", opens.ToString("dddd, MMM d", CultureInfo.CurrentCulture), time),
            };
        }
    }

    /// <summary>Edge case: why the store can't take orders, with "Choose another store".</summary>
    public Visibility UnavailableVisibility => Show(Mode == StartOrderMode.Unavailable);

    public string UnavailableText => !string.IsNullOrWhiteSpace(Summary.UnavailableReason) ? Summary.UnavailableReason
        : Summary.NextOpening is null && !Summary.IsOpen ? Strings.Get("StoreStatus.ClosedUntilFurtherNotice")
        : Strings.Get("Home.Store.Status.NotTakingOrders");

    /// <summary>Offline notes around the button (home-cart.md "Offline", D-09).</summary>
    public Visibility OfflineVisibility => Show(IsOffline && IsOrderable);

    /// <summary>Same clock as the <see cref="OfflineBanner"/>: the device's, because it says when this device saved it.</summary>
    public string OfflineText => LastUpdated is { } at
        ? Strings.Format("Home.Store.Offline.Format", at.LocalDateTime.ToString("t", CultureInfo.CurrentCulture))
        : Strings.Get("Home.Store.Offline.NoData");

    public Visibility StartOrderVisibility => Show(Mode != StartOrderMode.Unavailable);

    public string StartOrderText => Mode == StartOrderMode.NoStore ? Strings.Get("Home.StartOrder.NoStore.Content")
        : IsOffline ? Strings.Get("Home.StartOrder.Offline")
        : Mode == StartOrderMode.Scheduled ? Strings.Get("Home.StartOrder.Scheduled")
        : Strings.Get("Home.StartOrder.Asap");

    private static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
}
