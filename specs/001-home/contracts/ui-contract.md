# UI Contract: Home (001-home)

Conventions are defined in the [foundation plan](../../../sdlc/02-planning/foundation/plan.md#conventions). AutomationId values are `<Route>.<Element>[.<key>]`. Each x:Uid equals its AutomationId, or appends a property suffix such as `.Text`. Keys are seed slugs, for example `butter-croissant` and `elm-street`.

## Route `Home`

| Item | Value |
|---|---|
| Route name | `Home` (default route of the `Home` region in `Main`) |
| View / Model | `HearthCrumb.Presentation.Home.HomePage` / `HomeModel` (MVUX `partial record`) |
| Registration | `ViewMap<HomePage, HomeModel>()` in `Presentation/Home/HomeRoutes.cs` → `RegisterHomeRoutes`, nested as `new RouteMap("Home", View: …, IsDefault: true)` under `Main` |
| Navigation data in | none. Web deep link `/Main/Home` works without sign-in |
| Result out | none |
| Auth | none required. Member-only sections hide for Guests |

### Outbound navigation (destinations owned by other specs)

| Trigger | Call | Destination (owner) | Data |
|---|---|---|---|
| Featured item / announcement → item | `NavigateDataAsync(this, MenuItem)` | `ItemDetail` (002) | `MenuItem` |
| Top category / announcement → category | `NavigateDataAsync(this, Category)` | `Menu` (002) | `Category` |
| Start order, store set | `NavigateRouteAsync(this, "Menu")` | `Menu` (002) | none (scoped by Pickup Store) |
| Start order, no store | `NavigateRouteForResultAsync<Store>(this, "StorePicker")` then `Menu` if a result came back | `StorePicker` (003) → `Menu` | result `Store` |
| Store name / Choose another store | `NavigateRouteForResultAsync<Store>(this, "StorePicker")` | `StorePicker` (003) | result `Store` (Home refreshes via `EntityMessage<PickupStoreSelection>`) |
| Announcement → store | `NavigateDataAsync(this, Store)` | `StoreDetail` (003) | `Store` |
| Announcement → URL | `ILauncherService.OpenAsync(uri)` | external | n/a |
| Order again | 005 Reorder, then `NavigateRouteAsync(this, "Cart")` | `Cart` (004) | none |
| Rewards snapshot | `NavigateRouteAsync(this, "Rewards")` | `Rewards` (006) | none |
| Sign in prompt | `NavigateRouteAsync(this, "SignIn")` | `SignIn` (006) | none |

### Feeds and FeedView states

Each section has its own FeedView (HOME-FR-010). Progress, Error and None use the shared templates (F028) unless the table below says otherwise. Error always shows `ErrorState` with retry bound to FeedView `Refresh`.

| Section (FeedView AutomationId) | Model member | Value | None | Error | Story |
|---|---|---|---|---|---|
| `Home.GreetingSection` | `IFeed<HomeGreeting> Greeting` | greeting + points | Guest: `Home.SignInPrompt` | collapsed (non-essential) and `home_section_failed` | US-HOME-05 |
| `Home.StoreSection` | `IFeed<HomeStoreSummary> StoreSummary` | store card by `Mode` | n/a (`NoStore` is a value) | `ErrorState` + retry; Start order still routes to StorePicker | US-HOME-02 |
| `Home.FeaturedSection` | `IListFeed<HomeFeaturedItem> Featured` | tile grid | `TopCategories` list (edge case: no featured items) | `ErrorState` + retry | US-HOME-01 |
| `Home.LastOrderSection` | `IFeed<LastOrderSummary> LastOrder` | last order card | **nothing rendered** (US-HOME-03 S3) | `ErrorState` (compact) + retry | US-HOME-03 |
| `Home.AnnouncementsSection` | `IListState<Announcement> Announcements` | ≤ 3 cards | nothing rendered | collapsed + `home_section_failed` | US-HOME-04 |
| (shared) `OfflineBanner` | `IFeed<DateTimeOffset?> LastUpdated` | "Last updated <time>" | hidden | n/a | HOME-FR-011 |

The feature flags `Features:HomeReorder`, `Features:HomeAnnouncements` and `Features:HomeRewards` set the section's `Visibility` to Collapsed while off.

### Responsive behavior (breakpoints per the foundation)

| Breakpoint | Layout | Featured grid | Notes |
|---|---|---|---|
| Compact < 600 | single column: Greeting → Store card + Start order (full-width) → Last order → Featured → Announcements | 2 columns | Start order button stretches. Announcements stack |
| Medium 600–1023 | single column, max content width 840 | 3 columns | Store card and Last order side by side in one row |
| Expanded ≥ 1024 | 2 columns: left (Greeting, Store card, Last order) 1*, right (Featured, Announcements) 2* | 4 columns | No horizontal scrolling at any width (NFR-PLAT-02) |

Implemented with `{utu:Responsive Narrow=…, Normal=…, Wide=…}` on `Grid.ColumnDefinitions` width, `Grid.Row`/`Grid.Column` and `UniformGridLayout.MaximumRowsOrColumns`. The visual tree is the same at every width, so AutomationIds are stable across breakpoints.

### AutomationIds

| AutomationId | Element | Story / FR |
|---|---|---|
| `Home.Page` | page root | all |
| `Home.GreetingSection` | FeedView | US-HOME-05 |
| `Home.Greeting` | TextBlock "Good morning, Maya" | US-HOME-05 S1 / HOME-FR-009 |
| `Home.Rewards` | Button (points snapshot → Rewards) | US-HOME-05 S2 |
| `Home.Rewards.Points` | TextBlock points balance | US-HOME-05 S2 |
| `Home.Rewards.Progress` | ProgressBar + text "15 points to your next Reward" | US-HOME-05 S2 |
| `Home.SignInPrompt` | TextButton "Sign in to earn rewards" | US-HOME-05 S3 |
| `Home.StoreSection` | FeedView | US-HOME-02 |
| `Home.Store` | Button with Pickup Store name (opens StorePicker) | US-HOME-02 S5 / HOME-FR-006 |
| `Home.Store.Status` | text + icon "Open" / "Closed" | US-HOME-02 S1, S4 |
| `Home.Store.Estimate` | "Ready in ~10 min" | US-HOME-02 S1 / HOME-FR-004 |
| `Home.Store.NextOpening` | "Opens tomorrow at 7:00 AM" | US-HOME-02 S4 |
| `Home.Store.UnavailableReason` | reason text (temporarily/permanently closed) | edge case |
| `Home.Store.ChooseAnother` | Button "Choose another store" | edge case |
| `Home.StartOrder` | primary Button "Start order" / "Schedule pickup" / "Choose a store" | US-HOME-02 S2–S4 / HOME-FR-005 |
| `Home.Store.Retry` | retry in ErrorState | HOME-FR-010 |
| `Home.FeaturedSection` | FeedView | US-HOME-01 |
| `Home.ChooseStorePrompt` | InfoBar-style prompt + Button "Choose a store" (no store) | US-HOME-01 S3 / HOME-FR-003 |
| `Home.Featured.Item.<menuItemId>` | clickable card | US-HOME-01 S1, S4 |
| `Home.Featured.Item.<menuItemId>.Image` | Image | US-HOME-01 S1 |
| `Home.Featured.Item.<menuItemId>.Name` | TextBlock | US-HOME-01 S1 |
| `Home.Featured.Item.<menuItemId>.Price` | `PriceText` (absent when no store) | US-HOME-01 S1, S3 |
| `Home.Featured.Item.<menuItemId>.Availability` | `AvailabilityChip` (absent when no store) | US-HOME-01 S1, S2 |
| `Home.Featured.Retry` | retry in ErrorState | HOME-FR-010 |
| `Home.TopCategories.Item.<categoryId>` | category card (no-featured fallback) | edge case |
| `Home.LastOrderSection` | FeedView | US-HOME-03 |
| `Home.LastOrder` | card container | US-HOME-03 S1 |
| `Home.LastOrder.Date` | TextBlock | US-HOME-03 S1 |
| `Home.LastOrder.Summary` | TextBlock "2× Butter Croissant, 1× Oat Latte, 1× Sourdough Loaf and 2 more" | US-HOME-03 S1 |
| `Home.LastOrder.Total` | `PriceText` | US-HOME-03 S1 |
| `Home.LastOrder.OrderAgain` | Button "Order again" | US-HOME-03 S2 / HOME-FR-007 |
| `Home.LastOrder.Retry` | retry in ErrorState | HOME-FR-010 |
| `Home.AnnouncementsSection` | FeedView | US-HOME-04 |
| `Home.Announcement.<announcementId>` | card (clickable when linked) | US-HOME-04 S1, S2 |
| `Home.Announcement.<announcementId>.Title` | TextBlock | US-HOME-04 S1 |
| `Home.Announcement.<announcementId>.Body` | TextBlock | US-HOME-04 S1 |
| `Home.Announcement.<announcementId>.Image` | Image (optional) | US-HOME-04 S1 |
| `Home.Announcement.<announcementId>.Dismiss` | IconButton 44×44, Name "Dismiss <title>" | US-HOME-04 S3 |
| `Home.OfflineBanner` | shared `OfflineBanner` instance | HOME-FR-011 |

Accessibility: every card sets `AutomationProperties.Name` to a full sentence. For example: "Butter Croissant, $3.75, Low stock". Status and availability always pair text with an icon (NFR-A11Y-04). Keyboard tab order follows the reading order of the current breakpoint. Targets are at least 44×44.

### x:Uid strings (`Strings/en/Resources.resw`)

`Home.Featured.Header.Text` ("Fresh today"), `Home.ChooseStorePrompt.Text`, `Home.ChooseStorePrompt.Action.Content`, `Home.StartOrder.Asap`, `Home.StartOrder.Scheduled`, `Home.StartOrder.NoStore`, `Home.Store.Status.Open`, `Home.Store.Status.Closed`, `Home.Store.Estimate.Format` ("Ready in ~{0} min"), `Home.Store.NextOpening.Format`, `Home.Store.ChooseAnother.Content`, `Home.Store.AutomationName.Format`, `Home.TopCategories.Header.Text`, `Home.LastOrder.Header.Text` ("Your last order"), `Home.LastOrder.More.Format` ("and {0} more"), `Home.LastOrder.OrderAgain.Content`, `Home.Announcements.Header.Text`, `Home.Announcement.Dismiss.AutomationName.Format`, `Home.Greeting.Morning|Afternoon|Evening` ("Good morning, {0}"), `Home.Rewards.Points.Format`, `Home.Rewards.Progress.Format`, `Home.SignInPrompt.Content`, `Home.OfflineBanner.Format` ("Last updated {0}").

## Telemetry events (constants in `TelemetryEvents`)

| Event | When | Properties (no PII) | Ref |
|---|---|---|---|
| `home_content_shown` | first Value of `Featured` per launch | `elapsedMs`, `hasStore`, `fromCache` | SC-HOME-001, US-HOME-01 |
| `home_featured_selected` | featured tile tapped | `menuItemId`, `position`, `hasStore` | SC-HOME-002, US-HOME-01 |
| `home_order_started` | Start order activated | `mode` (Asap/Scheduled/NoStore) | SC-HOME-002, US-HOME-02 |
| `home_storepicker_opened` | store name / choose another / no-store start | `trigger` | US-HOME-02 |
| `home_store_status_shown` | store card Value rendered | `storeId`, `status` (open/closed/unavailable) | SC-HOME-004, US-HOME-02 |
| `home_reorder_started` | Order again tapped | `orderId` | SC-HOME-003, US-HOME-03 |
| `home_reorder_completed` | Cart opened after Reorder | `orderId`, `linesAdded`, `linesUnavailable` | SC-HOME-003, US-HOME-03 |
| `home_announcement_selected` | linked announcement tapped | `announcementId`, `linkType` | SC-HOME-004, US-HOME-04 |
| `home_announcement_dismissed` | dismiss tapped | `announcementId` | US-HOME-04 |
| `home_rewards_selected` | rewards snapshot tapped | none | US-HOME-05 |
| `home_signin_selected` | sign-in prompt tapped | none | US-HOME-05 |
| `home_section_failed` | any section enters Error | `section`, `errorType` | HOME-FR-010, NFR-OBS-02 |
