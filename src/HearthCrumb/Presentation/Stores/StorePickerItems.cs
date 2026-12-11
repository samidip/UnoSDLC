using System.Globalization;
using HearthCrumb.Presentation.Controls;
using HearthCrumb.Rules;

namespace HearthCrumb.Presentation.Stores;

/// <summary>
/// What the list shows: a search (US-STORE-03), every store, or stores near the device (<see cref="NearMe"/>, US-STORE-01).
/// <see cref="Version"/> makes a repeated search (or Retry) reload.
/// </summary>
public sealed record StoreSearchRequest(string Query, int Version, bool FromUser, bool NearMe = false)
{
    public static StoreSearchRequest Initial { get; } = new(string.Empty, 0, false);

    public static StoreSearchRequest InitialNearMe { get; } = new(string.Empty, 0, false, NearMe: true);

    public StoreSearchRequest Next(string query, bool fromUser) => new(query, Version + 1, fromUser);

    /// <summary>US-STORE-01 S1: stores nearest the device.</summary>
    public StoreSearchRequest NextNearMe() => new(string.Empty, Version + 1, false, NearMe: true);
}

/// <summary>How StorePicker opened, and where it is now (ui-contract <c>StorePickerMode</c>, research R2). US-STORE-01.</summary>
public enum StorePickerMode
{
    /// <summary>Permission not requested yet: explain location before the OS prompt (S2, STORE-FR-002).</summary>
    LocationPrompt,

    /// <summary>Stores nearest the device first (S1, STORE-FR-001).</summary>
    Nearby,

    /// <summary>Search by city, ZIP or store name (S3, US-STORE-03).</summary>
    ManualSearch,
}

/// <summary>
/// The location part of StorePicker: mode + permission, and which location UI shows. US-STORE-01 S2/S3, edge case
/// "location services off". Unsupported (Desktop) and Denied show no location UI at all.
/// </summary>
public sealed record StorePickerLocation(StorePickerMode Mode, LocationPermission Permission)
{
    /// <summary>The pre-prompt card <c>StorePicker.LocationPrompt</c> (S2).</summary>
    public Visibility PromptVisibility => Mode == StorePickerMode.LocationPrompt ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>The "Location services are off" card <c>StorePicker.LocationHelp</c> (edge case).</summary>
    public Visibility HelpVisibility => Permission == LocationPermission.ServicesOff ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>
    /// <c>StorePicker.UseLocationLink</c>: re-offers location in manual mode when it can still work: hidden when denied
    /// (S3: never ask again this session), unsupported, or services are off (the help card covers that).
    /// </summary>
    public Visibility UseLocationLinkVisibility =>
        Mode == StorePickerMode.ManualSearch && Permission is LocationPermission.Granted or LocationPermission.NotDetermined
            ? Visibility.Visible
            : Visibility.Collapsed;

    /// <summary>Telemetry value for <c>store_search_opened.mode</c>.</summary>
    public string TelemetryMode => Mode switch
    {
        StorePickerMode.LocationPrompt => "location_prompt",
        StorePickerMode.Nearby => "nearby",
        _ => "manual_search",
    };
}

/// <summary>
/// App-session memory for StorePicker (US-STORE-01 S3, research R2): once the customer chose "Search by city or ZIP
/// instead", the pre-prompt is not shown again this session. OS denials are remembered by <c>ILocationService</c>.
/// </summary>
public sealed class StorePickerSession
{
    private volatile bool _promptDeclined;

    public bool PromptDeclined
    {
        get => _promptDeclined;
        set => _promptDeclined = value;
    }
}

/// <summary>A loaded list before per-minute status (US-STORE-01 S4: status refreshes every 60 s without reloading).</summary>
public sealed record StorePickerLoad(
    IImmutableList<StoreWithDistance> Stores,
    string Note,
    bool IsOffline,
    DateTimeOffset LastUpdated,
    bool ShowSeeAll);

