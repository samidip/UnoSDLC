# Story and feature code reviews

This folder owns the [Hearth & Crumb Reviewer](hearth-crumb-reviewer.agent.md) and its review
reports. The reviewer examines each implemented story or feature before handoff to verification.
The [constitution](../../.specify/memory/constitution.md) remains authoritative; this review
does not replace the development or verification gates, or human approval.

## Use in VS Code

1. Open the project folder in VS Code using the Copilot harness. The workspace setting
   `chat.agentFilesLocations` registers this folder. In a new chat, choose **Hearth & Crumb
   Reviewer** from the agent picker. If it is missing, reload the window and check **Chat: Open
   Customizations** for discovery or validation errors.
2. After implementing a story or feature, provide the story/work-item IDs and exact review scope:
   a PR, base and head revisions, a patch, or an explicit file list. Example:

   > Review US-CART-02, WI-CART-02, using the attached patch against its stated base.

   If no Git repository or baseline is available, attach the relevant files and describe the scope.
3. The agent saves a dated `review-*.md` report here, with findings, evidence, unverified checks and
   a recommended disposition. A developer resolves the findings; request a fresh review of the
   fixes and relevant original scope before handoff. Preserve earlier reports.

The configured models are `gpt-5.3-codex` and, as a fallback, `claude-sonnet-5.5`. VS Code uses
the first available model; access depends on the user's Copilot configuration. The user can choose
another model. Custom folder discovery is a VS Code setting and does not automatically configure
Copilot CLI or other clients.

This is an **invoked** review step, not an automatic trigger or enforced merge gate. The agent can
run targeted checks and write its report, but its instructions prohibit changes outside this folder.
Tool restrictions and prompt instructions are not a security boundary: inspect tool activity and
report quality before relying on a review.

## Shared evidence: first five story reviews, 2026-12-10

The reviews cover the current workspace, not a historical diff: no Git repository or baseline was
available. The following story-name filter was used for both targeted NUnit/VSTest runs:

```text
FullyQualifiedName~US_STORE_03|FullyQualifiedName~US_STORE_02|FullyQualifiedName~US_MENU_01|FullyQualifiedName~US_MENU_02|FullyQualifiedName~US_CART_01
```

The commands were `dotnet test` against
`tests/HearthCrumb.Core.Tests/HearthCrumb.Core.Tests.csproj` and
`tests/HearthCrumb.Data.Tests/HearthCrumb.Data.Tests.csproj`, each with `--no-restore`, the
`--filter` above, and `-v minimal`.

The Core run passed 31 tests and the Data run passed 24; these are combined counts across all five
stories, not per-story counts. The saved [Desktop UI run](../../tests/mcp-ui/results/2026-12-09T21-14-43/run.json)
records passing `storepicker-search`, `storepicker-choose`, `menu-categories` and `cart-add-item`.
It is historical evidence, not a run during this review or a complete scenario matrix.

The review did not run the app or UI suite, conduct a dependency scan or penetration test, or
verify mobile, Web, screen-reader traversal, 200% text scaling, or performance thresholds.
Constitution compliance and the development and verification gates are not established by these
reviews.

## Shared evidence: remaining built stories, 2026-12-10

These are current-workspace reviews, not historical diffs: no Git repository or baseline was
available. US-ORDER-01 is limited to WI-ORDER-01a, the implemented guest/card slice. The
following filter selected story-named tests across the eight stories:

```text
FullyQualifiedName~US_ORDER_01|FullyQualifiedName~US_ORDER_02|FullyQualifiedName~US_STORE_01|FullyQualifiedName~US_MENU_03|FullyQualifiedName~US_MENU_04|FullyQualifiedName~US_CART_02|FullyQualifiedName~US_CART_03|FullyQualifiedName~US_CART_04
```

`dotnet test tests/HearthCrumb.Core.Tests/HearthCrumb.Core.Tests.csproj --no-restore --filter
'<filter above>' -v minimal` passed 123 tests; the same command against
`tests/HearthCrumb.Data.Tests/HearthCrumb.Data.Tests.csproj` passed 48. Counts are combined,
not per-story. Source and story tests were examined alongside the corresponding specifications
and integration paths. The review considered relevant privacy, payment and location boundaries,
but did not perform a dependency vulnerability scan or penetration test.

No app or UI suite was run for these reviews, to avoid disturbing a potentially shared app.
Mobile, desktop and Web runtime behavior, accessibility traversal, performance thresholds and
end-to-end production backend/payment security remain unverified. These reports do not establish
constitution compliance, replace verification, or certify security. Findings describe current code;
without a baseline their introduction cannot be attributed.
