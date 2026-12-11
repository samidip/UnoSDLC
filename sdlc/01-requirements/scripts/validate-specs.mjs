#!/usr/bin/env node
// Requirements gate for Layer 1 (Business Analyst).
// - Parses every specs/*/spec.md
// - Validates IDs, priorities, acceptance scenarios, cross-references, clarification markers
// - Regenerates sdlc/01-requirements/traceability.md
// Usage: node sdlc/01-requirements/scripts/validate-specs.mjs [--check]
//   --check  validate only; do not rewrite traceability.md (CI mode)
// Exit code 0 = gate passes, 1 = gate fails.

import { readFileSync, writeFileSync, readdirSync, existsSync } from "node:fs";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(dirname(fileURLToPath(import.meta.url)), "..", "..", "..");
const specsDir = join(root, "specs");
const reqDir = join(root, "sdlc", "01-requirements");
const checkOnly = process.argv.includes("--check");

const RELEASE_BY_PRIORITY = { P1: "R1", P2: "R2", P3: "R3" };
const errors = [];
const warnings = [];
const stories = [];
const frs = new Map(); // id -> spec
const storyIds = new Map();

const specFolders = readdirSync(specsDir, { withFileTypes: true })
  .filter((d) => d.isDirectory() && /^\d{3}-/.test(d.name))
  .map((d) => d.name)
  .sort();