/// <summary>What the StorePicker list shows (FeedView value). US-STORE-01, US-STORE-03, STORE-FR-011.</summary>
public sealed record StorePickerResults(
    IImmutableList<StoreRow> Rows,
    string Note,
    bool IsOffline,
    DateTimeOffset LastUpdated,
    bool ShowSeeAll)
{
    /// <summary>Equal when every row is: the 60 s status refresh then changes nothing on screen unless a status changed.</summary>
    public bool Equals(StorePickerResults? other) =>
        other is not null
        && Note == other.Note
        && IsOffline == other.IsOffline
        && LastUpdated == other.LastUpdated
        && ShowSeeAll == other.ShowSeeAll
        && Rows.SequenceEqual(other.Rows);

    public override int GetHashCode() => HashCode.Combine(Note, IsOffline, LastUpdated, ShowSeeAll, Rows.Count);

    public Visibility OfflineVisibility => IsOffline ? Visibility.Visible : Visibility.Collapsed;

    public Visibility SeeAllVisibility => ShowSeeAll ? Visibility.Visible : Visibility.Collapsed;
}

/// <summary>
/// One store row in the StorePicker list. Carries its AutomationIds (<c>StorePicker.Store.&lt;storeId&gt;…</c>, ui-contract).
/// US-STORE-01 and US-STORE-03 (name, address, distance, status), US-STORE-02 ("Your store", Order from here, not-accepting reason).
/// </summary>
public sealed record StoreRow(
    Store Store,
    StoreOpenState State,
    string StatusText,
    string? DistanceText,
    bool IsSelected,
    bool CanOrder,
    string? NotAcceptingText,
    string ReadyText,
    string AccessibleName)
{
    public string Name => Store.Name;

    public string Address => Store.Address.FormatSingleLine();

    public string CardId => $"StorePicker.Store.{Store.Id}";

    public string NameId => $"{CardId}.Name";

    public string AddressId => $"{CardId}.Address";

    public string DistanceId => $"{CardId}.Distance";

    public string StatusId => $"{CardId}.Status";

    public string SelectedId => $"{CardId}.Selected";

    public string OrderId => $"{CardId}.OrderFromHere";

    public string NotAcceptingId => $"{CardId}.NotAccepting";

    public Visibility DistanceVisibility => DistanceText is null ? Visibility.Collapsed : Visibility.Visible;

    public Visibility SelectedVisibility => IsSelected ? Visibility.Visible : Visibility.Collapsed;

    public Visibility NotAcceptingVisibility => NotAcceptingText is null ? Visibility.Collapsed : Visibility.Visible;

    public Visibility ReadyVisibility => NotAcceptingText is null ? Visibility.Visible : Visibility.Collapsed;

    public Visibility OpenVisibility => State == StoreOpenState.Open ? Visibility.Visible : Visibility.Collapsed;

    public Visibility ClosingSoonVisibility => State == StoreOpenState.ClosingSoon ? Visibility.Visible : Visibility.Collapsed;

    public Visibility ClosedVisibility => State == StoreOpenState.Closed ? Visibility.Visible : Visibility.Collapsed;

    public static StoreRow Create(StoreWithDistance item, DateTimeOffset now, string? pickupStoreId)
    {
        var store = item.Store;
        var status = StoreHoursRules.GetStatus(store, now);
        var statusText = StoreStatusText.Format(status, StoreHoursRules.ToStoreLocal(store, now));
        // US-STORE-01 S1: "0.2 mi" below 10 mi, "11 mi" from 10 mi, culture-formatted (research R3)
        string? distance = null;
        if (item.DistanceMiles is { } miles)
        {
            var (shown, decimals) = StoreSearchRules.DisplayDistance(miles);
            distance = Strings.Format("StorePicker.Distance.Format", shown.ToString(decimals == 1 ? "0.0" : "0", CultureInfo.CurrentCulture));
        }
        // STORE-FR-006: not-accepting stores show the reason and cannot be chosen
        var check = StoreSelectionRules.Check(store, pickupStoreId, cartLineCount: 0);
        var notAccepting = StoreSelectionRules.IsBlocked(check)
            ? Strings.Format("StorePicker.NotAccepting.Format", store.NotAcceptingOrdersReason ?? string.Empty).Trim()
            : null;
        var isSelected = check == StoreSelectionCheck.AlreadySelected;
        var name = string.Join(", ", new[]
        {
            store.Name,
            isSelected ? Strings.Get("StorePicker.YourStore") : null,
            statusText,
            distance,
            notAccepting,
        }.Where(s => !string.IsNullOrEmpty(s)));

        return new StoreRow(store, status.State, statusText, distance, isSelected, notAccepting is null, notAccepting,
            Strings.Format("StorePicker.Ready.Format", store.AsapEstimateMinutes), name);
    }
}

/// <summary>The inline switch warning (US-STORE-02 S3, STORE-FR-007).</summary>
public sealed record StoreSwitchPrompt(Store Target, string Title, string Message, string KeepText);
