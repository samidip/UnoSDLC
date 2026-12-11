# Hearth & Crumb: Agentic SDLC on Uno Platform

A fictional bakery ordering app (.NET + Uno Platform, all targets) built as a layered, agent-driven
SDLC. Read `SDLC.md` for the story and map.

## Where things live
- `.specify/memory/constitution.md`: **the rules**. Tech stack, design-system, test, a11y, and gate requirements. Obey it in every layer.
- `specs/NNN-area/spec.md`: the shared contract (technology-agnostic). Change only via Layer 1 (or a Layer 7 change proposal).
- `sdlc/NN-layer/`: each role's own artifacts. Write only to the folder of the layer you are working in.
- `sdlc/01-requirements/glossary.md`: use these terms for types, routes, and events. Don't invent synonyms.

## Conventions
- Reference IDs in every downstream artifact: stories `US-<AREA>-NN`, requirements `<AREA>-FR-NNN`, success criteria `SC-<AREA>-NNN`, NFRs `NFR-<CAT>-NN`, decisions `D-NN`.
- Areas: HOME, MENU, STORE, CART, ORDER, ACCT.
- After editing any spec or requirements doc, run `node sdlc/01-requirements/scripts/validate-specs.mjs` (must report 0 errors).
- Uno Platform work: use the Uno Platform skills and docs MCP for grounding, and verify behavior in the running app with the Uno App MCP.

<!-- SPECKIT START -->
For technologies, project structure, conventions, and shell commands, read the current plans:
- Shared foundation (read first): sdlc/02-planning/foundation/plan.md
- Per feature: specs/<NNN-area>/plan.md, plus its tasks.md, data-model.md, contracts/, and quickstart.md
- Build order and iterations: sdlc/02-planning/backlog.md
- After planning edits, run node sdlc/02-planning/scripts/validate-plan.mjs (must report 0 errors)

Design (Layer 3):
- Design system and component → Uno style mapping: sdlc/03-design/design-system.md
- Per-screen handoff specs (layout, components, AutomationIds, states): sdlc/03-design/screens/
- Theme XAML is generated: edit sdlc/03-design/tokens/hearth-crumb.tokens.json, then run node sdlc/03-design/scripts/build-tokens.mjs (never hand-edit generated/)
- After design edits, run node sdlc/03-design/scripts/validate-design.mjs (must report 0 errors)
<!-- SPECKIT END -->

UI tests over the Uno App MCP (tests/mcp-ui):
- "Bring up the UI test runner" → `node tests/mcp-ui/runner/serve.mjs` (background), then http://localhost:4517. Details: `.claude/skills/ui-test-runner/SKILL.md` and `tests/mcp-ui/README.md`
- Run from the CLI: `node tests/mcp-ui/runner/run.mjs [ids…|--screen <Screen>]`
- Traceability infographic (stories → requirements → mockups → running app): `/infographic` opens it, `/infographic refresh` rebuilds and republishes. Details: `.claude/skills/infographic/SKILL.md`
