---
description: "Task list: 001-home Home & Discovery (F-03)"
---

# Tasks: Home & Discovery

**Input**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)
**Prerequisites**: Foundation F001–F038 complete ([foundation tasks](../../sdlc/02-planning/foundation/tasks.md)). Conventions and folders come from the [foundation plan](../../sdlc/02-planning/foundation/plan.md).

**Tests**: Mandatory (constitution V). Write each story's tests first and confirm they fail before implementing.
UI tests use AutomationIds from [ui-contract.md](contracts/ui-contract.md) and seed state through DevPanel (`IMockControl`).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: can run in parallel (different files, no dependency on incomplete tasks)
- **[USn]**: user story n of spec.md (US1 = US-HOME-01 … US5 = US-HOME-05)

---

## Phase 1: Setup

**Purpose**: Feature-specific setup only (solution, shell, DI, and test projects already exist from the foundation).

- [ ] T001 Add `Features:HomeReorder`, `Features:HomeAnnouncements`, `Features:HomeRewards` (false in src/HearthCrumb/appsettings.json, true in src/HearthCrumb/appsettings.development.json) and bind them to a `HomeOptions` record in src/HearthCrumb/Presentation/Home/HomeOptions.cs
- [ ] T002 [P] Append the paths and schemas of specs/001-home/contracts/home-api.yaml to src/HearthCrumb.Data/Api/openapi.yaml and regenerate the Kiota client with src/HearthCrumb.Data/Api/generate.sh
- [ ] T003 [P] Create `HomeUiTestBase` (launch app, open DevPanel, helpers `ResetDeviceState()`, `ChooseStore(id)`, `SignInAs(member)`, `SetNow(t)`, `SetOffline(b)`, `SetAvailability(...)`, return to `Main.Tab.Home`) in tests/HearthCrumb.UITests/Home/HomeUiTestBase.cs

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Owned models, `IContentService`, mocks, seed data, the Home route and page skeleton. Every story builds on these.

- [ ] T004 [P] Create `FeaturedPlacement` record (Id, MenuItemId, StoreId?, Priority, StartsAt, EndsAt) per data-model.md in src/HearthCrumb.Core/Models/FeaturedPlacement.cs
- [ ] T005 [P] Create `Announcement`, `AnnouncementLink`, `AnnouncementLinkType` records per data-model.md in src/HearthCrumb.Core/Models/Announcement.cs
- [ ] T006 [P] Create `CachedContent<T>(T Value, DateTimeOffset LastUpdated, bool IsFromCache)` (see FCR-01) in src/HearthCrumb.Core/Models/CachedContent.cs
- [ ] T007 Fill `IContentService` signatures (GetFeaturedPlacementsAsync, GetAnnouncementsAsync, GetDismissedAnnouncementIdsAsync, DismissAnnouncementAsync) with `// HOME-FR-001/003/008/011` refs in src/HearthCrumb.Core/Services/IContentService.cs
- [ ] T008 [P] Add the 12 `home_*` constants from contracts/ui-contract.md, each with an SC/story ref comment, in src/HearthCrumb.Core/Telemetry/TelemetryEvents.cs
- [ ] T009 [P] Author seed content per quickstart.md §2 in src/HearthCrumb.Data/Mock/Seed/content.json: 10 chain-wide placements, 2 Elm Street placements, and 5 announcements. Start dates in descending order: gingerbread-launch, winter-menu, holiday-hours, oat-milk-week. thanksgiving-preorder ended 2026-11-28
- [ ] T010 [P] Write MockContentService tests in tests/HearthCrumb.Data.Tests/Home/MockContentServiceTests.cs:
  - chain-only when storeId is null
  - store + chain when storeId is set
  - writes the cache when online
  - returns the cached copy with IsFromCache when `SetOffline(true)`
  - throws when offline with no cache
