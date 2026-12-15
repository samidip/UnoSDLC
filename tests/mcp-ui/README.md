# MCP UI tests

Small end-to-end tests for every screen built so far. Each test drives the running desktop app
through the **Uno Platform App MCP** (`dotnet dnx -y uno.devserver --mcp-app`), finding and acting on
elements only by AutomationId, the same way an agent does during development.

This folder is separate from `tests/HearthCrumb.UITests` (the Uno.UITest suite that Layer 5 runs). It
needs only Node 22 and the .NET SDK: there are no npm packages.

## Run

| What | Command |
|---|---|
| All tests | `node tests/mcp-ui/runner/run.mjs` |
| One or more tests | `node tests/mcp-ui/runner/run.mjs cart-add-item checkout-place-order` |
| One screen | `node tests/mcp-ui/runner/run.mjs --screen OrderStatus` |
| List tests | `node tests/mcp-ui/runner/run.mjs --list` |
| Dashboard | `node tests/mcp-ui/runner/serve.mjs`, then open http://localhost:4517 |
| Static snapshot | `node tests/mcp-ui/runner/export.mjs` writes `snapshot/` (results only, no run buttons) |

The runner starts the app (`uno_app_start`, `net10.0-desktop`) if no app is connected, or reuses the
one that is running. The CLI exits 0 only when every selected test passes, so it can gate a script.

The dashboard lists every test by screen with its stories and requirement IDs. Beside each test it
shows the design mockup and the screenshots the test took. You can run all tests, only the failed
ones, or one test, and watch the steps tick through with a live view of the app.

## How a test works

A test is one JSON file in `tests/`:

```json
{
  "id": "itemdetail-quantity",
  "title": "Item detail shows price and the total follows the quantity",
  "screen": "ItemDetail", "area": "MENU",
  "stories": ["US-MENU-03"], "refs": ["MENU-FR-005"],
  "mockup": "sdlc/03-design/mockups/menu/ItemDetail-Compact.png",
  "setup": { "size": "compact", "store": "elm-street", "tab": "Menu" },
  "steps": [
    { "chip": "Pastries" },
    { "invoke": "Menu.Item.almond-croissant" },
    { "expect": "ItemDetail.AddToCart", "equals": "Add to cart · $4.75" },
    { "invoke": "ItemDetail.QuantityIncrease" },
    { "expect": "ItemDetail.AddToCart", "equals": "Add to cart · $9.50" },
    { "screenshot": "Quantity 2" }
  ]
}
```

**Setup** gives every test a known world through the hidden DevPanel (F035: seven taps on the
version label on the Account tab). It:

1. backs out to the tab shell;
2. resizes the window;
3. resets device state, sets latency to 0 and signs out to Guest;
4. freezes the clock at 7:45 AM Seattle;
5. applies any scenarios and chooses a store;
6. opens the requested tab.

| Setup key | Values |
|---|---|
| `size` | `compact` (390×844), `medium` (800×900), `expanded` (1280×800), or `[w, h]` |
| `clock` | `morning` (default, 7:45 AM Seattle), `evening` (7:30 PM), `real` |
| `scenario` | a DevPanel scenario name, or a list applied in order (`active-order`, `order-ready`, `cart-with-items`, `store-pike-place-paused`…) |
| `store` | a store id to choose through the StorePicker (`elm-street`) |
| `tab` | `Home` (default), `Menu`, `Orders`, `Account` |

**Steps** each become one or more `uno_app_*` calls:

| Step | Does | MCP tool |
|---|---|---|
| `{ "invoke": id }`, `toggle`, `select` | the element's automation pattern | `uno_app_element_peer_action` |
| `{ "type": id, "text": "…" }` | focus and type | `uno_app_type_text` |
| `{ "setValue": id, "value": "…" }` | set a value pattern | `uno_app_element_peer_action` |
| `{ "expect": id, … }` | waits up to `timeout` ms (default 8000) for `visible`, `absent`, `equals`, `contains`, `matches` (regex) or `checked` (true/false, toggle state) | `uno_app_find_elements` |
| `{ "tab": "Menu" }` | the TabBar item or the NavigationView item, whichever is showing | `uno_app_element_peer_action` (select) |
| `{ "chip": "Pastries" }` | the chip whose label matches | `uno_app_find_elements` + toggle |
| `{ "listItem": id, "text": "Breads" }` | the list item whose label matches | `uno_app_find_elements` + select |
| `{ "chooseStore": "elm-street" }` | StoreChip → StorePicker → Order from here | several |
| `{ "back": true }` | the visible back button | `uno_app_element_peer_default_action` |
| `{ "resize": "expanded" }` | window size | `uno_app_resize` |
| `{ "screenshot": "label" }` | saved with the result | `uno_app_get_screenshot` |
| `{ "wait": ms }` | pause | |

Any step can carry `"say": "…"` to replace its generated description. A failing step takes a
screenshot and stops the test.

## Results

Each run writes to `results/<run-id>/`: `run.json` plus each test's screenshots. `results/latest.json`
keeps the newest result per test, so running one test doesn't erase the others. The last 10 runs are
kept. `results/` and `snapshot/` are git-ignored.

## Files

| Path | What |
|---|---|
| `runner/mcp-client.mjs` | minimal MCP stdio client (JSON-RPC, routes app tools through `uno_execute_tool`) |
| `runner/engine.mjs` | steps, setup fixture, waits, screenshots |
| `runner/suite.mjs` | runs a set of tests, writes results |
| `runner/run.mjs` | CLI |
| `runner/serve.mjs` | dashboard server (one MCP connection, SSE progress, live screenshot) |
| `runner/export.mjs` | static snapshot |
| `dashboard/index.html` | the dashboard page (also the snapshot page) |
| `tests/*.json` | the tests |

## Notes

- Category chips carry `Menu.Category.<id>` on the chip itself (O-3 fixed in I2), so tests can
  `toggle` a chip by id; the `chip` step (by label) still works and skips a chip that is already checked.
- The menu keeps its selected category across a device reset and a store change (O-2), so menu tests
  pick a category explicitly rather than assuming the first one.
- Setup fails if a tab page other than the one asked for is visible. This caught the I2 tab overlap,
  where menu tests had been passing against a hidden menu.
- After a code change, close the running app (or `uno_app_restart`) before a run: the runner attaches
  to whatever app is already running.
- DevPanel commands are async: setup waits for each button to re-enable before the next command.
  Without that wait, a slow reset could clear the store chosen right after it.
- The suite runs against the default Simple theme. If you turned Settings → Simple design system off on this machine, turn it
  back on first: a device reset doesn't change it, and `settings-toggles` checks it.
- Hot Reload doesn't work in this solution yet (O-11). After a code change, restart the app (the
  dashboard keeps working; the runner reattaches).
