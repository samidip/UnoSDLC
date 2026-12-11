---
description: "Task list: 004-cart (F-06 Cart)"
---

# Tasks: Shopping Cart (004-cart)

**Input**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)
**Prerequisites**: Foundation F001–F038 complete ([foundation tasks](../../sdlc/02-planning/foundation/tasks.md)); Foundation change requests FCR-CART-1..3 accepted (plan.md).
**Tests**: Mandatory (constitution V). Within each story, write tests first and see them fail.

Format: `- [ ] T### [P]? [US#]? Description with file path`. `[P]` = different files, no incomplete dependency.
Code conventions: rule methods carry `// CART-FR-xxx`; XAML elements carry `AutomationProperties.AutomationId` and `x:Uid`
per [contracts/ui-contract.md](contracts/ui-contract.md); UI test names `US_CART_0n_Sn_<Behavior>`.

## Phase 1: Setup

- [ ] T001 Confirm foundation F001–F038 done and apply FCR-CART-1 (add `Mvvm` to `UnoFeatures`) in src/HearthCrumb/HearthCrumb.csproj
- [ ] T002 [P] Add `Cart` section (`MaxPerLine` 24, `MaxPerCart` 100, `SyncIntervalSeconds` 5) in src/HearthCrumb/appsettings.json
- [ ] T003 [P] Create test folders with a placeholder fixture each in tests/HearthCrumb.Core.Tests/Cart/, tests/HearthCrumb.Data.Tests/Cart/, tests/HearthCrumb.UITests/Cart/
- [ ] T004 [P] Add `cart_*` telemetry constants (each with its SC/story ref from ui-contract §3) as a partial class in src/HearthCrumb.Core/Telemetry/TelemetryEvents.Cart.cs
- [ ] T005 [P] Add seed files `carts.json` (Daniel's Member Cart: latte Large Oat ×23, store-downtown) and `promos.json` (WELCOME10, SPRING5 expired, BIG20 min $20) in src/HearthCrumb.Data/Mock/Seed/

## Phase 2: Foundational (blocks all stories)

- [ ] T006 [P] Create `Cart`, `CartOwner`, `GuestOwner`, `MemberOwner`, `CartLimits` records per data-model.md in src/HearthCrumb.Core/Models/Cart.cs
- [ ] T007 [P] Create `CartLine`, `CartLineOption`, `CartLineValidation`, `AddToCartRequest` records (with `ConfigurationKey`, `LinePrice`) in src/HearthCrumb.Core/Models/CartLine.cs
- [ ] T008 [P] Create `PriceSummary` in src/HearthCrumb.Core/Models/PriceSummary.cs, plus the record shapes (fields only, per data-model.md) that `Cart` and `ICartService` reference: `PromoCode`/`PromoDiscountKind`/`PromoRejection`/`PromoValidationResult` in src/HearthCrumb.Core/Models/PromoCode.cs and `CartRevalidationResult`/`RevalidationTrigger`/`CartLineChange`/`CheckoutBlocker` in src/HearthCrumb.Core/Models/CartRevalidationResult.cs
- [ ] T009 [P] Create `CartMutationResult` + `CartMutationOutcome` in src/HearthCrumb.Core/Models/CartMutationResult.cs and `CartMergeResult` (fields only) in src/HearthCrumb.Core/Models/CartMergeResult.cs
- [ ] T010 [P] Create `CartNotice` + `CartNoticeKind` in src/HearthCrumb.Core/Models/CartNotice.cs
- [ ] T011 [P] Create `PendingCartOperation` + `CartOperationKind` in src/HearthCrumb.Core/Models/PendingCartOperation.cs
- [ ] T012 Write `CartRules` skeleton (static class, method signatures from data-model.md throwing NotImplemented) in src/HearthCrumb.Core/Rules/CartRules.cs
- [ ] T013 Define `ICartService` (GetCartAsync, GetLimitsAsync, AddLineAsync, SetQuantityAsync, ReplaceLineAsync, RemoveLineAsync, RestoreLineAsync, SetNoteAsync, RevalidateAsync(RevalidationTrigger), MergeOnSignInAsync, OnSignedOutAsync, ApplyPromoAsync, RemovePromoAsync, DismissNoticeAsync, ClearAsync) in src/HearthCrumb.Core/Services/ICartService.cs
- [ ] T014 Implement `MockCartService` skeleton: holds Cart in memory, loads/saves `cart/current` via `IOfflineCache` (pinned, FCR-CART-3), publishes `EntityMessage<Cart>`/`EntityMessage<CartLine>` via `IMessenger`, in src/HearthCrumb.Data/Mock/MockCartService.cs
- [ ] T015 [P] Implement `MockCartServer` (in-memory Member Carts keyed by MemberId, seeded from carts.json, server-assigned `UpdatedAt` via `IClock`) in src/HearthCrumb.Data/Mock/MockCartServer.cs
- [ ] T016 Register `ICartService`/`IPromoService` (Mock or Api by DataMode) as singletons in src/HearthCrumb.Data/ServiceCollectionExtensions.cs
- [ ] T017 Merge contracts/cart-api.yaml paths and schemas into src/HearthCrumb.Data/Api/openapi.yaml and regenerate the Kiota client via src/HearthCrumb.Data/Api/generate.sh
- [ ] T018 Create `CartRoutes.RegisterCartRoutes` (ViewMap `CartPage`/`CartModel`, RouteMap `Cart` nested in `Main`) in src/HearthCrumb/Presentation/Cart/CartRoutes.cs

**Checkpoint**: solution builds; Cart models, rule signatures, service contract and mock persistence exist.

---

## Phase 3: User Story 1 - Add an item to my cart (Priority: P1) US-CART-01

**Goal**: add a configured item from ItemDetail with confirmation, identical-config merge, limits, live badge count.
**Independent Test**: From ItemDetail add "Latte, Large, Oat" ×2 → confirmation, `CartBadge.Count` = 2, one correct line.

### Tests (write first)

- [ ] T019 [P] [US1] Rule tests: new line added; identical `ConfigurationKey` merges quantity; merge capped at 24 → `LineLimitReached`; total >100 → `CartLimitReached`; `StoreMismatch` (D-05); repeated `RequestId` → `Duplicate`; option order-insensitive key; custom `CartLimits` honored, in tests/HearthCrumb.Core.Tests/Cart/CartRulesAddTests.cs
- [ ] T020 [P] [US1] Mock service tests: `AddLineAsync` publishes `EntityMessage<CartLine>` Created/Updated and `EntityMessage<Cart>`; concurrent duplicate requests add once; limits come from config fallback, in tests/HearthCrumb.Data.Tests/Cart/MockCartServiceTests.cs
- [ ] T021 [P] [US1] UI tests `US_CART_01_S1_AddShowsConfirmationWithViewCart`, `US_CART_01_S2_IdenticalConfigMergesQuantity`, `US_CART_01_S3_BadgeShowsCountWithAccessibleName`, `US_CART_01_S4_Over100ItemsPreventedWithExplanation` in tests/HearthCrumb.UITests/Cart/US_CART_01Tests.cs

### Implementation

- [ ] T022 [US1] Implement `CartRules.AddLine` (`// CART-FR-001`, `// CART-FR-002`, `// CART-FR-003`, `// CART-FR-015`), `ItemCount` (`// CART-FR-004`) and `DisplayKeys` in src/HearthCrumb.Core/Rules/CartRules.cs
- [ ] T023 [US1] Implement `MockCartService.AddLineAsync` and `GetLimitsAsync` (config fallback) with telemetry `cart_line_added`, `cart_limit_reached`, `cart_add_duplicate_ignored` in src/HearthCrumb.Data/Mock/MockCartService.cs
- [ ] T024 [P] [US1] Implement `ApiCartService.GetCartAsync`/`AddLineAsync` (`POST /carts/me/lines` with `Idempotency-Key`) and `GetLimitsAsync` (`GET /carts/limits`) in src/HearthCrumb.Data/Api/ApiCartService.cs
- [ ] T025 [US1] Implement `CartBadgeModel` (`IState<Cart>` observed by `CartId`, `IFeed<int> Count`, latest add outcome for confirmation) in src/HearthCrumb/Presentation/Controls/CartBadgeModel.cs
- [ ] T026 [US1] Replace F023 placeholder with `CartBadge` (count, `AutomationProperties.Name` "Cart, {n} items", `LiveSetting=Polite`, `uen:Navigation.Request="Cart"`, `InfoBar` confirmation with View cart / limit message; AutomationIds `CartBadge.*`) in src/HearthCrumb/Presentation/Controls/CartBadge.xaml
- [ ] T027 [US1] Create minimal `CartPage` + `CartModel` listing lines (name, options, quantity, price) in FeedView with `Cart.Lines`, `Cart.Line.<key>.*` AutomationIds in src/HearthCrumb/Presentation/Cart/CartPage.xaml
- [ ] T028 [P] [US1] Add `CartBadge.*` and `Cart.Title`/`Cart.Lines` strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T029 [US1] Verify US-CART-01 scenarios S1–S4 and the Independent Test with the Uno App MCP (uno_app_start, find `ItemDetail.AddToCart`/`CartBadge.Count`/`CartBadge.ViewCart` by AutomationId, rapid-tap check, compact + expanded screenshots) on Desktop, WebAssembly and Android in src/HearthCrumb/Presentation/Controls/CartBadge.xaml

**Checkpoint**: MVP: items can be added and counted (WI-CART-01, I1); 005 checkout can start.

---

## Phase 4: User Story 2 - Review and edit my cart (Priority: P1) US-CART-02

**Goal**: full cart review with totals and estimated tax, quantity changes, edit-in-place, remove with undo, empty state, side panel on Expanded.
**Independent Test**: 3 lines: change a quantity, edit options, remove one; totals correct after each step.

### Tests (write first)

- [ ] T030 [P] [US2] Rule tests: `SetQuantity` (update, 0 ⇒ remove, >24, total >100), `ReplaceLine` keeps `LineId` and position and merges with an identical other line, `RemoveLine`/`RestoreLine` at original index, in tests/HearthCrumb.Core.Tests/Cart/CartRulesEditTests.cs
- [ ] T031 [P] [US2] Rule tests: `Summarize` subtotal, estimated tax at store rate with half-even rounding, total, flagged lines excluded, empty cart zeros, in tests/HearthCrumb.Core.Tests/Cart/CartRulesSummaryTests.cs
- [ ] T032 [P] [US2] Mock service tests: set quantity/replace/remove/restore publish correct `EntityMessage<CartLine>` changes and persist, in tests/HearthCrumb.Data.Tests/Cart/MockCartServiceTests.cs
- [ ] T033 [P] [US2] UI tests `US_CART_02_S1_LinesShowDetailsAndTotals`, `US_CART_02_S2_QuantityChangeUpdatesTotalsZeroConfirmsRemoval`, `US_CART_02_S3_EditOpensPrefilledAndUpdatesInPlace`, `US_CART_02_S4_UndoAvailableAtLeast5Seconds`, `US_CART_02_S5_EmptyCartOffersBrowseMenu`, `US_CART_02_S6_ExpandedShowsSidePanelBesideMenu` in tests/HearthCrumb.UITests/Cart/US_CART_02Tests.cs

### Implementation

- [ ] T034 [US2] Implement `CartRules.SetQuantity`, `ReplaceLine`, `RemoveLine`, `RestoreLine` (`// CART-FR-003`, `// CART-FR-006`) and `Summarize` (`// CART-FR-005`) in src/HearthCrumb.Core/Rules/CartRules.cs
- [ ] T035 [US2] Implement `SetQuantityAsync`, `ReplaceLineAsync`, `RemoveLineAsync`, `RestoreLineAsync` in src/HearthCrumb.Data/Mock/MockCartService.cs
- [ ] T036 [P] [US2] Implement the same operations via `PATCH`/`DELETE`/`PUT /carts/me/lines/{lineId}` in src/HearthCrumb.Data/Api/ApiCartService.cs
- [ ] T037 [US2] Extend `CartModel`: `IListState<CartLine> Lines` observed by `LineId`, `Summary` feed using `IStoreService` tax rate, commands Increase/Decrease/SetQuantity/Remove (qty 0 ⇒ `ShowMessageDialogAsync` confirm)/Undo (6 s `LastRemoved` state)/EditLine (`NavigateDataForResultAsync<CartLine, CartLine>` → `ReplaceLineAsync`)/BrowseMenu, telemetry `cart_review_opened`, `cart_line_quantity_changed`, `cart_line_edited`, `cart_line_removed`, `cart_line_restored`, `cart_edit_session_completed` in src/HearthCrumb/Presentation/Cart/CartModel.cs
- [ ] T038 [P] [US2] Create line template (photo, name, options, `NumberBox` quantity + 44×44 steppers, price, Edit, Remove; AutomationIds `Cart.Line.<key>.*`) in src/HearthCrumb/Presentation/Cart/CartLineTemplate.xaml
- [ ] T039 [US2] Complete `CartPage` layout: FeedView (Progress/Error/None `Cart.Empty` + `Cart.BrowseMenu`/Value), summary rows `Cart.Subtotal`/`Cart.EstimatedTax`/`Cart.EstimatedTotal`, `Cart.Checkout`, `InfoBar` `Cart.UndoBar`/`Cart.Undo`, `Cart.RemoveConfirm`, Responsive columns per ui-contract in src/HearthCrumb/Presentation/Cart/CartPage.xaml
- [ ] T040 [US2] Confirm with 002 the Menu page `Cart` region (Expanded only) resolves route `Cart` to the side panel; adjust `CartRoutes` nesting if needed in src/HearthCrumb/Presentation/Cart/CartRoutes.cs
- [ ] T041 [P] [US2] Add `Cart.*` review/edit/undo/empty strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T042 [US2] Verify US-CART-02 scenarios S1–S6 and the Independent Test with the Uno App MCP (find `Cart.Line.<key>.Quantity`, `Cart.Undo`, `Cart.Empty`, resize to compact and expanded, screenshot side panel) on Desktop, WebAssembly and Android in src/HearthCrumb/Presentation/Cart/CartPage.xaml

**Checkpoint**: Cart fully reviewable and editable (WI-CART-02, I2).

---

## Phase 5: User Story 3 - Keep my cart between visits and devices (Priority: P1) US-CART-03

**Goal**: Guest persistence, Member sync ≤ 10 s, Guest→Member merge with summary, 7-day expiry, offline queue.
**Independent Test**: Guest relaunch keeps the Cart; Member change on device A appears on device B.

### Tests (write first)

- [ ] T043 [P] [US3] Rule tests: `Merge` combines identical lines capped at 24, caps total at 100 dropping newest overflow, newest store wins, result counts/names, in tests/HearthCrumb.Core.Tests/Cart/CartRulesMergeTests.cs
- [ ] T044 [P] [US3] Rule tests: `IsExpired` at 6d23h59m false, 7d true, uses `UpdatedAt` of last change, in tests/HearthCrumb.Core.Tests/Cart/CartRulesExpiryTests.cs
- [ ] T045 [P] [US3] Sync rule tests: per-line LWW by `UpdatedAt`, remote delete vs local edit, pending outbox ops re-applied, `conflicted` flag set only when a local edit is overridden, in tests/HearthCrumb.Core.Tests/Cart/CartSyncRulesTests.cs
- [ ] T046 [P] [US3] Persistence tests: Cart restored from `cart/current` after service re-creation; outbox survives restart; expired cart cleared with `Expired` notice; sign-out resets to empty Guest Cart, in tests/HearthCrumb.Data.Tests/Cart/MockCartPersistenceTests.cs
- [ ] T047 [P] [US3] Sync tests: `MergeOnSignInAsync` against `MockCartServer`; `SimulateRemoteCartChange` applied within one 5 s poll using `MockClock`; offline edits flushed in order with idempotent replay, in tests/HearthCrumb.Data.Tests/Cart/MockCartSyncTests.cs
- [ ] T048 [P] [US3] UI tests `US_CART_03_S1_GuestCartRestoredAfterRestart`, `US_CART_03_S2_MemberCartSameOnOtherDeviceWithin10s`, `US_CART_03_S3_SignInMergesAndSummarizes`, `US_CART_03_S4_CartUntouched7DaysClearedWithReason` in tests/HearthCrumb.UITests/Cart/US_CART_03Tests.cs

### Implementation

- [ ] T049 [P] [US3] Add `ToNotice()` (builds the `Merged` `CartNotice` args from counts and item names) to `CartMergeResult` in src/HearthCrumb.Core/Models/CartMergeResult.cs
- [ ] T050 [US3] Implement `CartRules.Merge` (`// CART-FR-009`) and `IsExpired` (`// CART-FR-010`) in src/HearthCrumb.Core/Rules/CartRules.cs
- [ ] T051 [P] [US3] Implement `CartSyncRules.Reconcile` (`// CART-FR-008`) in src/HearthCrumb.Core/Rules/CartSyncRules.cs
- [ ] T052 [US3] Add to `MockCartService`: debounced persistence + outbox `cart/outbox`, expiry check on load, `MergeOnSignInAsync`, `OnSignedOutAsync`, 5 s poll of `MockCartServer` while signed in, `IConnectivity`-driven flush, notices `Merged`/`Expired`/`SyncConflict`, telemetry `cart_restored`, `cart_sync_applied`, `cart_sync_conflict`, `cart_merged`, `cart_expired_cleared` in src/HearthCrumb.Data/Mock/MockCartService.cs
- [ ] T053 [US3] Add `SimulateRemoteCartChange` to `MockControl` (FCR-CART-2) delegating to `MockCartServer` in src/HearthCrumb.Data/Mock/MockControl.cs
- [ ] T054 [P] [US3] Implement `CartSyncLoop` (ETag polling `GET /carts/me`, `If-None-Match`, pause in background, resume/reconnect refresh) and `POST /carts/me/merge` in src/HearthCrumb.Data/Api/CartSyncLoop.cs
- [ ] T055 [US3] Wire `ApiCartService` to local-first persistence, outbox replay with `Idempotency-Key`, `CartSyncRules.Reconcile`, merge and sign-out in src/HearthCrumb.Data/Api/ApiCartService.cs
- [ ] T056 [P] [US3] Create `CartNoticeHost` (global `InfoBar` for newest undisplayed notice, `CartNoticeHost.*` AutomationIds) in src/HearthCrumb/Presentation/Controls/CartNoticeHost.xaml
- [ ] T057 [US3] Host `CartNoticeHost` in the shell overlay in src/HearthCrumb/Presentation/Shell/MainPage.xaml
- [ ] T058 [US3] Show `Cart.Notices` list with `Cart.Notice.<Kind>` and dismiss command in src/HearthCrumb/Presentation/Cart/CartPage.xaml
- [ ] T059 [P] [US3] Add `DevPanel.SimulateRemoteCartChange` button in src/HearthCrumb/Presentation/Dev/DevPanelPage.xaml
- [ ] T060 [P] [US3] Add notice strings `Cart.Notice.Merged/Expired/SyncConflict` in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T061 [US3] Verify US-CART-03 scenarios S1–S4, offline edits, and the desktop + WASM two-device check (quickstart §3) with the Uno App MCP (uno_app_close/uno_app_start restart, DevPanel `SetNow`, `SimulateRemoteCartChange`, `SetOffline`, screenshots) on Desktop, WebAssembly and Android in src/HearthCrumb/Presentation/Cart/CartPage.xaml

**Checkpoint**: Carts survive restarts, sync across devices and merge on sign-in (WI-CART-03, I2).

---

## Phase 6: User Story 4 - Be warned about sold-out items and price changes (Priority: P1) US-CART-04

**Goal**: revalidate on open, store change and checkout start; flag lines, block checkout, show price changes, suggest substitutes.
**Independent Test**: Butter Croissant marked Sold Out → line flagged, checkout blocked, substitute suggested.

### Tests (write first)

- [ ] T062 [P] [US4] Rule tests: SoldOut/NotOffered/OptionUnavailable flag + exclusion + `InvalidLines` blocker; `AvailableLater` warns without blocking; price change sets `PreviousUnitPrice` and a `PriceChanged` change; store switch re-evaluates all lines; `Unverified`/offline blockers (D-09); substitute from 002 `AvailabilityRules`, in tests/HearthCrumb.Core.Tests/Cart/CartRulesRevalidateTests.cs
- [ ] T063 [P] [US4] Service tests: `RevalidateAsync` for each trigger; `EntityMessage<PickupStoreSelection>` moves the Cart to the new store and adds `StoreChanged` notice; `EntityMessage<StoreAvailability>` re-flags lines, in tests/HearthCrumb.Data.Tests/Cart/MockCartRevalidationTests.cs
- [ ] T064 [P] [US4] Contract tests: every operation in specs/004-cart/contracts/cart-api.yaml exists in the merged openapi.yaml and `ApiCartService` maps revalidate responses, in tests/HearthCrumb.Data.Tests/Cart/CartApiContractTests.cs
- [ ] T065 [P] [US4] UI tests `US_CART_04_S1_SoldOutLineFlaggedExcludedAndBlocksCheckout`, `US_CART_04_S2_PriceChangeShownWithNotice`, `US_CART_04_S3_StoreSwitchRevalidatesWithSummary`, `US_CART_04_S4_UnavailableOptionFlaggedAndEditable` in tests/HearthCrumb.UITests/Cart/US_CART_04Tests.cs

### Implementation

- [ ] T066 [P] [US4] Add `CartLineChange` factory methods (`PriceChanged`, `Flagged`, `Cleared`, `PromoRemoved`) and computed `CanCheckout` to the T008 records in src/HearthCrumb.Core/Models/CartRevalidationResult.cs
- [ ] T067 [US4] Implement `CartRules.Revalidate` (`// CART-FR-011`, `// CART-FR-012`) using 002 `PricingRules`/`AvailabilityRules`, and `CheckoutBlockers` (`// CART-FR-011`) in src/HearthCrumb.Core/Rules/CartRules.cs
- [ ] T068 [US4] Implement `MockCartService.RevalidateAsync` (reads `IMenuService`/`IAvailabilityService`), subscribe to `EntityMessage<PickupStoreSelection>` and `EntityMessage<StoreAvailability>`, telemetry `cart_revalidation_completed`, `cart_checkout_blocked` in src/HearthCrumb.Data/Mock/MockCartService.cs
- [ ] T069 [P] [US4] Implement `RevalidateAsync` via `POST /carts/me/revalidate` (Member) or `POST /carts/revalidate` (Guest) and `PUT /carts/me` store change in src/HearthCrumb.Data/Api/ApiCartService.cs
- [ ] T070 [P] [US4] Add `SetPrice` and `SetOptionAvailability` to `MockControl` (FCR-CART-2) in src/HearthCrumb.Data/Mock/MockControl.cs
- [ ] T071 [US4] Extend `CartModel`: revalidate on load (`CartOpened`), `Blockers` feed, `Checkout()` revalidates (`CheckoutStart`) and navigates to `Checkout` with the Cart only if `CanCheckout`, `UseSubstitute`, `DismissNotice`, telemetry `cart_substitute_used` in src/HearthCrumb/Presentation/Cart/CartModel.cs
- [ ] T072 [US4] Add line flag (text + icon), `.PriceChanged`, `.Substitute`, `.AvailableFrom`, `Cart.CheckoutBlockedReason`, notices `PriceChanged`/`StoreChanged` in src/HearthCrumb/Presentation/Cart/CartLineTemplate.xaml
- [ ] T073 [P] [US4] Add `DevPanel.SetPrice` and `DevPanel.SetOptionAvailability` buttons in src/HearthCrumb/Presentation/Dev/DevPanelPage.xaml
- [ ] T074 [P] [US4] Add flag/blocker/price-change strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T075 [US4] Verify US-CART-04 scenarios S1–S4 and the Independent Test with the Uno App MCP (DevPanel `SetAvailability` SoldOut, `SetPrice`, store switch, `SetOptionAvailability`; assert `Cart.Line.<key>.Flag`, `Cart.Checkout` disabled; screenshots) on Desktop, WebAssembly and Android in src/HearthCrumb/Presentation/Cart/CartPage.xaml

**Checkpoint**: R1 Cart complete (WI-CART-04, I2); 005 can rely on `RevalidateAsync(CheckoutStart)`.

---

## Phase 7: User Story 5 - Add a note to an item (Priority: P3) US-CART-05

**Goal**: ≤ 100-character note per line, visible in the Cart and carried into the Order.
**Independent Test**: "please slice" on a sourdough line shows in the Cart and on the Order.

### Tests (write first)

- [ ] T076 [P] [US5] Rule tests: `SetNote` trims, empty → null, 100 chars accepted, 101 → `NoteTooLong`, note excluded from `ConfigurationKey`, in tests/HearthCrumb.Core.Tests/Cart/CartRulesNoteTests.cs
- [ ] T077 [P] [US5] Service test: `SetNoteAsync` persists and syncs the note, in tests/HearthCrumb.Data.Tests/Cart/MockCartServiceTests.cs
- [ ] T078 [P] [US5] UI tests `US_CART_05_S1_NoteShownUnderLineAndInOrder`, `US_CART_05_S2_NoteInputStopsAt100WithCounter` in tests/HearthCrumb.UITests/Cart/US_CART_05Tests.cs

### Implementation

- [ ] T079 [US5] Implement `CartRules.SetNote` (`// CART-FR-013`) in src/HearthCrumb.Core/Rules/CartRules.cs
- [ ] T080 [US5] Implement `SetNoteAsync` in Mock (src/HearthCrumb.Data/Mock/MockCartService.cs) and Api (`PATCH` note) in src/HearthCrumb.Data/Api/ApiCartService.cs
- [ ] T081 [US5] Add note `TextBox` (`MaxLength=100`), `.NoteCounter`, `.NoteText`, `SetNote` command with telemetry `cart_note_saved` in src/HearthCrumb/Presentation/Cart/CartLineTemplate.xaml
- [ ] T082 [P] [US5] Add note strings in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T083 [US5] Verify US-CART-05 scenarios S1–S2 and the Independent Test with the Uno App MCP (type into `Cart.Line.sourdough-loaf.Note`, check counter, start checkout) on Desktop, WebAssembly and Android in src/HearthCrumb/Presentation/Cart/CartPage.xaml

---

## Phase 8: User Story 6 - Apply a promo code (Priority: P3) US-CART-06

**Goal**: one Promo Code per Cart with discount line and specific rejection reasons; removed with notice when ineligible.
**Independent Test**: WELCOME10 shows a discount line; an expired code shows a clear reason.

### Tests (write first)

- [ ] T084 [P] [US6] Rule tests: percent/amount discount, eligible items only, `BelowMinimum` with amount, `Expired`/`NotYetActive`, `OneCodePerOrder`, removal on revalidation when ineligible, discount never exceeds subtotal, in tests/HearthCrumb.Core.Tests/Cart/PromoRulesTests.cs
- [ ] T085 [P] [US6] Service tests: `MockPromoService.ValidateAsync` against promos.json; `ApplyPromoAsync`/`RemovePromoAsync` update `Cart.AppliedPromo` and publish, in tests/HearthCrumb.Data.Tests/Cart/MockPromoServiceTests.cs
- [ ] T086 [P] [US6] UI tests `US_CART_06_S1_ValidCodeShowsDiscountAndUpdatesTotals`, `US_CART_06_S2_InvalidCodeShowsSpecificReason`, `US_CART_06_S3_IneligibleCartRemovesDiscountWithNotice`, `US_CART_06_S4_SecondCodeToldOnlyOnePerOrder` in tests/HearthCrumb.UITests/Cart/US_CART_06Tests.cs

### Implementation

- [ ] T087 [P] [US6] Add code normalization/format validation (uppercase, `^[A-Z0-9]{3,20}$`) and the `IsActiveAt(now)` helper to the T008 `PromoCode` record in src/HearthCrumb.Core/Models/PromoCode.cs
- [ ] T088 [US6] Implement `PromoRules.Evaluate`/`Discount` (`// CART-FR-014`) and call them from `CartRules.Summarize`/`Revalidate` in src/HearthCrumb.Core/Rules/PromoRules.cs
- [ ] T089 [US6] Define `IPromoService.ValidateAsync(string code, Cart cart)` in src/HearthCrumb.Core/Services/IPromoService.cs
- [ ] T090 [P] [US6] Implement `MockPromoService` (promos.json, `IClock`) in src/HearthCrumb.Data/Mock/MockPromoService.cs
- [ ] T091 [P] [US6] Implement `ApiPromoService` (`POST /promos/validate`) and `PUT`/`DELETE /carts/me/promo` in src/HearthCrumb.Data/Api/ApiPromoService.cs
- [ ] T092 [US6] Implement `ApplyPromoAsync`/`RemovePromoAsync` and `PromoRemoved` notice in src/HearthCrumb.Data/Mock/MockCartService.cs
- [ ] T093 [US6] Add `PromoInput`/`PromoError` states and `ApplyPromo`/`RemovePromo` commands with telemetry `cart_promo_applied`, `cart_promo_rejected`, `cart_promo_removed` in src/HearthCrumb/Presentation/Cart/CartModel.cs
- [ ] T094 [US6] Add `Cart.PromoCode`, `Cart.PromoApply`, `Cart.PromoError`, `Cart.PromoRemove`, `Cart.Discount` to src/HearthCrumb/Presentation/Cart/CartPage.xaml
- [ ] T095 [P] [US6] Add promo rejection strings (one per `PromoRejection`) in src/HearthCrumb/Strings/en/Resources.resw
- [ ] T096 [US6] Verify US-CART-06 scenarios S1–S4 and the Independent Test with the Uno App MCP (enter WELCOME10, SPRING5, BIG20; assert `Cart.Discount`, `Cart.PromoError`) on Desktop, WebAssembly and Android in src/HearthCrumb/Presentation/Cart/CartPage.xaml

---

## Phase 9: Polish & Cross-Cutting

- [ ] T097 [P] Accessibility pass: keyboard order, screen-reader names for every `Cart.*`/`CartBadge.*` element, 200% text scaling, light/dark contrast in src/HearthCrumb/Presentation/Cart/CartPage.xaml
- [ ] T098 [P] Performance check: 40-item, 10-line cart scrolls smoothly and totals update < 100 ms (SC-CART-004) in tests/HearthCrumb.Core.Tests/Cart/CartRulesSummaryTests.cs
- [ ] T099 [P] Lint for hard-coded colors/font sizes and missing x:Uid in src/HearthCrumb/Presentation/Cart/
- [ ] T100 Run every quickstart.md step on Desktop, WebAssembly and Android and record results in specs/004-cart/quickstart.md
- [ ] T101 Run `node sdlc/02-planning/scripts/validate-plan.mjs --spec 004-cart --check` and fix findings in specs/004-cart/tasks.md

---

## Dependencies & Execution Order

- **Setup (Phase 1)** → **Foundational (Phase 2)** → stories. Phase 2 blocks every story.
- **US1** (I1) has no story dependency. **US2** builds on US1's `CartPage`. **US3** and **US4** need US2's
  page/model but are independent of each other. **US5**, **US6** (R3, I9) need US2.
- Within a story: tests → models → rules → mock/Api services → model → XAML → strings → Uno App MCP verification.

### Cross-spec dependencies

| Story | Needs | From |
|---|---|---|
| US1 | ItemDetail "Add to cart" calls `ICartService.AddLineAsync` with `AddToCartRequest` (US-MENU-02/03) | 002 |
| US2 | `ResultDataViewMap<ItemDetailPage, ItemDetailModel, CartLine>` edit mode; Menu `Cart` region on Expanded; `Store.TaxRate` | 002, 003 |
| US3 | Sign-in/out call `MergeOnSignInAsync`/`OnSignedOutAsync`; members.json | 006 (US-ACCT-02, I3: until then test merge via service tests + DevPanel sign-in stub) |
| US4 | `IMenuService`, `IAvailabilityService`, `PricingRules`, `AvailabilityRules` (US-MENU-04); `EntityMessage<PickupStoreSelection>` (US-STORE-02); 005 checkout calls `RevalidateAsync(CheckoutStart)` | 002, 003, 005 |
| US5 | Order carries `CartLine.Note` | 005 |

## Parallel Examples

```text
# Phase 2 models together:
T006 Cart.cs · T007 CartLine.cs · T008 PriceSummary.cs · T009 CartMutationResult.cs · T010 CartNotice.cs · T011 PendingCartOperation.cs
# US1 tests together:
CartRulesAddTests.cs · MockCartServiceTests.cs · US_CART_01Tests.cs
# US3 and US4 in parallel after US2 (different rule/test files; coordinate edits to MockCartService.cs and CartRules.cs)
```

## Implementation Strategy

1. **I1 (R1)**: Phases 1–3 → MVP US-CART-01 (WI-CART-01) so WI-ORDER-01a can check out.
2. **I2 (R1)**: US-CART-02 (WI-CART-02), then US-CART-04 (WI-CART-04, after WI-MENU-04) and US-CART-03 (WI-CART-03). Merge UI test S3 turns green once WI-ACCT-02 lands in I3.
3. **I4**: R1 hardening covers iOS/Windows/Linux and the a11y audit (Phase 9).
4. **I9 (R3)**: US-CART-06 (WI-CART-06) and US-CART-05 (WI-CART-05).
Each story ends with its Uno App MCP verification and a human demo gate (PD-07).