- [ ] T011 [P] Write contract tests in tests/HearthCrumb.Data.Tests/Home/ContentContractTests.cs: the examples in home-api.yaml deserialize into Core records through the ApiContentService mapping, and unknown link types map to "no link"
- [ ] T012 Implement `MockContentService : IContentService` (seed via SeedLoader, IClock, IConnectivity, cache-through on IOfflineCache keys `home.featured.*` and `home.announcements.*`) in src/HearthCrumb.Data/Mock/MockContentService.cs
- [ ] T013 Implement `ApiContentService : IContentService` (Kiota client, ETag/304, the same cache-through and offline fallback as T012) in src/HearthCrumb.Data/Api/ApiContentService.cs
- [ ] T014 Register `IContentService` for both data modes in src/HearthCrumb.Data/ServiceCollectionExtensions.cs
- [ ] T015 Create the `HomeModel` partial record in src/HearthCrumb/Presentation/Home/HomeModel.cs:
  - DI: IContentService, IPickupStoreService, IStoreService, IMenuService, IAvailabilityService, INavigator, ITelemetry, IClock, IMessenger, IOptions<HomeOptions>
  - `IState<PickupStoreSelection?> PickupStore`, subscribed with `messenger.Observe(PickupStore, _ => "current")` (research R-04)
  - `IFeed<DateTimeOffset?> LastUpdated` for the OfflineBanner (HOME-FR-011)
- [ ] T016 Create the `HomePage` skeleton in src/HearthCrumb/Presentation/Home/HomePage.xaml:
  - `ScrollViewer` with `RefreshContainer`
  - root `Grid` with `{utu:Responsive}` columns per ui-contract.md (single column at Compact/Medium, 1*/2* at Expanded)
  - `OfflineBanner` (`Home.OfflineBanner`)
  - five empty section placeholders with their `Home.<Section>Section` AutomationIds
  - `Home.Page` on the root
- [ ] T017 Implement `RegisterHomeRoutes`: `ViewMap<HomePage, HomeModel>` as the default `Home` route nested under `Main`, reachable by deep link `/Main/Home` without sign-in, in src/HearthCrumb/Presentation/Home/HomeRoutes.cs

**Checkpoint**: The app shows an empty Home with an offline banner in mock mode. IContentService tests are green.

---

## Phase 3: User Story 1 - See what's fresh today at my store (Priority: P1) US-HOME-01 🎯 MVP

**Goal**: Show up to 8 featured items for the Pickup Store, or chain-wide items when no store is set. Tapping an item opens ItemDetail.
**Independent Test**: With Elm Street selected, featured items show photo, name, price and availability. Selecting one opens its ItemDetail.
**Cross-spec**: needs `IMenuService`, `IAvailabilityService` and the `ItemDetail` route (002, WI-MENU-04), plus `IPickupStoreService` (003, WI-STORE-02).

### Tests for User Story 1 ⚠️ write first

- [ ] T018 [P] [US1] Write `FeaturedRulesTests` in tests/HearthCrumb.Core.Tests/Home/FeaturedRulesTests.cs, covering:
  - limit of 8
  - priority order
  - store-specific placement first at equal priority
  - dedupe by MenuItemId
  - StartsAt inclusive, EndsAt exclusive
  - SoldOut and NotOffered dropped with backfill (HOME-FR-002)
  - items missing from the store menu dropped
  - chain-wide selection has null Price and Availability (HOME-FR-003)
  - empty result when nothing qualifies
- [ ] T019 [P] [US1] Write UI tests in tests/HearthCrumb.UITests/Home/US_HOME_01Tests.cs:
  - `US_HOME_01_S1_ShowsUpToEightFeaturedWithPhotoNamePriceAvailability`
  - `US_HOME_01_S2_SoldOutItemIsNotShownAsOrderable`
  - `US_HOME_01_S3_NoStoreShowsChainWideWithoutPriceAndChooseStorePrompt`
  - `US_HOME_01_S4_SelectingFeaturedOpensItemDetail`
  - `US_HOME_01_Edge_NoFeaturedShowsTopCategories`

### Implementation for User Story 1

- [ ] T020 [P] [US1] Create the `HomeFeaturedItem` record per data-model.md in src/HearthCrumb.Core/Models/HomeFeaturedItem.cs
- [ ] T021 [US1] Implement `FeaturedRules.SelectForStore` (`// HOME-FR-001`, `// HOME-FR-002`) and `FeaturedRules.SelectChainWide` (`// HOME-FR-003`) in src/HearthCrumb.Core/Rules/FeaturedRules.cs
- [ ] T022 [US1] Add to HomeModel in src/HearthCrumb/Presentation/Home/HomeModel.cs:
  - `IListFeed<HomeFeaturedItem> Featured`, derived from PickupStore + IContentService + IMenuService + the availability change stream, using `SelectAsync(...).AsListFeed()`
  - `IListFeed<Category> TopCategories` (first 4) for the None state
  - `SelectFeatured(HomeFeaturedItem)`: resolves the `MenuItem`, then `NavigateDataAsync` to ItemDetail
  - `SelectCategory(Category)`
  - `ChooseStore`: StorePicker for result
  - telemetry `home_content_shown` (first Value only), `home_featured_selected`, `home_section_failed`
