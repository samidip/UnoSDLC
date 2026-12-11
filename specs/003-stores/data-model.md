# Data Model: Store Locator & Pickup Store (003-stores)

**Plan**: [plan.md](plan.md) · All records are C# immutable `record`s in `src/HearthCrumb.Core/Models/` (namespace
`HearthCrumb.Core.Models`). Collections use `IImmutableList<T>`. Names follow the
[glossary](../../sdlc/01-requirements/glossary.md).

**Owned here**: `Store`, `StoreAddress`, `StoreAmenity`, `GeoPoint`, `OpeningHours`, `SpecialHours`,
`PickupStoreSelection`, and the derived/message records listed below.
**Referenced, not defined**:
- `Cart` (line count only, for the switch warning): defined in specs/004-cart/data-model.md
- `Profile` (preferred store): defined in specs/006-customer-account/data-model.md
- `StoreAvailability`: defined in specs/002-menu/data-model.md
- `PickupSlot`: defined in specs/005-order/data-model.md (it uses `StoreHoursRules.IsOpenAt`)

## Entities

### GeoPoint (`Store.cs`)

| Field | Type | Validation |
|---|---|---|
| `Latitude` | `double` | −90..90 |
| `Longitude` | `double` | −180..180 |

Value record. It is used for store coordinates, the device position, and the geocoded search origin. A device
`GeoPoint` is never serialized to the server (NFR-SEC-05).

### Store (`Store.cs`)

| Field | Type | Validation / notes | FR |
|---|---|---|---|
| `Id` | `string` | Slug, `^[a-z0-9-]{3,40}$`, unique (e.g., `elm-street`). Used in AutomationIds | — |
| `Name` | `string` | 1–60 chars | FR-001, FR-003 |
| `Address` | `StoreAddress` | required | FR-001, FR-008 |
| `Location` | `GeoPoint` | required | FR-001, FR-010 |
| `Phone` | `string` | E.164 (`^\+1\d{10}$` for US, D-11) | FR-008, FR-009 |
| `TimeZoneId` | `string` | IANA id. Must resolve with `TimeZoneInfo.FindSystemTimeZoneById` | FR-004 |
| `PhotoUrl` | `Uri?` | https only. Null shows a themed placeholder | FR-008 |
| `Amenities` | `StoreAmenity` | `[Flags]` enum | FR-008 |
| `WeeklyHours` | `IImmutableList<OpeningHours>` | Exactly 7 entries, one per `DayOfWeek` | FR-004, FR-008 |
| `SpecialHours` | `IImmutableList<SpecialHours>` | At most one per `Date`. The API sends the next 30 days | FR-004, FR-008 |
| `IsAcceptingOrders` | `bool` | | FR-006 |
| `NotAcceptingOrdersReason` | `string?` | Required, 1–120 chars, when `IsAcceptingOrders == false` | FR-006 |
| `AsapEstimateMinutes` | `int` | 5–120. Consumed by 001 and 005 | — |
| `TaxRate` | `decimal` | 0–0.15, the combined sales-tax rate for the store location. Consumed by 004 for the estimated tax (IC-03) | — |
| `IsActive` | `bool` | `false` = deactivated (edge case). Inactive stores are excluded from lists | edge case |

### StoreAddress (`Store.cs`)

`Line1` (required), `Line2?`, `City` (required), `Region` (2-letter state), `PostalCode` (`^\d{5}$`), `Country`
(`"US"`). A `FormatSingleLine()` helper produces the text used for directions (FR-009) and search matching (FR-003).

### StoreAmenity (`Store.cs`)

`[Flags] enum StoreAmenity { None = 0, Seating = 1, WiFi = 2, Parking = 4, AccessibleEntrance = 8 }` (US-STORE-04
S1). AutomationId keys: `seating`, `wifi`, `parking`, `accessible-entrance`.

### OpeningHours (`OpeningHours.cs`)

| Field | Type | Rule |
|---|---|---|
| `Day` | `DayOfWeek` | |
| `Opens` | `TimeOnly?` | Both null = closed all day |
| `Closes` | `TimeOnly?` | `Closes <= Opens` means the interval **spans midnight** into the next day. `Opens == Closes` is invalid |

### SpecialHours (`OpeningHours.cs`)

| Field | Type | Rule |
|---|---|---|
| `Date` | `DateOnly` | Store-local date. It overrides `WeeklyHours` for that date only |
| `IsClosed` | `bool` | `true` → `Opens`/`Closes` must be null |
| `Opens`, `Closes` | `TimeOnly?` | Required when not closed. May span midnight (same rule as above) |
| `Reason` | `string` | 1–60 chars, e.g., "Christmas Day" (shown in FR-008) |

### PickupStoreSelection (`PickupStoreSelection.cs`)

