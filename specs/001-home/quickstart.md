# Quickstart: Validate Home & Discovery (001-home)

How a developer or agent runs Home in mock mode and checks each story's Independent Test in the
running app. Conventions are in the [foundation plan](../../sdlc/02-planning/foundation/plan.md). AutomationIds are listed in [contracts/ui-contract.md](contracts/ui-contract.md).

## 1. Prerequisites

- Foundation F001–F038 are complete. The shell runs with the DevPanel.
- Dependencies are in place for the story under test (see [plan.md](plan.md#cross-spec-dependencies-consumed-not-defined-here)):
  - US-HOME-01/02 need 002 (menu, availability, ItemDetail) and 003 (StorePicker, Pickup Store).
  - US-HOME-03 needs 005 Reorder and 004 Cart.
  - US-HOME-05 needs 006 sign-in and loyalty.
- `src/HearthCrumb/appsettings.development.json`:

  ```json
  { "DataMode": "Mock", "Features": { "HomeReorder": true, "HomeAnnouncements": true, "HomeRewards": true } }
  ```

- The unit tests are green:

  ```bash
  dotnet test tests/HearthCrumb.Core.Tests --filter FullyQualifiedName~Home
  dotnet test tests/HearthCrumb.Data.Tests --filter FullyQualifiedName~Home
  ```

## 2. Seed data (`src/HearthCrumb.Data/Mock/Seed/content.json`)

| Content | Seed |
|---|---|
| Chain-wide placements | 10 items, priorities 1–10 (shows the 8-item limit). Includes `butter-croissant`, `sourdough-loaf`, `pain-au-chocolat`, `oat-latte` |
| Elm Street placements | `cardamom-bun` (priority 1), `sourdough-loaf` (priority 2) |
| Announcements | `holiday-hours` (all stores, links to Store `elm-street`), `winter-menu` (links to Category `seasonal`, has image), `gingerbread-launch` (links to MenuItem `gingerbread-loaf`), `oat-milk-week` (oldest; becomes the 4th active announcement, so it is hidden by the limit of 3), `thanksgiving-preorder` (ended 2026-11-28) |
| Member (from 006 seed `members.json`) | Maya: has 5 past orders, the last one with 5 lines; 35 Loyalty Points |
| Mock clock | `IMockControl.SetNow` defaults to 2026-12-07 08:00 local time (Elm Street open) |

## 3. Start the app with the Uno App MCP

1. Run `uno_health`. If the app tools are behind discovery, run `uno_discover_tools` once and then call each tool through `uno_execute_tool`.
2. Start the app with `uno_app_start(projectPath: "src/HearthCrumb/HearthCrumb.csproj", targetFramework: <tfm>, connectionTimeoutSeconds: 120)`:
   - Desktop: `net10.0-desktop`
   - WebAssembly: `net10.0-browserwasm`
   - Android: `net10.0-android` (phone emulator)
3. Assert that `Home.Page` is present with `uno_app_find_elements(automationId: "Home.Page")`.
4. Open the DevPanel (7 taps on the version label in Account, F035) to run any `DevPanel.<Action>` below. Return to the Home tab with `Main.Tab.Home`.
5. Take screenshots:
   - **Compact**: a window about 400 px wide on Desktop or WebAssembly, and the Android phone.
   - **Expanded**: about 1280 px wide on Desktop or WebAssembly.

   Save them as `home-<story>-<scenario>-<tfm>-<compact|expanded>.png`.
6. After editing XAML or C#, call `uno_app_hot_reload_status(file, waitForMs: 10000)`. Do not restart. Close the app with `uno_app_close`.

The DevPanel actions marked FCR-03 (`FailNextRequest`, `SetLatency`, `ResetDeviceState`) depend on that foundation change request.

## 4. Validate each story

### US-HOME-01: See what's fresh today (P1)

| Scenario | Setup (DevPanel / IMockControl) | Act | Expect |
|---|---|---|---|
| S1 | Pickup Store = Elm Street (choose it via `Home.Store` → StorePicker) | open Home | ≤ 8 `Home.Featured.Item.*` items. `cardamom-bun` comes first. Each item has `.Image`, `.Name`, `.Price`, `.Availability` |
| S2 | `SetAvailability(elm-street, sourdough-loaf, SoldOut)` | reload Home (pull to refresh) | `Home.Featured.Item.sourdough-loaf` is absent. The grid backfills to 8 items |
| S3 | `ResetDeviceState` (no Pickup Store) | open Home | `Home.ChooseStorePrompt` is visible. Featured items have no `.Price` and no `.Availability` |
| S4 | as S1 | tap `Home.Featured.Item.butter-croissant` | the ItemDetail page shows Butter Croissant |
| Edge: no featured items | `SetAvailability` SoldOut for all featured items at Elm Street | reload | `Home.TopCategories.Item.*` appear instead of an empty section |

Screenshots: S1 and S3 at compact and expanded widths.

### US-HOME-02: Start an order in one step (P1)

| Scenario | Setup | Act | Expect |
|---|---|---|---|
| S1 | Elm Street, `SetNow` 08:00 | open Home | `Home.Store` = "Elm Street". `Home.Store.Status` = "Open". `Home.Store.Estimate` matches "Ready in ~N min" |
| S2 | as S1 | tap `Home.StartOrder` | the Menu is scoped to Elm Street |
| S3 | `ResetDeviceState` | tap `Home.StartOrder`, then choose Elm Street in StorePicker | StorePicker opens. After the choice the Menu opens |
| S4 | `SetNow` to a time outside Elm Street's seeded hours (e.g., 21:30) | open Home | `Home.Store.Status` = "Closed". `Home.Store.NextOpening` is visible. `Home.StartOrder` reads "Schedule pickup". There is no `Home.Store.Estimate` |
| S5 | as S1 | tap `Home.Store` | StorePicker opens. Choosing another store updates `Home.Store` without a restart |
| Edge: offline | `SetOffline(true)` | open Home, then tap `Home.StartOrder` | `Home.OfflineBanner` shows "Last updated …". The cached Menu opens |
| Edge: store unavailable | mark Elm Street not accepting orders (003 mock control) | open Home | `Home.Store.UnavailableReason` and `Home.Store.ChooseAnother` are visible |

### US-HOME-03: Reorder my usual (P2)

| Scenario | Setup | Act | Expect |
|---|---|---|---|
| S1 | sign in as Maya (006 seed) | open Home | `Home.LastOrder.Date`, `.Summary` (3 lines + "and 2 more"), `.Total` |
| S2 | as S1 | tap `Home.LastOrder.OrderAgain` | the Cart opens with the reordered lines. This takes 2 steps or fewer (SC-HOME-003) |
| S3 | sign out (Guest), then sign in as a seeded Member with no orders | open Home | `Home.LastOrder` is absent and there is no placeholder |

### US-HOME-04: Bakery announcements (P3)

| Scenario | Setup | Act | Expect |
|---|---|---|---|
| S1 | default seed | open Home | `Home.Announcement.gingerbread-launch`, `.winter-menu`, and `.holiday-hours` appear in that order (most recent first). `oat-milk-week` does not appear (limit of 3) |
| S2 | as S1 | tap `Home.Announcement.winter-menu` | the Menu opens on the Seasonal category |
| S3 | as S1 | tap `Home.Announcement.holiday-hours.Dismiss`, then `uno_app_restart` | `holiday-hours` stays hidden. `oat-milk-week` takes its place |
| S4 | default seed | open Home | `Home.Announcement.thanksgiving-preorder` is absent. Then `SetNow` past the `winter-menu` end date, reload Home, and confirm it is absent too |
| Edge: slow section | `SetLatency(content, 10s)` (FCR-03) | open Home | Featured and the store card render before the announcements finish loading |

### US-HOME-05: Greeting and rewards (P3)

| Scenario | Setup | Act | Expect |
|---|---|---|---|
| S1 | Maya signed in, `SetNow` 08:00 | open Home | `Home.Greeting` = "Good morning, Maya" |
| S2 | as S1 | open Home, then tap `Home.Rewards` | `Home.Rewards.Points` = 35. `Home.Rewards.Progress` = "15 points to your next Reward". Tapping opens Rewards |
| S3 | Guest | open Home | `Home.SignInPrompt` is visible. There is no `Home.Greeting` and no `Home.Rewards` |

## 5. Section independence (HOME-FR-010)

Run `FailNextRequest(content)` (FCR-03), then reload Home. Expect `Home.Featured.Retry` to be visible while `Home.StartOrder` stays usable. Tap retry: the featured items load.

## 6. Done criteria

- Every scenario above is observed on Desktop, WebAssembly and Android, with compact and expanded screenshots for Desktop and WebAssembly.
- `dotnet test tests/HearthCrumb.UITests --filter FullyQualifiedName~Home` is green.
- The `home_*` telemetry events appear in the `LoggingTelemetry` output for the actions above.