- [ ] T023 [US1] Build the featured section in src/HearthCrumb/Presentation/Home/HomePage.xaml:
  - `mvux:FeedView` `Home.FeaturedSection` with the shared templates and `Home.Featured.Retry`
  - `ItemsRepeater` + `UniformGridLayout` with columns `{utu:Responsive Narrow=2, Normal=3, Wide=4}`
  - `utu:CardContentControl` `ElevatedCardContentControlStyle` items with `utu:CommandExtensions.Command`
  - `PriceText` and `AvailabilityChip`, shown only when a store is set
  - AutomationIds `Home.Featured.Item.<id>[.Image|.Name|.Price|.Availability]` and a card `AutomationProperties.Name` sentence
  - NoneTemplate with `Home.TopCategories.Item.<id>`
  - `Home.ChooseStorePrompt` when no store is set
- [ ] T024 [P] [US1] Add the US1 strings (`Home.Featured.Header.Text`, `Home.ChooseStorePrompt.*`, `Home.TopCategories.Header.Text`, `Home.Featured.Item.AutomationName.Format`) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T025 [US1] Verify US-HOME-01 S1–S4 and the no-featured edge case with the Uno App MCP on Desktop, WebAssembly and Android per quickstart.md: uno_app_start, find `Home.Featured.Item.*`, tap, screenshot at compact and expanded widths. Fix issues in src/HearthCrumb/Presentation/Home/HomePage.xaml

**Checkpoint**: US-HOME-01 works on its own. This is the MVP slice for WI-HOME-01.

---

## Phase 4: User Story 2 - Start an order in one step (Priority: P1) US-HOME-02

**Goal**: A store card shows the name, open/closed state, and ASAP estimate or next opening. There is one primary "Start order" action, and the Pickup Store can be changed from Home.
**Independent Test**: "Start order" opens the Menu for the selected store. With no store set, StorePicker opens first and then the Menu.
**Cross-spec**: needs `IStoreService`, `StoreHoursRules`, and `StorePicker` with `ResultDataViewMap` → `Store` (003, US-STORE-02); `Menu` route (002). Scheduled checkout for a closed store completes only once US-ORDER-03 ships (005, I5).

### Tests for User Story 2 ⚠️ write first

- [ ] T026 [P] [US2] Write `HomeStoreRulesTests` in tests/HearthCrumb.Core.Tests/Home/HomeStoreRulesTests.cs, covering:
  - null store → `NoStore`
  - open store → `Asap` with estimate
  - closed store → `Scheduled` with next opening, including across midnight and Special Hours
  - not accepting orders → `Unavailable` with reason
  - opening/closing boundary minutes
- [ ] T027 [P] [US2] Write UI tests in tests/HearthCrumb.UITests/Home/US_HOME_02Tests.cs:
  - `US_HOME_02_S1_OpenStoreShowsNameStatusAndAsapEstimate`
  - `US_HOME_02_S2_StartOrderOpensMenuForPickupStore`
  - `US_HOME_02_S3_NoStoreStartOrderRoutesThroughStorePickerToMenu`
  - `US_HOME_02_S4_ClosedStoreShowsNextOpeningAndSchedulePickup`
  - `US_HOME_02_S5_SelectingStoreNameOpensStorePicker`
  - `US_HOME_02_Edge_UnavailableStoreShowsReasonAndChooseAnother`

### Implementation for User Story 2

- [ ] T028 [P] [US2] Create the `HomeStoreSummary` record and the `StartOrderMode` enum per data-model.md in src/HearthCrumb.Core/Models/HomeStoreSummary.cs
- [ ] T029 [US2] Implement `HomeStoreRules.Summarize(Store?, DateTimeOffset now)` using `StoreHoursRules` (003) with `// HOME-FR-004`, `// HOME-FR-005`, `// HOME-FR-006` in src/HearthCrumb.Core/Rules/HomeStoreRules.cs
- [ ] T030 [US2] Add to HomeModel in src/HearthCrumb/Presentation/Home/HomeModel.cs:
  - `IFeed<HomeStoreSummary> StoreSummary` = `Feed.Combine(PickupStore, Tick)` (Tick from IClock: immediately, then every 5 min; research R-05)
  - `StartOrder` command: `Menu`; or `NavigateRouteForResultAsync<Store>("StorePicker")` and then `Menu`
  - `ChangeStore` command
  - telemetry `home_order_started`, `home_storepicker_opened`, `home_store_status_shown`
