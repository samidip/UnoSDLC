# Hearth & Crumb

A bakery ordering app built with [Uno Platform](https://platform.uno) and .NET, and built with the
**full software development lifecycle** in mind.

Customers browse the menu, pick a store, build a cart and place an order. One codebase runs on
Android, iOS, WebAssembly, Windows, macOS and Linux.

The app is only half the point. Every step that leads to it is in the repo too: requirements,
planning, design, code, tests, and the checks that link them. Each step is written by an
AI agent working in one SDLC role (business analyst, product manager, designer, developer, tester),
and each step's output is the next step's input.

> Work in progress. Requirements, planning and design are complete; development is partway
> through. Hearth & Crumb is a fictional bakery.

## What's in here

| Folder | What it holds |
|---|---|
| `specs/` | The feature specs: user stories, requirements and success criteria for each area of the app |
| `sdlc/01-requirements/` | Brief, personas, glossary, decisions, and a traceability matrix |
| `sdlc/02-planning/` | Backlog, release plan, and implementation plans |
| `sdlc/03-design/` | Design tokens, design system, screen mockups and handoff specs |
| `sdlc/04-development/` | Development notes and screenshots of the running app |
| `src/` | The app: `HearthCrumb` (Uno single project), `HearthCrumb.Core` (models and rules), `HearthCrumb.Data` (services) |
| `tests/` | Unit tests, plus UI tests that drive the running app through the Uno App MCP |

Every artifact carries IDs (`US-CART-01`, `CART-FR-011`, …), so you can follow a story from its
requirement through the design to the code and the test that checks it.

For the full story and map of the lifecycle, read [SDLC.md](SDLC.md).

## Run it

You need the .NET 10 SDK and the Uno Platform tooling ([setup guide](https://platform.uno/docs/articles/get-started.html)).

```bash
dotnet run --project src/HearthCrumb/HearthCrumb.csproj -f net10.0-desktop
```

The app runs against built-in mock data, so it needs no backend.

## Test it

```bash
dotnet test tests/HearthCrumb.Core.Tests
dotnet test tests/HearthCrumb.Data.Tests
node tests/mcp-ui/runner/run.mjs      # UI tests against the running app (see tests/mcp-ui/README.md)
```
