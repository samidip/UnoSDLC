# Data Model: Home & Discovery (001-home)

**Plan**: [plan.md](plan.md) · Conventions: [foundation plan](../../sdlc/02-planning/foundation/plan.md#conventions). All records are C# immutable `record`s in `src/HearthCrumb.Core/Models/`. Names follow the [glossary](../../sdlc/01-requirements/glossary.md).

## Owned entities (persisted by the back-office, API `/content/*`)

### FeaturedPlacement: `Models/FeaturedPlacement.cs`

Says which Menu Item is featured on Home, where, and when.

| Field | Type | Rules |
|---|---|---|
| `Id` | `string` | Required, unique, slug (`[a-z0-9-]+`) |
| `MenuItemId` | `string` | Required. References `MenuItem.Id` (defined in specs/002-menu/data-model.md) |
| `StoreId` | `string?` | `null` = chain-wide. Otherwise references `Store.Id` (defined in specs/003-stores/data-model.md) |
| `Priority` | `int` | 1..100. Lower number = shown first (HOME-FR-001) |
| `StartsAt` | `DateTimeOffset` | Required. Active when `StartsAt ≤ now` |
| `EndsAt` | `DateTimeOffset` | Required. `EndsAt > StartsAt`. Active when `now < EndsAt` |

Validation failures, for example `EndsAt ≤ StartsAt`, cause the placement to be **dropped and logged**. They never throw, because content errors must not break Home (HOME-FR-010).

### Announcement: `Models/Announcement.cs`

| Field | Type | Rules |
|---|---|---|
| `Id` | `string` | Required, unique slug |
| `Title` | `string` | Required, 1–60 chars |
| `Body` | `string` | Required, 1–200 chars (the "short text") |
| `ImageUrl` | `Uri?` | Optional, absolute https |
| `Link` | `AnnouncementLink?` | Optional (US-HOME-04 S2) |
| `StoreIds` | `IImmutableList<string>?` | `null` = all stores. Otherwise shown only when the Pickup Store is in the list |
| `StartsAt` | `DateTimeOffset` | Required |
| `EndsAt` | `DateTimeOffset` | Required, `> StartsAt` (HOME-FR-008, US-HOME-04 S4) |
| `IsDismissible` | `bool` | Default `true` (HOME-FR-008) |

`AnnouncementLink(AnnouncementLinkType Type, string Target)`:

| `AnnouncementLinkType` | `Target` | Opens |
|---|---|---|
| `MenuItem` | `MenuItem.Id` | `ItemDetail` |
| `Category` | `Category.Id` | `Menu` with that `Category` |
| `Store` | `Store.Id` | `StoreDetail` |
| `Url` | absolute https URL | external browser via `ILauncherService` |

An invalid link (empty target, or a non-https Url) is treated as no link. The Announcement is still shown.

### CachedContent&lt;T&gt;: `Models/CachedContent.cs`

`CachedContent<T>(T Value, DateTimeOffset LastUpdated, bool IsFromCache)` is the return wrapper for `IContentService` (HOME-FR-011). It is replaced by the foundation `Cached<T>` if FCR-01 is accepted.

### Device-local state (not sent to the back-office)

| Key (`IOfflineCache`) | Value | Rule |
|---|---|---|
| `home.dismissed-announcements` | `IImmutableSet<string>` of Announcement ids | Added on dismiss. Pruned of expired ids on write (HOME-FR-008) |
| `home.featured.<storeId\|chain>` | `IImmutableList<FeaturedPlacement>` | Last successful fetch + timestamp (HOME-FR-011) |
| `home.announcements.<storeId\|chain>` | `IImmutableList<Announcement>` | Same as above |

## Presentation records (derived, not persisted)

Rules produce these records and `HomeModel` binds them.

| Record | File | Fields |
|---|---|---|
| `HomeFeaturedItem` | `Models/HomeFeaturedItem.cs` | `MenuItemId`, `Name`, `ImageUrl` (`Uri?`), `Price` (`Money?`, null when no store), `Availability` (`Availability?`, null when no store), `AvailableFrom` (`TimeOnly?`), `IsChainWide` (`bool`) |
| `HomeStoreSummary` | `Models/HomeStoreSummary.cs` | `StoreId?`, `StoreName?`, `Mode` (`StartOrderMode`), `IsOpen`, `AsapEstimate` (`TimeSpan?`), `NextOpening` (`DateTimeOffset?`), `UnavailableReason` (`string?`) |
| `StartOrderMode` (enum) | same file | `NoStore`, `Asap`, `Scheduled`, `Unavailable` |
| `LastOrderSummary` | `Models/LastOrderSummary.cs` | `OrderId`, `PlacedAt` (`DateTimeOffset`), `Lines` (`IImmutableList<string>`, ≤ 3, as `"{qty}× {name}"`), `MoreCount` (`int`), `Total` (`Money`) |
| `HomeGreeting` | `Models/HomeGreeting.cs` | `TimeOfDay` (`Morning`/`Afternoon`/`Evening`), `FirstName`, `Points` (`int?`), `NextRewardThreshold` (`int?`), `ProgressToNext` (`double?`, 0..1) |

## Consumed entities (defined elsewhere)

- `MenuItem`, `Category`, `Availability`, `StoreAvailability`: defined in specs/002-menu/data-model.md
- `Store`, `OpeningHours`, `SpecialHours`, `PickupStoreSelection`: defined in specs/003-stores/data-model.md (Home reads name, time zone, accepting-orders flag + reason, ASAP estimate)
- `CartRevalidationResult`: defined in specs/004-cart/data-model.md
- `Order`, `OrderLine`, `OrderStatus`: defined in specs/005-order/data-model.md
- `Member`, `Profile`, `LoyaltyAccount`, `Reward`: defined in specs/006-customer-account/data-model.md
- `Money`: foundation (F012)

## Relationships

```text
FeaturedPlacement *──1 MenuItem (002)          FeaturedPlacement *──0..1 Store (003)  (null = chain-wide)
Announcement      *──0..* Store (003)          Announcement 1──0..1 AnnouncementLink → MenuItem | Category | Store | Url
HomeFeaturedItem  ← FeaturedPlacement × MenuItem × StoreAvailability
HomeStoreSummary  ← PickupStoreSelection × Store × StoreHoursRules (003) × IClock
LastOrderSummary  ← Order (005)              HomeGreeting ← Profile × LoyaltyAccount (006) × IClock
```

## State transitions

**Announcement visibility** (per device):
`Scheduled (now < StartsAt)` → `Active` → `Expired (now ≥ EndsAt)`. From `Active`, dismissing moves it to `Dismissed`, but only if `IsDismissible`. `Dismissed` is terminal on that device.

**Home store card (`StartOrderMode`)**:
`NoStore` → (store chosen) → `Asap` ⇄ `Scheduled` (as `IClock` crosses opening and closing times, re-evaluated every 5 min). Either state → `Unavailable` when the store stops accepting orders. `Unavailable` → `Asap`/`Scheduled` when it resumes, or when the customer chooses another store.

## Core rules (`src/HearthCrumb.Core/Rules/`)

All rules are pure static methods. Time comes in as an argument, never from `DateTime.Now`. Each method carries its `// HOME-FR-NNN` comments.

| Class | Method (indicative) | Enforces |
|---|---|---|
| `FeaturedRules` | `SelectForStore(placements, menuItems, availability, storeId, now) → IImmutableList<HomeFeaturedItem>`: active window; store-specific before chain-wide at equal priority; order by `Priority` then `StartsAt` desc; dedupe by `MenuItemId`; drop items missing from the store menu; drop `SoldOut`/`NotOffered`; take 8 | HOME-FR-001, HOME-FR-002 |
| | `SelectChainWide(placements, menuItems, now)`: `StoreId == null` only; `Price`/`Availability` null; take 8 | HOME-FR-003 |
| `HomeStoreRules` | `Summarize(Store?, now) → HomeStoreSummary`: null → `NoStore`; not accepting orders → `Unavailable` + reason; open (via `StoreHoursRules`, 003) → `Asap` + estimate; closed → `Scheduled` + next opening | HOME-FR-004, HOME-FR-005, HOME-FR-006 |
| `LastOrderSummaryRules` | `Summarize(IReadOnlyList<Order>) → LastOrderSummary?`: most recent by placed time, excluding `Cancelled`; null when none; first 3 lines + `MoreCount` | HOME-FR-007 |
| `AnnouncementRules` | `SelectActive(announcements, storeId, dismissedIds, now)`: valid, `StartsAt ≤ now < EndsAt`, store scope, not dismissed (when dismissible), `StartsAt` desc, take 3. `IsValid(Announcement)` | HOME-FR-008 |
| `GreetingRules` | `ForMember(firstName, localTime, LoyaltyAccount?) → HomeGreeting`: time-of-day bands; points + next tier via `LoyaltyRules` (006, D-10) | HOME-FR-009 |

HOME-FR-010 and HOME-FR-011 are enforced in `HomeModel` (separate feeds) and in the `IContentService` implementations (cache-through), not in Core rules.

## Service: `IContentService` (`src/HearthCrumb.Core/Services/IContentService.cs`, owner 001)

```csharp
public interface IContentService
{
    ValueTask<CachedContent<IImmutableList<FeaturedPlacement>>> GetFeaturedPlacementsAsync(string? storeId, CancellationToken ct); // HOME-FR-001/003/011
    ValueTask<CachedContent<IImmutableList<Announcement>>> GetAnnouncementsAsync(string? storeId, CancellationToken ct);         // HOME-FR-008/011
    ValueTask<IImmutableSet<string>> GetDismissedAnnouncementIdsAsync(CancellationToken ct);                                     // HOME-FR-008
    ValueTask DismissAnnouncementAsync(string announcementId, CancellationToken ct);                                             // HOME-FR-008
}
```

`MockContentService` reads `Mock/Seed/content.json` and honors `IMockControl.SetOffline` and `SetNow`. When offline, it returns the cached copy with `IsFromCache = true`, or throws if there is no cache. `ApiContentService` calls the Kiota client generated from [contracts/home-api.yaml](contracts/home-api.yaml).