- [ ] T031 [US2] Build the store section in src/HearthCrumb/Presentation/Home/HomePage.xaml:
  - FeedView `Home.StoreSection`
  - `CardContentControl` (Filled) containing `Home.Store` (button, store name, min 44×44), `Home.Store.Status` (text + icon), `Home.Store.Estimate` or `Home.Store.NextOpening`
  - `Home.Store.UnavailableReason` + `Home.Store.ChooseAnother`
  - `Home.StartOrder` (`FilledButtonStyle`, label per `Mode`, `HorizontalAlignment` Stretch at Compact via Responsive)
  - `Home.Store.Retry`
- [ ] T032 [P] [US2] Add the US2 strings (`Home.StartOrder.*`, `Home.Store.Status.*`, `Home.Store.Estimate.Format`, `Home.Store.NextOpening.Format`, `Home.Store.ChooseAnother.Content`, `Home.Store.AutomationName.Format`) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T033 [US2] Verify US-HOME-02 S1–S5 and the offline and unavailable-store edge cases with the Uno App MCP on Desktop, WebAssembly and Android per quickstart.md, using SetNow for the closed state and screenshots at compact and expanded widths, in src/HearthCrumb/Presentation/Home/HomePage.xaml

**Checkpoint**: US-HOME-01 and US-HOME-02 both work. This completes R1 Home (I3).

---

## Phase 5: User Story 3 - Reorder my usual from Home (Priority: P2) US-HOME-03

**Goal**: A Member sees their last order and can "Order again" into the Cart. Guests and Members with no orders see nothing in its place.
**Independent Test**: A Member with past orders sees the "Your last order" card. "Order again" fills the Cart through Reorder.
**Cross-spec**: needs the most recent Order and Reorder from `IOrderService` (005, US-ORDER-05), the `Cart` route (004), and `IAuthService` (006, US-ACCT-02).

### Tests for User Story 3 ⚠️ write first

- [ ] T034 [P] [US3] Write `LastOrderSummaryRulesTests` in tests/HearthCrumb.Core.Tests/Home/LastOrderSummaryRulesTests.cs, covering:
  - picks the most recent order
  - skips Cancelled orders
  - exactly 3 lines → MoreCount 0
  - 5 lines → 3 lines + MoreCount 2
  - quantity formatting
  - total equals the order total
  - empty list → null
- [ ] T035 [P] [US3] Write UI tests in tests/HearthCrumb.UITests/Home/US_HOME_03Tests.cs:
  - `US_HOME_03_S1_MemberSeesLastOrderDateSummaryAndTotal`
  - `US_HOME_03_S2_OrderAgainRunsReorderAndOpensCart`
  - `US_HOME_03_S3_GuestOrMemberWithoutOrdersSeesNoCard`

### Implementation for User Story 3

- [ ] T036 [P] [US3] Create the `LastOrderSummary` record per data-model.md in src/HearthCrumb.Core/Models/LastOrderSummary.cs
- [ ] T037 [US3] Implement `LastOrderSummaryRules.Summarize` with `// HOME-FR-007` in src/HearthCrumb.Core/Rules/LastOrderSummaryRules.cs
- [ ] T038 [US3] Add to HomeModel in src/HearthCrumb/Presentation/Home/HomeModel.cs:
  - `IFeed<LastOrderSummary> LastOrder`: no value for a Guest or a Member with no orders; refreshed on sign-in change and `EntityMessage<Order>`
  - `OrderAgain` command: 005 Reorder, then `NavigateRouteAsync("Cart")`
  - telemetry `home_reorder_started`, `home_reorder_completed`
  - gated by `HomeOptions.HomeReorder`
- [ ] T039 [US3] Build the last-order section in src/HearthCrumb/Presentation/Home/HomePage.xaml:
  - FeedView `Home.LastOrderSection` with an empty NoneTemplate (renders nothing, scenario 3)
  - `CardContentControl` `Home.LastOrder` with `.Date` (locale format, NFR-L10N-02), `.Summary`, `.Total` (`PriceText`), `.OrderAgain`
  - `Home.LastOrder.Retry`
