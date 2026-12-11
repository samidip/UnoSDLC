# Layer 2: Planning (Product Manager + Tech Lead)

> **Software-factory stage**: Design · **Roles**: Product Manager (what and when), Tech Lead (how, in plan form) · **Status**: ✅ Gate passed (2026-12-07): 6/6 plans · 703 tasks · 0 errors

This layer turns 39 technology-agnostic stories into a sequenced, sized plan that agents can
build: **which app features** the stories become, **when** each ships, and **exactly which
tasks** implement it. Here, for the first time, the constitution's Uno Platform decisions
are applied to concrete work.

## Inputs → Outputs

| Inputs (from Layer 1) | Outputs (this layer owns) |
|---|---|
| `specs/*/spec.md` (39 stories, 88 FRs) | [feature-map.md](feature-map.md): 14 app features, information architecture, 23-screen route inventory |
| [story-map.md](../01-requirements/story-map.md), suggested releases | [backlog.md](backlog.md): ranked work items with feature, release, iteration, size, dependencies (**source of truth**) |
| [decisions.md](../01-requirements/decisions.md) (D-01…D-13) | [release-plan.md](release-plan.md): iteration goals, dates, platform matrix, exit criteria, Definition of Done |
| [constitution](../../.specify/memory/constitution.md) | [pm-decisions.md](pm-decisions.md): PD-01…PD-11 |
| | [foundation/plan.md](foundation/plan.md) + [tasks.md](foundation/tasks.md): the shared app foundation (Iteration 0) every feature builds on |
| | `specs/NNN/plan.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`, `tasks.md`: Spec Kit plan + tasks per spec |
| | [integration-review.md](integration-review.md): cross-spec seam conflicts resolved, foundation change requests folded into foundation v1.1 |
| | `trace.json`: generated; fills *Feature* and *Release* in the [traceability matrix](../01-requirements/traceability.md) |

## How the work is broken up

```mermaid
flowchart LR
  S[39 stories<br/>6 specs by business area] --> F[14 app features<br/>by navigation surface]
  F --> B[Backlog: 40 story work items<br/>+ 4 enablers · R1 · R2 · R3]
  B --> I[12 iterations<br/>I0 foundation + walking skeleton first]
  S --> P[Spec Kit plan per spec<br/>research · data model · contracts]
  P --> T[tasks.md per spec<br/>tests → implementation → Uno App MCP check]
  FND[Foundation plan<br/>solution · shell · services · conventions] --> P
```

1. **Stories → features** ([feature-map](feature-map.md)): the BA's areas (Home, Menu, Cart…) become the surfaces a customer navigates. Four tabs plus global Pickup Store and Cart.
2. **Features → backlog** ([backlog](backlog.md)): stories are ranked by the walking skeleton first, then dependency, then value. US-ORDER-01 is split card-first (PD-02).
3. **Backlog → iterations** ([release-plan](release-plan.md)): 2-week iterations, with hardening iterations before each release.
4. **Foundation first** ([foundation](foundation/plan.md)): one plan defines the solution layout, naming, services, mock data, navigation, breakpoints, and test strategy, so six feature plans can be produced **in parallel** without drifting apart.
5. **Specs → plan + tasks, in parallel**: six planning agents ran Spec Kit's `/speckit-plan` and `/speckit-tasks` process, one per spec, against the shared foundation. Each task list is organized by story. Each story has **tests first, then implementation, then a Uno App MCP verification** in the running app.
6. **Integration review** ([integration-review](integration-review.md)): the Tech Lead compares the six plans' cross-spec assumptions, resolves the conflicts (IC-01…06), and folds 27 change requests into foundation v1.1.

| Spec | Tasks | Notable research decisions |
|---|---|---|
| [001-home](../../specs/001-home/plan.md) | 61 | Independent FeedView per section; sold-out featured items hidden and backfilled |
| [002-menu](../../specs/002-menu/plan.md) | 100 | Virtualized `ListView`; ChipGroup ↔ list category selector via `Responsive`; 30 s availability poll |
| [003-stores](../../specs/003-stores/plan.md) | 94 | Geolocator per platform (manual search on Skia Desktop); Mapsui recommended for the map spike |
| [004-cart](../../specs/004-cart/plan.md) | 101 | Service + messaging rather than app-wide state; offline outbox; idempotent add |
| [005-order](../../specs/005-order/plan.md) | 161 | Client idempotency key + reconciliation; 15 s ETag status polling; hosted card entry + native wallets |
| [006-customer-account](../../specs/006-customer-account/plan.md) | 143 | Uno custom + OIDC auth providers; `MemberGuard`; `ISecureStorage` for Desktop |

## Where Uno Platform shows up in planning

| Planning concern | Uno Platform answer | Source |
|---|---|---|
| One plan for 6 platforms | Single `Uno.Sdk` project, 4 TFMs (desktop covers Windows/macOS/Linux) | Uno.Sdk docs, Uno 7 notes |
| Feature set | `UnoFeatures`: Material, Toolkit, MVUX, Navigation, HttpKiota, Storage, Authentication… | Uno.Sdk features table |
| Shell per form factor | Responsive shell: TabBar ↔ NavigationView (PD-03) | `uno-navigation-responsive-shell` skill |
| Testable UI states | MVUX `FeedView` states + Hot Testing feed mocks | MVUX docs |
| Agent-verifiable stories | Uno App MCP verifies each story's Independent Test in the running app | constitution IV |
| Known platform gaps | MapControl is Android/iOS only → spike (PD-09) | Uno MapControl docs |

## Gate: Definition of Ready → Layer 3 (Design) and Layer 4 (Development)

Run `node sdlc/02-planning/scripts/validate-plan.mjs`. It checks:

- every story is mapped to exactly one feature, scheduled in the backlog with a release and iteration, and consistent between the two
- every spec has `plan.md`, `research.md`, `data-model.md`, `quickstart.md`, `contracts/*.yaml`, `contracts/ui-contract.md`, `tasks.md`
- every plan passes its Constitution Check, links the foundation plan, and has no unresolved clarifications
- every `tasks.md` follows the strict Spec Kit task format with sequential IDs and file paths, and **every story has implementation, test, and Uno App MCP verification tasks**

On success it writes `trace.json`. Then re-run `node sdlc/01-requirements/scripts/validate-specs.mjs`
to refresh the traceability matrix.

## Handoff

- **To Layer 3 (Designer)**: the [screen & route inventory](feature-map.md#screen--route-inventory-handoff-to-layer-3-design), breakpoints, and the `ui-contract.md` for each spec (states, AutomationIds). The design tokens replace `Themes/ColorPaletteOverride.xaml`.
- **To Layer 4 (Developer)**: `foundation/tasks.md` first (I0), then `specs/NNN/tasks.md` in backlog order. `/speckit-implement` runs per spec.
- **To Layer 5 (Tester)**: each spec's `quickstart.md` (IMockControl setups + Uno App MCP steps) and the UI-test naming convention `US_<AREA>_NN_S<n>_*`.
