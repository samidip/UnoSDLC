<!--
Sync Impact Report
- Version change: template → 1.0.0 (initial ratification)
- Principles added: I–VIII (all new)
- Sections added: Technology Constraints, SDLC Layers & Quality Gates, Governance
- Templates requiring updates: none (plan-template "Constitution Check" reads gates from this file) ✅
- Follow-up TODOs: none

- Version change: 1.0.0 → 1.0.1 (2026-12-15, clarification)
- Rationale: Uno Platform Studio builds support only Uno's Simple theme, so Simple is the app's default theme. Material stays
  available through the Settings toggle. The brand tokens and shared semantic style keys are unchanged.
- Sections changed: Principle III wording, Technology Constraints (Theming)
- Templates requiring updates: none ✅
-->

# Hearth & Crumb Constitution

The non-negotiable rules for building the Hearth & Crumb bakery app. Every artifact in every
SDLC layer (requirements, planning, design, code, tests, release, operations) must comply.
Feature specs in `specs/` stay technology-agnostic. **This file is where technology decisions live.**

## Core Principles

### I. Spec Before Code
No code, design, or test is produced without a traceable story. Every user story carries a stable
ID (`US-<AREA>-NN`), and every functional requirement an ID (`<AREA>-FR-NNN`). Downstream artifacts
(features, screens, XAML pages, models, tests, telemetry events, bug fixes) MUST reference the IDs
they satisfy. Requirements changes go through the spec first, then flow downstream; never the
reverse.

### II. One Codebase, Every Platform
The app is a single .NET solution built with **Uno Platform** and ships to iOS, Android, Windows,
macOS, Linux, and Web (WebAssembly) from one project. Platform-specific code is allowed only when
a requirement cannot be met otherwise, MUST be isolated behind an interface, and MUST be justified
in the plan's Complexity Tracking table. A feature is not "done" until it is verified on at least
one mobile, one desktop, and the Web target.

### III. The Design System Is the Contract
UI is built only from the shared design system: Uno Themes color, typography, shape, and
elevation tokens, plus Uno Toolkit controls. Hard-coded colors, font sizes, or one-off styles in
pages are defects. Layouts MUST adapt across phone, tablet, and desktop breakpoints using the
Toolkit's responsive tools rather than per-platform forks.

### IV. Grounded, Verified Generation
AI agents writing code MUST ground themselves in official Uno Platform guidance (Uno Platform
skills, the Uno Platform docs MCP) rather than general recall, and MUST verify behavior against the
**running app** (Uno App MCP: start, find elements, interact, screenshot) before claiming a story is
done. "It compiles" is not evidence; an observed acceptance scenario is.

### V. Acceptance Scenarios Become Tests (NON-NEGOTIABLE)
Every Given/When/Then acceptance scenario in a spec maps to at least one automated test. Models
and services get unit tests; user journeys get UI/integration tests driven through automation IDs.
Every interactive element MUST have a stable `AutomationProperties.AutomationId`, which serves
both accessibility and testability.

### VI. Accessible and Inclusive by Default
Meet WCAG 2.2 AA on every platform: screen-reader labels, keyboard navigation on desktop and Web,
44×44pt minimum touch targets, text scaling to 200% without loss of content, and contrast that
holds in both light and dark themes. Allergen and dietary information is safety-relevant and MUST
never be conveyed by color or icon alone.

### VII. Observable and Privacy-Respecting
Every P1 story defines its success signal (see each spec's Success Criteria), and the app emits a
named telemetry event for it. Crashes and unhandled errors are reported with the story context
attached. Telemetry carries no payment data and no unnecessary personal data, and honors the user's
consent choices.

### VIII. Simplicity Over Cleverness
Prefer the platform's paved road: MVUX for state, Uno Navigation Extensions for routing,
Uno Toolkit controls over custom controls, dependency injection via the Uno host builder. A new
dependency or pattern requires a one-line justification in the plan. YAGNI applies to
everything not in the current release slice.

## Technology Constraints

| Concern | Decision |
|---|---|
| Runtime | .NET 10 (LTS), C# latest |
| UI framework | Uno Platform via `Uno.Sdk` single-project, latest stable |
| Rendering | Skia renderer on all targets unless a target requires native |
| Markup | XAML for pages (designer-friendly, Hot Design compatible) |
| Architecture | MVUX (feeds/states, immutable records) |
| Navigation | Uno Navigation Extensions; responsive shell (TabBar on mobile, NavigationView on wide screens) |
| Theming | Uno Simple theme by default (the one Uno Platform Studio supports), Uno Material as an opt-in switch; pages use only the style keys both share. Uno Toolkit, tokens sourced from the design system (`sdlc/03-design`) |
| Data access | HTTP client via Uno Extensions; services behind interfaces; mock services for dev/test |
| Testing | Unit tests per model/service; UI tests via Uno App MCP and automated UI test project |
| Payments | Third-party processor with tokenization; the app never sees or stores raw card numbers |

## SDLC Layers & Quality Gates

Each layer owns its folder under `sdlc/`, consumes the previous layer's outputs, and exits only
when its gate passes.

| # | Layer | Role | Exit gate |
|---|---|---|---|
| 1 | Requirements | Business Analyst | Every spec passes its quality checklist; no `[NEEDS CLARIFICATION]`; IDs assigned; traceability matrix seeded |
| 2 | Planning | Product Manager | Stories mapped to app features and releases; `plan.md` + `tasks.md` per feature; Constitution Check passes |
| 3 | Design | Designer | Design tokens defined; every P1/P2 story has a mockup per breakpoint |
| 4 | Development | Developer | Acceptance scenarios observed in the running app on mobile, desktop, and Web |
| 5 | Verification | Tester | Tests green, lint clean, a11y checks pass, traceability matrix updated |
| 6 | Ship | CI/CD | Signed packages produced for every target from one pipeline |
| 7 | Operate | SRE / whole team | Telemetry live; defects enter as OpenSpec change proposals and re-enter at Layer 1 |

## Governance

This constitution supersedes conflicting guidance anywhere in the repository. Amendments require
(1) a written rationale, (2) a version bump: MAJOR for removed or redefined principles, MINOR for
added principles or sections, PATCH for clarifications, and (3) a check of dependent templates.
Every plan's "Constitution Check" gate and every code review MUST verify compliance. Any violation
must be justified in Complexity Tracking or fixed.

**Version**: 1.0.1 | **Ratified**: 2026-12-04 | **Last Amended**: 2026-12-15
