#!/usr/bin/env node
// Planning gate for Layer 2 (Product Manager).
// - Backlog: every story scheduled (feature, release, iteration); matches feature map
// - Feature map: every story in exactly one feature
// - Per spec: Spec Kit plan artifacts exist; plan passes Constitution Check; tasks.md well-formed,
//   every story has implementation + test + Uno App MCP verification tasks
// - Writes sdlc/02-planning/trace.json (Layer 2 contribution to the traceability matrix)
// Usage: node sdlc/02-planning/scripts/validate-plan.mjs [--spec 002-menu] [--check]

import { readFileSync, writeFileSync, readdirSync, existsSync } from "node:fs";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(dirname(fileURLToPath(import.meta.url)), "..", "..", "..");
const planDir = join(root, "sdlc", "02-planning");
const specsDir = join(root, "specs");
const args = process.argv.slice(2);
const onlySpec = args.includes("--spec") ? args[args.indexOf("--spec") + 1] : null;
const checkOnly = args.includes("--check");
const errors = [];
const warnings = [];
const read = (p) => readFileSync(p, "utf8");

// ---- Stories from specs
const specFolders = readdirSync(specsDir, { withFileTypes: true })
  .filter((d) => d.isDirectory() && /^\d{3}-/.test(d.name)).map((d) => d.name).sort();