- [ ] T040 [P] [US3] Add the US3 strings (`Home.LastOrder.Header.Text`, `Home.LastOrder.More.Format`, `Home.LastOrder.OrderAgain.Content`) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T041 [US3] Verify US-HOME-03 S1–S3 with the Uno App MCP on Desktop, WebAssembly and Android per quickstart.md: sign in as Maya, tap `Home.LastOrder.OrderAgain`, confirm the Cart opens in 2 steps or fewer, and take screenshots at compact and expanded widths. Fix issues in src/HearthCrumb/Presentation/Home/HomePage.xaml

**Checkpoint**: The reorder card works independently. Ships in R2 (I5).

---

## Phase 6: User Story 4 - See bakery announcements (Priority: P3) US-HOME-04

**Goal**: Show up to 3 active Announcements, most recent first. They can be linked and dismissed per device.
**Independent Test**: With one active announcement, Home shows it. After its end date it no longer appears.
**Cross-spec**: link targets `ItemDetail` and `Menu` (002), `StoreDetail` (003); URL links use the foundation `ILauncherService`.

### Tests for User Story 4 ⚠️ write first

- [ ] T042 [P] [US4] Write `AnnouncementRulesTests` in tests/HearthCrumb.Core.Tests/Home/AnnouncementRulesTests.cs, covering:
  - window: StartsAt inclusive, EndsAt exclusive
  - store scope: null = all stores
  - dismissed ids excluded only when IsDismissible
  - most recent first
  - limit of 3 with backfill after a dismissal
  - invalid records dropped
  - invalid link treated as no link
- [ ] T043 [P] [US4] Write `AnnouncementDismissalTests` in tests/HearthCrumb.Data.Tests/Home/AnnouncementDismissalTests.cs:
  - a dismissal persists across a new MockContentService instance sharing IOfflineCache
  - expired ids are pruned on write
- [ ] T044 [P] [US4] Write UI tests in tests/HearthCrumb.UITests/Home/US_HOME_04Tests.cs:
  - `US_HOME_04_S1_ShowsUpToThreeActiveMostRecentFirst`
  - `US_HOME_04_S2_LinkedAnnouncementOpensItemOrCategory`
  - `US_HOME_04_S3_DismissedStaysDismissedAfterReload`
  - `US_HOME_04_S4_ExpiredAnnouncementNotShown`

### Implementation for User Story 4

- [ ] T045 [US4] Implement `AnnouncementRules.SelectActive` and `AnnouncementRules.IsValid` with `// HOME-FR-008` in src/HearthCrumb.Core/Rules/AnnouncementRules.cs
- [ ] T046 [US4] Add to HomeModel in src/HearthCrumb/Presentation/Home/HomeModel.cs:
  - `IListState<Announcement> Announcements` from PickupStore + IContentService + dismissed ids
  - `Dismiss(Announcement)` command: `DismissAnnouncementAsync`, then remove the item from the state
  - `OpenAnnouncement(Announcement)` command: MenuItem → ItemDetail, Category → Menu, Store → StoreDetail, Url → `ILauncherService`
  - telemetry `home_announcement_selected`, `home_announcement_dismissed`
  - gated by `HomeOptions.HomeAnnouncements`
- [ ] T047 [US4] Build the announcements section in src/HearthCrumb/Presentation/Home/HomePage.xaml:
  - FeedView `Home.AnnouncementsSection` (None renders nothing)
  - `ItemsRepeater` of `CardContentControl` (Outlined) `Home.Announcement.<id>` with `.Title`, `.Body`, optional `.Image`
  - `.Dismiss` icon button (44×44, `AutomationProperties.Name` "Dismiss <title>", shown only when dismissible)
- [ ] T048 [P] [US4] Add the US4 strings (`Home.Announcements.Header.Text`, `Home.Announcement.Dismiss.AutomationName.Format`) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T049 [US4] Verify US-HOME-04 S1–S4 with the Uno App MCP on Desktop, WebAssembly and Android per quickstart.md: dismiss, then `uno_app_restart`; expire with SetNow; take screenshots at compact and expanded widths. Fix issues in src/HearthCrumb/Presentation/Home/HomePage.xaml