| Field | Type | Notes |
|---|---|---|
| `StoreId` | `string` | References `Store.Id` |
| `SelectedAt` | `DateTimeOffset` | UTC. Used for last-write-wins sync (research R9) |
| `Source` | `PickupStoreSelectionSource` | `Device`, `Account` (restored from `Profile`) |

**State** (owned by `IPickupStoreService`):

```text
None ──SetPickupStoreAsync──▶ Selected(store)
Selected ──SetPickupStoreAsync(other)──▶ Selected(other)        [publishes PickupStoreChangedMessage, Reason=UserChoice]
Selected ──RestoreAsync: store missing or !IsActive──▶ None     [publishes Reason=StoreDeactivated]
Selected ──sign-in reconcile (account newer)──▶ Selected(acct)  [publishes Reason=AccountSync]
```

Persisted to `IOfflineCache` key `pickup-store-selection` (STORE-FR-005).

### PickupStoreChangedMessage (`PickupStoreSelection.cs`)

The cross-spec message contract, published through CommunityToolkit.Mvvm `IMessenger` (`WeakReferenceMessenger`,
default channel) **after** the selection is persisted. Every Pickup Store change also publishes
`EntityMessage<PickupStoreSelection>` (`EntityChange.Updated`, or `Deleted` on deactivation), so MVUX models can
`.Observe(...)` it per the foundation convention.

```csharp
public sealed record PickupStoreChangedMessage(
    string? PreviousStoreId,          // null on first selection
    string? NewStoreId,               // null when cleared (StoreDeactivated)
    PickupStoreChangeReason Reason,   // UserChoice | AccountSync | StoreDeactivated
    DateTimeOffset ChangedAt);        // UTC, from IClock
```

| Consumer | Reaction |
|---|---|
| 004 Cart (US-CART-04) | If the Cart is non-empty and `PreviousStoreId != NewStoreId`, revalidate the Cart for `NewStoreId` (STORE-FR-007). If `NewStoreId` is null, keep the lines and mark the Cart as needing a store |
| 002 Menu, 001 Home | Reload availability and content for `NewStoreId` |
| `StoreChip` hosts | Update the chip label, or show the needs-attention state when null |

## Derived records (not persisted)

| Record (file) | Fields | Produced by |
|---|---|---|
| `StoreStatus` (`StoreStatus.cs`) | `State: StoreOpenState { Open, ClosingSoon, Closed }`, `ClosesAtLocal: DateTime?`, `NextOpenLocal: DateTime?`, `IsSpecialHours: bool`, `SpecialHoursReason: string?` | `StoreHoursRules.GetStatus` |
| `StoreDayHours` (`StoreStatus.cs`) | `Date: DateOnly`, `Day: DayOfWeek`, `Opens: TimeOnly?`, `Closes: TimeOnly?`, `IsToday: bool`, `Special: SpecialHours?` | `StoreHoursRules.GetWeek` |
| `StoreCatalog` (`StoreSearch.cs`) | `Stores: IImmutableList<Store>`, `RetrievedAt: DateTimeOffset`, `IsFromCache: bool` | `IStoreService.GetStoresAsync` (FR-011) |
| `StoreWithDistance` (`StoreSearch.cs`) | `Store`, `DistanceMiles: double?` | `StoreSearchRules` |
| `StoreSearchResult` (`StoreSearch.cs`) | `Query: string?`, `Origin: GeoPoint?`, `OriginLabel: string?`, `Outcome: StoreSearchOutcome { Nearby, PlaceMatches, NameMatches, NoMatches, NoneNearby, All }`, `Stores: IImmutableList<StoreWithDistance>` | `StoreSearchRules` |
| `PickupStoreRestoreResult` (`PickupStoreSelection.cs`) | enum `Restored, NoneSaved, StoreDeactivated` | `IPickupStoreService.RestoreAsync` |
| `PickupStoreChangeReason`, `PickupStoreSelectionSource` (`PickupStoreSelection.cs`) | enums `UserChoice, AccountSync, StoreDeactivated` / `Device, Account` | `IPickupStoreService` |
| `LocationPermission` (`LocationPermission.cs`) | enum `NotDetermined, Granted, Denied, ServicesOff, Unsupported` | `ILocationService` |
| `StoreSelectionCheck` (`StoreSelectionRules.cs`) | enum `Allowed, NotAcceptingOrders, Inactive, RequiresSwitchWarning, AlreadySelected` | `StoreSelectionRules.Check` |

## Rule classes (`src/HearthCrumb.Core/Rules/`)

All rules are static and pure. They take `DateTimeOffset nowUtc` (from `IClock`) instead of reading the clock.