const storiesBySpec = {};
const allStories = new Map();
for (const f of specFolders) {
  const t = read(join(specsDir, f, "spec.md"));
  storiesBySpec[f] = [...t.matchAll(/^### User Story (\d+) - .+?\(Priority: (P\d)\)[\s\S]*?\*\*Story ID\*\*:\s*`(US-[A-Z]+-\d{2})`/gm)]
    .map((m) => ({ n: Number(m[1]), priority: m[2], id: m[3] }));
  for (const s of storiesBySpec[f]) allStories.set(s.id, { ...s, spec: f });
}

// ---- Feature map
const fmap = read(join(planDir, "feature-map.md"));
const featureOf = new Map();
const featureIds = new Set();
for (const row of fmap.split("\n").filter((l) => /^\| \*\*F-\d{2}\*\* \|/.test(l))) {
  const fid = row.match(/F-\d{2}/)[0];
  featureIds.add(fid);
  for (const m of row.matchAll(/US-[A-Z]+-\d{2}/g)) {
    if (featureOf.has(m[0])) errors.push(`feature-map: ${m[0]} in both ${featureOf.get(m[0])} and ${fid}`);
    featureOf.set(m[0], fid);
  }
}
for (const id of allStories.keys()) if (!featureOf.has(id)) errors.push(`feature-map: ${id} not mapped to a feature`);
for (const id of featureOf.keys()) if (!allStories.has(id)) errors.push(`feature-map: unknown story ${id}`);

// ---- Backlog
const backlog = read(join(planDir, "backlog.md"));
const trace = {};
for (const line of backlog.split("\n")) {
  const cells = line.split("|").map((c) => c.trim());
  if (cells.length < 11 || !/^US-[A-Z]+-\d{2}$/.test(cells[3])) continue;
  const [, , wi, story, , feature, release, iter] = cells;
  if (!allStories.has(story)) { errors.push(`backlog: unknown story ${story}`); continue; }
  if (!/^R[1-3]$/.test(release)) errors.push(`backlog: ${wi} bad release "${release}"`);
  if (!/^I\d{1,2}$/.test(iter)) errors.push(`backlog: ${wi} bad iteration "${iter}"`);
  if (!featureIds.has(feature)) errors.push(`backlog: ${wi} unknown feature "${feature}"`);
  if (featureOf.get(story) && featureOf.get(story) !== feature) errors.push(`backlog: ${wi} feature ${feature} ≠ feature-map ${featureOf.get(story)}`);
  const t = (trace[story] ??= { feature, release, iterations: [], workItems: [] });
  if (t.release !== release) errors.push(`backlog: ${story} split across releases`);
  t.iterations.push(iter); t.workItems.push(wi);
}
for (const id of allStories.keys()) if (!trace[id]) errors.push(`backlog: ${id} not scheduled`);

// ---- Foundation tasks
const fTasks = read(join(planDir, "foundation", "tasks.md"));
const fIds = [...fTasks.matchAll(/^- \[[ xX]\] (F\d{3}) /gm)].map((m) => m[1]);
fIds.forEach((id, i) => { if (id !== `F${String(i + 1).padStart(3, "0")}`) errors.push(`foundation/tasks.md: ${id} out of sequence`); });

// ---- Per-spec Spec Kit artifacts
const TASK_RE = /^- \[[ xX]\] (T\d{3}) (\[P\] )?(\[US(\d+)\] )?(.+)$/;
for (const f of specFolders) {
  if (onlySpec && f !== onlySpec) continue;
  const dir = join(specsDir, f);
  const need = ["plan.md", "research.md", "data-model.md", "quickstart.md", "tasks.md", "contracts/ui-contract.md"];
  for (const n of need) if (!existsSync(join(dir, n))) errors.push(`${f}: missing ${n}`);
  if (existsSync(join(dir, "contracts")) && !readdirSync(join(dir, "contracts")).some((x) => x.endsWith(".yaml")))
    errors.push(`${f}: contracts/ has no OpenAPI *.yaml`);
  if (existsSync(join(dir, "plan.md"))) {
    const p = read(join(dir, "plan.md"));
    if (!p.includes("## Constitution Check")) errors.push(`${f}/plan.md: no Constitution Check`);
    if (/❌|\bFAIL\b/.test(p)) errors.push(`${f}/plan.md: Constitution Check has a failure`);
    if (!p.includes("foundation/plan.md")) errors.push(`${f}/plan.md: does not reference the foundation plan`);
  }
  for (const n of ["plan.md", "research.md", "data-model.md", "quickstart.md", "tasks.md"])
    if (existsSync(join(dir, n)) && /NEEDS CLARIFICATION/.test(read(join(dir, n)))) errors.push(`${f}/${n}: unresolved NEEDS CLARIFICATION`);
  if (!existsSync(join(dir, "tasks.md"))) continue;

  const t = read(join(dir, "tasks.md"));
  const lines = t.split("\n").filter((l) => /^- \[[ xX]\] /.test(l));
  const per = {};
  let expected = 1;
  for (const l of lines) {
    const m = l.match(TASK_RE);
    if (!m) { errors.push(`${f}/tasks.md: bad task format: ${l.slice(0, 80)}`); continue; }
    const [, id, , , us, desc] = m;
    if (Number(id.slice(1)) !== expected) errors.push(`${f}/tasks.md: ${id} out of sequence (expected T${String(expected).padStart(3, "0")})`);
    expected = Number(id.slice(1)) + 1;
    if (!/(src|tests|specs|sdlc)\/\S+/.test(desc)) errors.push(`${f}/tasks.md: ${id} has no file path`);
    if (us) {
      const s = (per[us] ??= { impl: 0, test: 0, verify: 0 });
      if (/tests\/HearthCrumb\.[A-Za-z.]+Tests\//.test(desc)) s.test++;
      else if (/Uno App MCP/i.test(desc)) s.verify++;
      else s.impl++;
    }
  }
  for (const s of storiesBySpec[f]) {
    const c = per[String(s.n)];
    if (!new RegExp(`^## Phase \\d+: User Story ${s.n} - .*${s.id}`, "m").test(t)) errors.push(`${f}/tasks.md: no phase header for User Story ${s.n} with ${s.id}`);
    if (!c) { errors.push(`${f}/tasks.md: no tasks labeled [US${s.n}] (${s.id})`); continue; }
    if (!c.impl) errors.push(`${f}/tasks.md: ${s.id} has no implementation task`);
    if (!c.test) errors.push(`${f}/tasks.md: ${s.id} has no test task under tests/ (constitution V)`);
    if (!c.verify) errors.push(`${f}/tasks.md: ${s.id} has no Uno App MCP verification task (constitution IV)`);
  }
  for (const us of Object.keys(per)) if (!storiesBySpec[f].some((s) => String(s.n) === us)) errors.push(`${f}/tasks.md: [US${us}] has no matching story`);
}

if (!checkOnly && !onlySpec && errors.length === 0) writeFileSync(join(planDir, "trace.json"), JSON.stringify(trace, null, 2) + "\n");

for (const w of warnings) console.log(`WARN  ${w}`);
for (const e of errors) console.log(`ERROR ${e}`);
const scheduled = Object.keys(trace).length;
console.log(`\n${allStories.size} stories · ${scheduled} scheduled · ${featureIds.size} features · ${fIds.length} foundation tasks · ${errors.length} errors`);
console.log(errors.length === 0 ? "Planning gate: PASS" : "Planning gate: FAIL");
process.exit(errors.length === 0 ? 0 : 1);