**Checkpoint**: Announcements work independently. Ships in R3 (I9).

---

## Phase 7: User Story 5 - Personalized greeting and rewards snapshot (Priority: P3) US-HOME-05

**Goal**: A Member sees a time-of-day greeting and their Loyalty Points with progress. A Guest sees a sign-in prompt.
**Independent Test**: Signed in as a Member with points, Home shows the greeting and balance. Selecting the balance opens Rewards.
**Cross-spec**: needs `IAuthService`, `IAccountService` (`Profile`), `ILoyaltyService`, `LoyaltyRules`, and the `Rewards` and `SignIn` routes (006, US-ACCT-02 and US-ACCT-08).

### Tests for User Story 5 ⚠️ write first

- [ ] T050 [P] [US5] Write `GreetingRulesTests` in tests/HearthCrumb.Core.Tests/Home/GreetingRulesTests.cs, covering:
  - band boundaries: 04:59 Evening, 05:00 Morning, 11:59/12:00, 16:59/17:00
  - first name only
  - not enrolled → no points
  - progress to the next tier: 35 points → threshold 50, 0.7; 200+ points → top tier
- [ ] T051 [P] [US5] Write UI tests in tests/HearthCrumb.UITests/Home/US_HOME_05Tests.cs:
  - `US_HOME_05_S1_MemberSeesTimeOfDayGreetingWithFirstName`
  - `US_HOME_05_S2_EnrolledMemberSeesPointsAndProgressAndOpensRewards`
  - `US_HOME_05_S3_GuestSeesSignInToEarnRewardsPrompt`

### Implementation for User Story 5

- [ ] T052 [P] [US5] Create the `HomeGreeting` record and the `TimeOfDay` enum per data-model.md in src/HearthCrumb.Core/Models/HomeGreeting.cs
- [ ] T053 [US5] Implement `GreetingRules.ForMember` using `LoyaltyRules` (006) with `// HOME-FR-009` in src/HearthCrumb.Core/Rules/GreetingRules.cs
- [ ] T054 [US5] Add to HomeModel in src/HearthCrumb/Presentation/Home/HomeModel.cs:
  - `IFeed<HomeGreeting> Greeting`: no value for a Guest; refreshed on sign-in change and on 5-min Tick
  - `OpenRewards` command → `Rewards`
  - `SignIn` command → `SignIn`
  - telemetry `home_rewards_selected`, `home_signin_selected`
  - gated by `HomeOptions.HomeRewards`
- [ ] T055 [US5] Build the greeting section in src/HearthCrumb/Presentation/Home/HomePage.xaml:
  - FeedView `Home.GreetingSection` with `Home.Greeting` (`HeadlineSmall` typography)
  - `Home.Rewards` button containing `Home.Rewards.Points` and `Home.Rewards.Progress` (ProgressBar + text)
  - NoneTemplate with the `Home.SignInPrompt` TextButton
- [ ] T056 [P] [US5] Add the US5 strings (`Home.Greeting.Morning|Afternoon|Evening`, `Home.Rewards.Points.Format`, `Home.Rewards.Progress.Format`, `Home.SignInPrompt.Content`) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T057 [US5] Verify US-HOME-05 S1–S3 with the Uno App MCP on Desktop, WebAssembly and Android per quickstart.md: as a Guest and as Maya, with SetNow 08:00; tap `Home.Rewards`; take screenshots at compact and expanded widths. Fix issues in src/HearthCrumb/Presentation/Home/HomePage.xaml

**Checkpoint**: All five stories work independently.

---

## Phase 8: Polish & Cross-Cutting Concerns

- [ ] T058 [P] Write spec edge-case UI tests in tests/HearthCrumb.UITests/Home/HomeEdgeCaseTests.cs:
  - `Edge_OfflineShowsLastUpdatedAndStartOrderOpensCachedMenu` (HOME-FR-011)
  - `Edge_FailingSectionDoesNotBlockOthers` (HOME-FR-010)
  - `Edge_SlowAnnouncementsDoNotBlockFeatured`
  - `Edge_WebDeepLinkToHomeWithoutSignIn`
- [ ] T059 Accessibility pass in src/HearthCrumb/Presentation/Home/HomePage.xaml:
  - keyboard tab order (Store → StartOrder → Featured → LastOrder → Announcements)
  - `AutomationProperties.Name` on every card
  - 200% text scale without truncating prices
  - contrast in light and dark themes (NFR-A11Y-01..05)
