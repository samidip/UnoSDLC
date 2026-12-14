---
name: "ui-test-runner"
description: "Bring up, run, or refresh the Hearth & Crumb MCP UI tests (tests/mcp-ui). Use when the user says 'bring up the UI test runner', 'open the UI test dashboard', 'run the UI tests', 'run the <screen> UI tests', 'publish the UI test results', or wants to add a UI test for a screen."
argument-hint: "Optional: test ids, a screen name, 'run all', or 'snapshot'"
---

# UI test runner (tests/mcp-ui)

Small end-to-end UI tests that drive the running desktop app through the Uno App MCP. Full reference:
`tests/mcp-ui/README.md`. Run every command from the repo root.

## "Bring up the UI test runner" (the dashboard page)

1. Check whether it is already up:
   `curl -s -o /dev/null -w '%{http_code}' localhost:4517/`. A `200` means it is running: skip to step 3.
2. Start it in the background so it outlives the command:
   `node tests/mcp-ui/runner/serve.mjs` with the Bash tool's `run_in_background: true`. Use `--port <n>` if 4517 is taken.
   Wait about 2 s, then repeat the curl check until it returns 200.
3. Tell the user to open **http://localhost:4517**. Explain that:
   - "Run all tests", "Run failed" and "Run this test" drive the app;
   - the first run starts the app (`net10.0-desktop`, about a minute) if none is connected;
   - later runs reuse the open app.

Don't start the app yourself first: the runner does it. Don't run the tests unless the user asks.

## "Run the UI tests" (no page)

| Ask | Command |
|---|---|
| all | `node tests/mcp-ui/runner/run.mjs` |
| some tests | `node tests/mcp-ui/runner/run.mjs <id> [<id>…]` (ids: `--list`) |
| one screen | `node tests/mcp-ui/runner/run.mjs --screen <Shell, Home, StorePicker, Menu, ItemDetail, Cart, Checkout, OrderStatus, SignUp or Settings>` |

Use a 10-minute timeout; the whole suite (47 tests) takes about 3 minutes once the app is up. The command exits 1 if any test fails.
For a failure, show the failing step's error and Read the `failure` screenshot under
`tests/mcp-ui/results/<run-id>/<test-id>/`. Tell the user whether the cause is the app or the test.

## "Publish / refresh the UI test results"

1. Run `node tests/mcp-ui/runner/export.mjs`. It writes `tests/mcp-ui/snapshot/`.
2. Republish that folder with `publish_files` to the existing artifact `764a4be5-db5a-491a-a05f-b53651ffb3a3`, titled "Hearth & Crumb UI Tests".
   - Call `list_files` first.
   - Send `index.html`, `data.json` and every `img/*.jpg`, with `mode: "replace"`.

The snapshot shows results only; it cannot run tests.

## Adding a test

Add a JSON file to `tests/mcp-ui/tests/` following the README's step table. Give it:

- an id;
- a title and screen;
- its stories and refs;
- a mockup path under `sdlc/03-design/mockups/`;
- a `setup` (size / clock / scenario / store / tab) and steps.

Only use AutomationIds that exist in the XAML or in the screen spec (`sdlc/03-design/screens/`). Run the new test twice to confirm it is stable.

## Gotchas

- Hot Reload doesn't work in this solution (O-11). After app code changes, restart the app with the
  Uno App MCP's `uno_app_restart`, or close it; the runner reattaches or relaunches.
- Category chips have `Menu.Category.<id>` on the chip (`toggle` by id), or use the `chip` step by label.
- A test that passes once and fails on the next run usually means mock state that a device reset doesn't restore: fix it in the area's `Reset<Area>()`.
- Stop the dashboard with `pkill -f tests/mcp-ui/runner/serve.mjs`.
