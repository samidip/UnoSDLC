# Layer 1: Requirements (Business Analyst)

> **Software-factory stage**: Design · **Role**: Business Analyst · **Status**: ✅ Gate passed (2026-12-04)

This layer turns a business idea into precise, testable, technology-agnostic user stories that
every later layer (human or agent) can build against. It answers **what** and **why**, never
**how**.

## Inputs → Outputs

| Inputs | Outputs (this layer owns) |
|---|---|
| Business idea: *"a cross-platform ordering app for a bakery chain"* | [product-brief.md](product-brief.md): vision, goals, scope, releases, risks |
| Stakeholder interests | [personas.md](personas.md): 4 personas, mapped to stories |
| Domain knowledge | [glossary.md](glossary.md): the shared vocabulary used in code and tests |
| Open questions | [decisions.md](decisions.md): 13 documented, reversible defaults |
| | [nfr.md](nfr.md): cross-cutting quality requirements (platform, a11y, perf, security...) |
| | [`specs/001…006`](../../specs/): **6 Spec Kit feature specs, 39 stories, 88 FRs** |
| | [story-map.md](story-map.md): journey × release view and walking skeleton |
| | [traceability.md](traceability.md): generated matrix that every later layer extends |

Technology decisions are **not** made here. They live in the
[constitution](../../.specify/memory/constitution.md), which every layer must obey.

## The six feature specs

| Spec | Area | Stories (P1/P2/P3) | What it covers |
|---|---|---|---|
| [001-home](../../specs/001-home/spec.md) | HOME | 5 (2/1/2) | What's fresh, start order, reorder card, announcements, greeting |
| [002-menu](../../specs/002-menu/spec.md) | MENU | 7 (4/2/1) | Categories, item detail & allergens, options, availability, search, filters, favorite |
| [003-stores](../../specs/003-stores/spec.md) | STORE | 5 (3/2/0) | Nearby, choose Pickup Store, search without location, details, map |
| [004-cart](../../specs/004-cart/spec.md) | CART | 6 (4/0/2) | Add, edit, persist/sync, revalidate, notes, promo |
| [005-order](../../specs/005-order/spec.md) | ORDER | 8 (2/5/1) | Checkout & pay, track, schedule, history, reorder, cancel, notify, delivery |
| [006-customer-account](../../specs/006-customer-account/spec.md) | ACCT | 8 (3/4/1) | Sign up/in, delete/export, profile, favorites, privacy, saved payment, loyalty |

Each spec follows Spec Kit's template: prioritized, **independently testable** stories with
Given/When/Then scenarios, edge cases, functional requirements, key entities, measurable success
criteria, and assumptions. Each one also has a passing `checklists/requirements.md`.

## ID conventions (the thread through the whole SDLC)

| Kind | Format | Example | Used later by |
|---|---|---|---|
| Story | `US-<AREA>-NN` | `US-ORDER-01` | PM work items, design screens, test names, commit messages |
| Functional req. | `<AREA>-FR-NNN` | `CART-FR-011` | Code comments, unit tests |
| Success criterion | `SC-<AREA>-NNN` | `SC-ORDER-002` | Telemetry events and dashboards |
| Non-functional | `NFR-<CAT>-NN` | `NFR-A11Y-04` | Lint rules, a11y audits, release checks |
| Decision | `D-NN` | `D-06` | Validation rules, PM release scope |

## How this layer was produced (repeatable by an agent)

The workflow uses [GitHub Spec Kit](https://github.com/github/spec-kit) (`specify` CLI 0.8.8, Claude
integration installed in `.claude/skills/`):

1. `specify init --here --integration claude --no-git`: scaffolds `.specify/` and the `/speckit-*` skills.
2. **`/speckit-constitution`**: ratify project principles (Uno Platform, design system, testing, a11y). → `.specify/memory/constitution.md`
3. **BA framing docs**: brief, personas, glossary, NFRs, decision log (this folder).
4. **`/speckit-specify <feature description>`** once per app area → `specs/NNN-area/spec.md` + `checklists/requirements.md`.
5. **`/speckit-clarify`**: open questions resolved as defaults and logged in `decisions.md`.
6. **Gate**: `node sdlc/01-requirements/scripts/validate-specs.mjs` checks IDs, priority order,
   scenarios, cross-references, and leftover clarification markers, then regenerates
   `traceability.md`. Use `--check` in CI.

## Definition of Ready (exit gate → Layer 2)

- [x] Every spec passes its quality checklist
- [x] Zero `[NEEDS CLARIFICATION]` markers; every open question is a logged decision
- [x] Every story has an ID, a priority with rationale, an independent test, and ≥1 Given/When/Then scenario
- [x] Every cross-reference (story, FR, NFR, decision) resolves: validator reports 0 errors
- [x] Traceability matrix generated
- [ ] Stakeholder sign-off on decisions marked "Proposed default" (D-13 needs Legal)

## Handoff to Layer 2 (Product Manager)

The PM consumes `specs/`, [story-map.md](story-map.md), and [decisions.md](decisions.md) to:
confirm release slicing, group stories into **app features** (navigation sections and screens),
sequence the build (starting with the walking skeleton), and run `/speckit-plan` and
`/speckit-tasks` per spec.

## Spec Kit vs. OpenSpec: where each fits

| | **Spec Kit** (used here) | **OpenSpec** (recommended for Layer 7) |
|---|---|---|
| Best at | Greenfield 0→1: constitution → spec → plan → tasks → implement | Brownfield 1→n: proposing *changes* to existing specs |
| Unit of work | A feature spec (`specs/NNN/spec.md`) | A change proposal with spec deltas (ADDED / MODIFIED / REMOVED requirements) |
| In this project | Defines the initial app (Layers 1–4) | Bugs and telemetry findings become change proposals that amend these specs, closing the loop |

Spec Kit's Given/When/Then scenarios map directly onto OpenSpec's `#### Scenario:` WHEN/THEN
blocks, so the same stories can move into OpenSpec's `openspec/specs/<capability>/spec.md`
format when the project shifts into maintenance mode.