- [ ] T060 Performance in src/HearthCrumb/Presentation/Home/HomeModel.cs:
  - `home_content_shown` reports elapsed time since launch (FCR-02)
  - featured images use decode size for card dimensions
  - featured content ≤ 3 s on an Android mid-range emulator (SC-HOME-001, NFR-PERF-01)
- [ ] T061 Run the full quickstart validation (all stories, Desktop, WebAssembly, Android, compact and expanded screenshots) and record the results in specs/001-home/quickstart.md

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (Phase 1)**: needs Foundation F001–F038.
- **Foundational (Phase 2)**: needs Setup. Blocks all stories. T012/T013 depend on T004–T007. T015–T017 depend on T007 and T014.
- **Stories (Phases 3–7)**: depend on Phase 2 and on their cross-spec work items:

| Story | Cross-spec prerequisites (backlog) | Iteration |
|---|---|---|
| US1 | WI-MENU-04 (002: menu, availability, ItemDetail), WI-STORE-02 (003: Pickup Store) | I3 |
| US2 | WI-HOME-01, WI-STORE-02 (003: StorePicker for result, StoreHoursRules) | I3 |
| US3 | WI-ORDER-05 (005: Reorder), WI-CART-02 (004: Cart), WI-ACCT-02 (006: sign-in) | I5 |
| US4 | WI-HOME-01 (002 ItemDetail/Menu; 003 StoreDetail for store links, R2) | I9 |
| US5 | WI-ACCT-08 (006: loyalty, Rewards route) | I9 |

- **Polish (Phase 8)**: T058 after US1 + US2; T059–T061 after all stories shipped in the current release.

### Within each story

Tests (fail first) → model record → rule → HomeModel feed/commands → XAML section → strings → Uno App MCP verification.
All stories edit `HomeModel.cs` and `HomePage.xaml`, so those tasks run sequentially across stories. Rule and model files are separate and can run in parallel.

### Parallel opportunities

- Phase 2: T004, T005, T006, T008, T009, T010, T011 together.
- Rule tests T018, T026, T034, T042, T050 and rule/record tasks T020, T028, T036, T052 can all start right after Phase 2. They are pure Core with no UI.
- Strings tasks [P] run alongside the XAML work of the same story.

## Parallel Example: User Story 1

```bash
# Tests first, in parallel:
Task: "T018 FeaturedRulesTests in tests/HearthCrumb.Core.Tests/Home/FeaturedRulesTests.cs"
Task: "T019 US_HOME_01 UI tests in tests/HearthCrumb.UITests/Home/US_HOME_01Tests.cs"
# Then models and strings in parallel:
Task: "T020 HomeFeaturedItem in src/HearthCrumb.Core/Models/HomeFeaturedItem.cs"
Task: "T024 US1 strings in src/HearthCrumb/Strings/en/Resources.resw"
```

## Parallel Example: Core rules ahead of later iterations

```bash
Task: "T034 LastOrderSummaryRulesTests"   Task: "T042 AnnouncementRulesTests"   Task: "T050 GreetingRulesTests"
```

## Implementation Strategy

### MVP (R1, iteration I3)

1. Phase 1 + Phase 2 (can start in I1–I2 against mocks, PD-05).
2. US-HOME-01 (WI-HOME-01), then **stop and validate** with T025 on Desktop, WebAssembly and Android (PD-06).
3. US-HOME-02 (WI-HOME-02), validated by T033. R1 Home is complete; the human demo gate closes I3 (PD-07).
4. T058 edge cases before R1 hardening (I4).

### Incremental delivery

- **I5 (R2)**: US-HOME-03 after WI-ORDER-05. Turn on `Features:HomeReorder`.
- **I9 (R3)**: US-HOME-04 and US-HOME-05 after WI-ACCT-08. Turn on `Features:HomeAnnouncements` and `Features:HomeRewards`.
- Every increment re-runs the earlier stories' UI tests, so no story regresses.

## Notes

- Use glossary terms only: Pickup Store, Menu Item, Announcement, Reorder, Loyalty Points, Reward.
- Every rule method carries its `// HOME-FR-NNN` comment. Every test is named `US_HOME_NN_Sn_*`.
- Never hard-code colors or font sizes. Use Material/Toolkit styles only (constitution III).