| Class / method | Behavior | FR / SC |
|---|---|---|
| `StoreHoursRules.GetEffectiveInterval(store, DateOnly localDate)` | Special Hours for the date override weekly hours. Returns null when closed | FR-004 |
| `StoreHoursRules.GetStatus(store, nowUtc)` | Converts to store-local time. Open if inside today's interval **or** inside yesterday's interval that spans midnight. `ClosingSoon` when `0 < closes − now ≤ 30 min`. When Closed, `NextOpenLocal` = the earliest future opening, searched up to 14 days ahead (null = "Closed until further notice") | FR-004, SC-STORE-004 |
| `StoreHoursRules.IsOpenAt(store, instantUtc)` | True when the instant falls in an effective interval. Used by 005 | SC-STORE-003 |
| `StoreHoursRules.GetWeek(store, nowUtc)` | 7 `StoreDayHours` rows starting from today (store-local), with `IsToday` on the first row | FR-008 |
| `StoreHoursRules.GetUpcomingSpecialHours(store, nowUtc, days = 14)` | Special Hours where `today ≤ Date < today + 14`, ascending | FR-008 |
| `StoreSearchRules.DistanceMiles(a, b)` | Haversine, R = 3958.8 mi | FR-001 |
| `StoreSearchRules.SortByDistance(stores, origin)` | Active stores only. Ascending distance, ties by name. Outcome `NoneNearby` + alphabetical list when min distance > 50 mi | FR-001, edge case |
| `StoreSearchRules.Merge(stores, query, origin, nameMatchIds)` | Place → distance sort. Else name matches (prefix rank, then name). Else `NoMatches` + all, alphabetical | FR-003 |
| `StoreSearchRules.MatchLocally(stores, query)` | Offline: case-insensitive contains on name, city, postal code | FR-003, FR-011 |
| `StoreSearchRules.All(stores)` | All active stores, alphabetical ("See all stores") | US-STORE-03 S3 |
| `StoreSelectionRules.Check(store, currentStoreId, cartLineCount)` | `Inactive` / `NotAcceptingOrders` (with reason) block selection. A different store with `cartLineCount > 0` → `RequiresSwitchWarning`. Same store → `AlreadySelected` | FR-006, FR-007 |
| `StoreLinkRules.DirectionsUri(store, LinkTarget)` / `CallUri(store)` | URIs per research R7 | FR-009 |

## Services (signatures, in `src/HearthCrumb.Core/Services/`)

```csharp
public interface IStoreService                       // owner 003
{
    ValueTask<StoreCatalog> GetStoresAsync(CancellationToken ct);              // FR-011: cache-first, refresh when online
    ValueTask<Store?> GetStoreAsync(string storeId, CancellationToken ct);
    ValueTask<StoreSearchResult> SearchAsync(string query, CancellationToken ct); // FR-003: /stores/search, local fallback offline
}

public interface IPickupStoreService                 // owner 003
{
    PickupStoreSelection? Current { get; }
    ValueTask<Store?> GetPickupStoreAsync(CancellationToken ct);
    ValueTask<PickupStoreRestoreResult> RestoreAsync(CancellationToken ct);   // Restored | NoneSaved | StoreDeactivated
    ValueTask SetPickupStoreAsync(Store store, CancellationToken ct);         // FR-005; throws StoreNotSelectableException (FR-006)
}

public interface ILocationService                    // owner 003, platform seam (FCR-02)
{
    bool DeniedThisSession { get; }
    GeoPoint? LastKnownPosition { get; }
    ValueTask<LocationPermission> CheckPermissionAsync(CancellationToken ct);   // never prompts
    ValueTask<LocationPermission> RequestPermissionAsync(CancellationToken ct); // OS prompt; no-op if DeniedThisSession
    ValueTask<GeoPoint?> GetCurrentPositionAsync(CancellationToken ct);         // 10 s timeout → null
}
```

## Seed data (`src/HearthCrumb.Data/Mock/Seed/stores.json`)

12 stores, all `America/Los_Angeles` (the code does not assume a single zone). Ids:

| Id | Purpose in tests |
|---|---|
| `elm-street` | Downtown (98101). US-STORE-02 Independent Test |
| `pike-place` | Regular hours 07:00–18:00 ("Open until 6pm") |
| `capitol-hill` | Fri/Sat 07:00–01:00 (spans midnight) |
| `ballard` | Closed all day Sunday |
| `fremont` | Special Hours: closed 2026-12-21..23 "Renovation" |
| `queen-anne` | `IsAcceptingOrders=false`, reason "Oven maintenance: back tomorrow" (US-STORE-02 S4) |
| `university-district` | Closes 15:00 (closing-soon checks at 14:35) |
| `west-seattle` | Normal hours |
| `bellevue` | 98004 |
| `kirkland` | Normal hours |
| `redmond` | Normal hours |
| `tacoma-proctor` | ~33 mi from downtown |

Every store has Special Hours for 2026-12-24 (07:00–14:00, "Christmas Eve"), 2026-12-25 (closed, "Christmas
Day"), and 2027-01-01 (closed, "New Year's Day"). `places.json` maps ZIPs and cities (98101, 98103, 98004, 98033,
98402, Seattle, Bellevue, Kirkland, Tacoma, plus 99201 Spokane > 50 mi) to `GeoPoint`s.
