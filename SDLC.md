# Hearth & Crumb: An Agentic Software Factory on Uno Platform

A worked example of a full **agentic SDLC loop**, from a one-line business idea to a shipped,
observed, self-correcting app. The product is a fictional bakery chain's ordering app, built
in **.NET with Uno Platform** so that one codebase runs on iOS, Android, Windows, macOS, Linux, and
the Web.

Each SDLC role (BA, PM, Designer, Developer, Tester, CI/CD, Ops) is a **layer** with its own
folder, inputs, outputs, and exit gate. Agents do the work in each layer. Humans approve at the
gates. Stable IDs (`US-ORDER-01`, `CART-FR-011`, `SC-ORDER-002`...) carry the thread from
requirement to pixel to test to production telemetry, and back again.

## The loop

```mermaid
flowchart LR
  subgraph DESIGN[Design]
    L1[1 · Requirements<br/>BA · Spec Kit]
    L2[2 · Planning<br/>PM]
    L3[3 · Design system<br/>Designer · Claude Design]
  end
  subgraph CREATE[Create]
    L4[4 · Development<br/>Dev · Uno skills + MCP]
  end
  subgraph VERIFY[Verify]
    L5[5 · QA & lint<br/>Tester · Uno App MCP]
  end
  subgraph SHIP[Ship]
    L6[6 · Package & release<br/>CI/CD]
  end
  L7[7 · Operate<br/>Telemetry → bugs → fixes]
  L1 --> L2 --> L3 --> L4 --> L5 --> L6 --> L7
  L7 -- OpenSpec change proposal --> L1
  COLLAB{{Collaborate: specs, IDs & traceability shared by every layer}}
  COLLAB -.- L1 & L4 & L5 & L7
```

## Where Uno Platform fits in the factory

| Layer | Role | What the agent produces | Uno Platform's part |
|---|---|---|---|
| **1. Requirements** | Business Analyst | Brief, personas, specs, stories, NFRs | Sets the bar: *"one product on every device"* (NFR-PLAT-01), written into the constitution as a hard constraint |
| **2. Planning** | Product Manager | Features, releases, `plan.md` / `tasks.md` | One backlog for every platform, not one backlog per platform |
| **3. Design** | Designer | Design tokens, page mockups | Tokens map 1:1 to Uno Material/Themes color, type, and shape. Toolkit controls (TabBar, NavigationBar, Cards, Chips) are the component library |
| **4. Development** | Developer | XAML pages, MVUX models, services | **Uno Platform skills** ground the agent (MVUX, Navigation, Toolkit, Themes). The **Docs MCP** answers API questions. **Hot Reload / Hot Design** shorten each iteration |
| **5. Verification** | Tester | Unit, UI, and integration tests, lint, a11y | **Uno App MCP** drives the *running* app: find elements by AutomationId, tap, type, assert, screenshot on each target |
| **6. Ship** | CI/CD | Signed packages per target | One single-project solution → `dotnet publish` per target framework: APK/AAB, IPA, MSIX, macOS, Linux, WASM static site |
| **7. Operate** | SRE / team | Telemetry, crash triage, fixes | Same telemetry and logging pipeline on every platform. A fix goes back in one codebase and ships everywhere |
| **Collaborate** | Everyone | Shared specs, IDs, traceability | **Uno Platform Studio** is the shared surface for designers and developers, working on the live app |

## Repository layout

```
UnoSDLC/
├── README.md                     ← short intro
├── SDLC.md                       ← you are here: the story & the map
├── CLAUDE.md                     ← agent orientation (conventions, gates, where things live)
├── .specify/                     ← Spec Kit engine
│   ├── memory/constitution.md    ← ★ the rules: Uno stack, design system, test, a11y, gates
│   └── templates/ scripts/       ← spec/plan/tasks templates & helper scripts
├── .claude/skills/speckit-*/     ← /speckit-specify, -clarify, -plan, -tasks, -implement…
├── HearthCrumb.sln               ← the app (Layer 4)
├── src/                          ← HearthCrumb (Uno single project, all targets) · .Core (models, rules) · .Data (mock + API services)
├── tests/                        ← Core and Data unit tests · UITests (run by Layer 5) · mcp-ui/ (UI tests over the Uno App MCP, with a dashboard)
├── specs/                        ← ★ shared contract: one folder per app feature area
│   ├── 001-home/                 spec.md + checklists/ (L1) · plan, research, data-model, contracts/, quickstart, tasks (L2)
│   ├── 002-menu/
│   ├── 003-stores/
│   ├── 004-cart/
│   ├── 005-order/
│   └── 006-customer-account/
└── sdlc/                         ← one folder per layer: each role's own artifacts
    ├── 01-requirements/          ✅ BA: brief, personas, glossary, decisions, NFRs, story map, traceability
    ├── 02-planning/              ✅ PM: feature map, backlog, release plan, decisions, foundation plan, integration review
    ├── 03-design/                ✅ Designer: tokens → XAML/CSS, design system, canvas mockups, screen specs, design review
    ├── 04-development/           ⏳ Developer: agent brief, dev gate → trace.json, running-app screenshots (app in /src, tests in /tests)
    ├── 05-verification/          ⏳ Tester
    ├── 06-ship/                  ⏳ CI/CD
    └── 07-operate/               ⏳ Telemetry & the feedback loop
```

**Separation of concerns**: `specs/` is the shared contract and changes only through Layer 1
(or Layer 7 change proposals). `sdlc/NN-*` holds the artifacts one role owns. The constitution
holds the technology rules. Feature specs stay technology-agnostic, so a spec could outlive a
framework change.

## Progress

| # | Layer | Status | Start here |
|---|---|---|---|
| 1 | Requirements | ✅ Gate passed: 6 specs · 39 stories · 88 FRs | [sdlc/01-requirements/README.md](sdlc/01-requirements/README.md) |
| 2 | Planning | ✅ Gate passed: 14 features · 40 work items · 12 iterations · 703 tasks (48 foundation + 655 feature) | [sdlc/02-planning/README.md](sdlc/02-planning/README.md) |
| 3 | Design | ✅ Gate passed: 56/56 contrast pairs · 49 boards · 21 screens × 2 breakpoints · 32/32 P1/P2 stories · [mockups](https://claude.ai/artifact/6JjP1pidnAomsgDcnto8Vi) | [sdlc/03-design/README.md](sdlc/03-design/README.md) |
| 4 | Development | ⏳ I0 foundation ✅ · I1 walking skeleton ✅ · I2 store, options, cart ✅: 13/39 stories built · 355 unit tests and 31 MCP UI tests pass · O-1 store time zone fixed via change request PCR-01 · 26 defects caught in the running app across I0–I2 | [sdlc/04-development/README.md](sdlc/04-development/README.md) |
| 5 | Verification | ⏳ | |
| 6 | Ship | ⏳ | |
| 7 | Operate | ⏳ | |

## Running the gates

```bash
node sdlc/03-design/scripts/build-tokens.mjs           # Layer 3: tokens → XAML + CSS, WCAG contrast gate
node sdlc/03-design/scripts/validate-design.mjs        # Layer 3: board lint + screen/story coverage → canvas.json, trace.json
node sdlc/02-planning/scripts/validate-plan.mjs        # Layer 2: backlog, feature map, plans, tasks → writes trace.json
node sdlc/01-requirements/scripts/validate-specs.mjs   # Layer 1: specs → regenerates traceability.md (merges every layer's trace.json)
# add --check to either for CI mode (validate only, write nothing)
```

> Hearth & Crumb is fictional. Any resemblance to a real bakery is coincidental.
