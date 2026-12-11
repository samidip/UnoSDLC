---
name: "infographic"
description: "Bring up or refresh the Hearth & Crumb traceability infographic (stories → requirements → mockups → running app). Use when the user says '/infographic', 'bring up the infographic', 'open the traceability page', or 'refresh/republish the infographic'."
argument-hint: "Optional: 'refresh' to rebuild and republish, or 'local' to preview it on this machine"
---

# Traceability infographic

One page that ties every user story to its requirements, success criteria, mockups, code and running-app screenshots, with a trace
grid per SDLC layer. Source: `sdlc/04-development/trace-infographic/` (`build.mjs` writes `site/data.json` and `site/img/`; `site/index.html`
is the page). Published as the artifact **"Hearth & Crumb Traceability"**:

- slug `f5587c94-fae1-4cb2-b85d-4a80d8d596ed`
- link https://claude.ai/artifact/XJBqwhozhzZ1E58KHWgtbe (private to the user until they share it)

Run every command from the repo root.

## "/infographic" with no argument: bring it up

1. Open the published page in the user's browser: `open https://claude.ai/artifact/XJBqwhozhzZ1E58KHWgtbe`, and give them the link.
2. Check whether it is stale. Compare `built` in `sdlc/04-development/trace-infographic/site/data.json` and the number of
   **Built** stories it shows (`stories[].status`) with the dev gate's "stories built N" (`node sdlc/04-development/scripts/validate-dev.mjs`).
   If the page is behind (fewer stories built, or screenshots newer than `built` in `sdlc/04-development/screenshots/`), say so in one line and
   offer `/infographic refresh`. Don't refresh unasked.

## "/infographic refresh": rebuild and republish

1. If new screens or iterations have screenshots in `sdlc/04-development/screenshots/`, update the `app` map in `build.mjs`
   (`{ c: shot('<compact file>'), e: shot('<expanded file>') }` per screen, without `.png`). Prefer the latest iteration's shots.
2. Make sure the traceability matrix is current: `node sdlc/04-development/scripts/validate-dev.mjs`, then
   `node sdlc/01-requirements/scripts/validate-specs.mjs` (merges trace.json; must report 0 errors).
3. Rebuild: `node sdlc/04-development/trace-infographic/build.mjs`. Check its summary line (stories, FRs, screens, boards, screens running).
4. Republish with `publish_files` to slug `f5587c94-fae1-4cb2-b85d-4a80d8d596ed`:
   - call `get_artifact` (for `base_version`) and `list_files` first;
   - send `index.html`, `data.json` and every file under `img/` from `site/`, with `mode: "replace"`;
   - add a short version label such as `I2`.
5. Open the link (step 1 above) and tell the user what changed (stories built, new screenshots).

## "/infographic local": preview on this machine

The page fetches `data.json`, so it needs a server, not `file://`:

1. `python3 -m http.server 4518 --directory sdlc/04-development/trace-infographic/site` with the Bash tool's `run_in_background: true`.
2. Wait until `curl -s -o /dev/null -w '%{http_code}' localhost:4518/` returns 200, then `open http://localhost:4518` and give the link.
3. Stop it with `pkill -f 'http.server 4518'`.

Use this to check a rebuild before republishing.