const texts = {};
for (const folder of specFolders) {
  const file = join(specsDir, folder, "spec.md");
  if (!existsSync(file)) { errors.push(`${folder}: missing spec.md`); continue; }
  const text = readFileSync(file, "utf8");
  texts[folder] = text;

  const area = text.match(/\*\*Area Code\*\*:\s*`([A-Z]+)`/)?.[1];
  if (!area) errors.push(`${folder}: missing **Area Code**`);

  if (/\[NEEDS CLARIFICATION/.test(text)) errors.push(`${folder}: unresolved [NEEDS CLARIFICATION] marker`);
  for (const section of ["## User Scenarios & Testing", "## Requirements", "## Success Criteria", "## Assumptions", "### Edge Cases"]) {
    if (!text.includes(section)) errors.push(`${folder}: missing section "${section}"`);
  }

  // Stories: split on "### User Story"
  const blocks = text.split(/^### User Story /m).slice(1);
  let lastRank = 0;
  for (const block of blocks) {
    const head = block.match(/^\d+ - (.+?) \(Priority: (P\d)\)/);
    const id = block.match(/\*\*Story ID\*\*:\s*`(US-[A-Z]+-\d{2})`/)?.[1];
    if (!head || !id) { errors.push(`${folder}: story missing title/priority/Story ID`); continue; }
    const [, title, priority] = head;
    if (area && !id.startsWith(`US-${area}-`)) errors.push(`${id}: prefix does not match area ${area}`);
    if (storyIds.has(id)) errors.push(`${id}: duplicate story ID (also in ${storyIds.get(id)})`);
    storyIds.set(id, folder);
    const rank = Number(priority.slice(1));
    if (rank < lastRank) warnings.push(`${id}: stories not ordered by priority in ${folder}`);
    lastRank = rank;
    const scenarios = (block.match(/^\d+\. \*\*Given\*\*/gm) || []).length;
    if (scenarios === 0) errors.push(`${id}: no Given/When/Then acceptance scenarios`);
    if (!/\*\*Independent Test\*\*:/.test(block)) errors.push(`${id}: missing Independent Test`);
    if (!/\*\*Why this priority\*\*:/.test(block)) errors.push(`${id}: missing priority rationale`);
    stories.push({ id, title, priority, release: RELEASE_BY_PRIORITY[priority] ?? "?", folder, scenarios });
  }
  if (blocks.length === 0) errors.push(`${folder}: no user stories`);

  for (const m of text.matchAll(/\*\*([A-Z]+-FR-\d{3})\*\*:/g)) {
    if (frs.has(m[1])) errors.push(`${m[1]}: duplicate FR ID`);
    frs.set(m[1], folder);
    if (area && !m[1].startsWith(`${area}-FR-`)) errors.push(`${m[1]}: prefix does not match area ${area}`);
  }
  if (!/\*\*SC-[A-Z]+-\d{3}\*\*/.test(text)) errors.push(`${folder}: no SC-<AREA>-NNN success criteria`);
}

// Cross-reference check across specs and BA docs
const reqDocs = readdirSync(reqDir).filter((f) => f.endsWith(".md") && f !== "traceability.md");
const allTexts = { ...texts };
for (const f of reqDocs) allTexts[`sdlc/01-requirements/${f}`] = readFileSync(join(reqDir, f), "utf8");
const nfrIds = new Set([...(allTexts["sdlc/01-requirements/nfr.md"] ?? "").matchAll(/\| (NFR-[A-Z0-9]+-\d{2}) \|/g)].map((m) => m[1]));
const decisionIds = new Set([...(allTexts["sdlc/01-requirements/decisions.md"] ?? "").matchAll(/^\| (D-\d{2}) \|/gm)].map((m) => m[1]));
for (const [src, text] of Object.entries(allTexts)) {
  for (const m of text.matchAll(/\bUS-[A-Z]+-\d{2}\b/g)) if (!storyIds.has(m[0])) errors.push(`${src}: references unknown story ${m[0]}`);
  for (const m of text.matchAll(/\b[A-Z]+-FR-\d{3}\b/g)) if (!frs.has(m[0])) errors.push(`${src}: references unknown requirement ${m[0]}`);
  for (const m of text.matchAll(/\bNFR-[A-Z0-9]+-\d{2}\b/g)) if (!nfrIds.has(m[0])) errors.push(`${src}: references unknown NFR ${m[0]}`);
  for (const m of text.matchAll(/\bD-\d{2}\b/g)) if (!decisionIds.has(m[0])) errors.push(`${src}: references unknown decision ${m[0]}`);
}

// Traceability matrix. Downstream layers contribute columns via sdlc/NN-*/trace.json:
//   { "US-XXX-01": { feature, release, iterations[], screen, code, tests, telemetry, status } }
// merged in layer order, so a later layer's value wins.
const dash = "·";
const layerTrace = {};
for (const d of readdirSync(join(root, "sdlc")).filter((n) => /^\d{2}-/.test(n)).sort()) {
  const f = join(root, "sdlc", d, "trace.json");
  if (!existsSync(f)) continue;
  for (const [id, v] of Object.entries(JSON.parse(readFileSync(f, "utf8")))) {
    if (!storyIds.has(id)) { errors.push(`sdlc/${d}/trace.json: unknown story ${id}`); continue; }
    layerTrace[id] = { ...layerTrace[id], ...v };
  }
}
const rows = stories.map((s) => {
  const t = layerTrace[s.id] ?? {};
  const feature = t.feature ? `${t.feature} · ${(t.iterations ?? []).join("+")}` : dash;
  const status = t.status ?? (t.feature ? "Planned" : "Specified");
  return `| \`${s.id}\` | ${s.title} | ${s.priority} | ${t.release ?? s.release} | [${s.folder}](../../specs/${s.folder}/spec.md) | ${s.scenarios} | ${feature} | ${t.screen ?? dash} | ${t.code ?? dash} | ${t.tests ?? dash} | ${t.telemetry ?? dash} | ${status} |`;
});
const count = (p) => stories.filter((s) => s.priority === p).length;
const md = `# Traceability Matrix

**Owner**: Business Analyst (columns 1–6) · downstream layers fill their own columns
**Generated by**: \`node sdlc/01-requirements/scripts/validate-specs.mjs\`. Do not edit the table by hand.

Each row is a story. Each layer adds its link when its work for that story exists, so anyone can
follow the chain from requirement to running code to production signal.

| Column | Owner (Layer) | Filled with |
|---|---|---|
| Story → Scenarios | BA (1) | Spec link and number of acceptance scenarios |
| Release | BA proposes, PM confirms (2) | R1 / R2 / R3 |
| Feature | PM (2) | App feature / work item ID |
| Screen | Designer (3) | Mockup link |
| Code | Developer (4) | Page / Model / Service |
| Tests | Tester (5) | Test IDs covering each scenario |
| Telemetry | Ops (7) | Event name for the story's success signal |

**Totals**: ${stories.length} stories (${count("P1")} P1 · ${count("P2")} P2 · ${count("P3")} P3) · ${frs.size} functional requirements · ${specFolders.length} specs

| Story | Title | Pri | Release | Spec | Scenarios | Feature (L2) | Screen (L3) | Code (L4) | Tests (L5) | Telemetry (L7) | Status |
|---|---|---|---|---|---|---|---|---|---|---|---|
${rows.join("\n")}
`;

if (!checkOnly && errors.length === 0) writeFileSync(join(reqDir, "traceability.md"), md);

for (const w of warnings) console.log(`WARN  ${w}`);
for (const e of errors) console.log(`ERROR ${e}`);
console.log(`\n${specFolders.length} specs · ${stories.length} stories · ${frs.size} FRs · ${errors.length} errors · ${warnings.length} warnings`);
console.log(errors.length === 0 ? "Requirements gate: PASS" : "Requirements gate: FAIL");
process.exit(errors.length === 0 ? 0 : 1);
