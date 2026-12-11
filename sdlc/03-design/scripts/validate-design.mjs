#!/usr/bin/env node
// Layer 3 gate: design tokens + mockups.
//   1. Token contrast (delegates to build-tokens.mjs --check)
//   2. Every R1/R2 screen in the feature map has a Compact and an Expanded board
//   3. Every P1/P2 story planned for R1/R2 appears on ≥1 Compact and ≥1 Expanded board
//   4. Every board is well-formed for the canvas (skeleton, DS links, balanced tags, $preview = w×h, no emoji, no expression holes)
//   5. Assembles canvas/project/canvas.json from manifests (unless --check) and writes sdlc/03-design/trace.json (Screen column)
//
//   node sdlc/03-design/scripts/validate-design.mjs           # validate + assemble canvas.json + trace.json
//   node sdlc/03-design/scripts/validate-design.mjs --check   # validate only
import { readFileSync, writeFileSync, existsSync, readdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';

const here = dirname(fileURLToPath(import.meta.url));
const L3 = join(here, '..');
const root = join(L3, '..', '..');
const proj = join(L3, 'canvas', 'project');
const check = process.argv.includes('--check');
const errors = [], warnings = [];
const rel = (p) => p.replace(root + '/', '');

// ---------- 1. contrast ----------
const contrast = spawnSync(process.execPath, [join(here, 'build-tokens.mjs'), '--check'], { encoding: 'utf8' });
if (contrast.status !== 0) errors.push(`token contrast failed:\n${contrast.stderr || contrast.stdout}`);
const contrastLine = (contrast.stdout || '').trim();

// ---------- inputs ----------
const featureMap = readFileSync(join(root, 'sdlc/02-planning/feature-map.md'), 'utf8');
const screens = [...featureMap.matchAll(/^\| `(\w+)` \| ([^|]+) \| (F-\d+) \|[^|]*\|[^|]*\|[^|]*\| (R\d|I0[^|]*) \|/gm)]
  .map((m) => ({ route: m[1], name: m[2].trim(), feature: m[3], release: m[4].trim() }));
const SHELL_ONLY = new Set(['Shell', 'Main']); // drawn by the kit + Home boards
const mustDraw = screens.filter((s) => /^R[12]$/.test(s.release) && !SHELL_ONLY.has(s.route));

const planTrace = JSON.parse(readFileSync(join(root, 'sdlc/02-planning/trace.json'), 'utf8'));
const stories = [];
for (const dir of readdirSync(join(root, 'specs')).filter((d) => /^\d{3}-/.test(d)).sort()) {
  const spec = readFileSync(join(root, 'specs', dir, 'spec.md'), 'utf8');
  for (const m of spec.matchAll(/### User Story \d+ - (.+?) \(Priority: (P\d)\)[\s\S]*?\*\*Story ID\*\*: `(US-[A-Z]+-\d{2})`/g)) {
    stories.push({ id: m[3], title: m[1], priority: m[2], release: planTrace[m[3]]?.release ?? '?' });
  }
}
const mustCover = stories.filter((s) => /^P[12]$/.test(s.priority) && /^R[12]$/.test(s.release));

// ---------- manifests ----------
const manDir = join(L3, 'canvas', 'manifests');
const manifests = existsSync(manDir) ? readdirSync(manDir).filter((f) => f.endsWith('.json')).sort() : [];
const boards = [];
for (const f of manifests) {
  try {
    const m = JSON.parse(readFileSync(join(manDir, f), 'utf8'));
    for (const b of m.boards ?? []) boards.push({ ...b, page: b.page ?? m.page, group: m.group ?? f.replace('.json', '') });
  } catch (e) { errors.push(`manifests/${f}: invalid JSON (${e.message})`); }
}

// ---------- 4. board well-formedness ----------
const DS = 'ds/designsystem-0f59e7/';
const requiredHead = [
  '<script src="./support.js"></script>',
  ...['styles.css', 'tokens/fonts.css', 'tokens/fig-tokens.css', 'tokens/fig-typography.css', 'tokens/colors.css', 'tokens/states.css',
    'tokens/typography.css', 'tokens/spacing.css', 'tokens/shape.css', 'tokens/elevation.css', 'tokens/base.css'].map((p) => `<link rel="stylesheet" href="${DS}${p}">`),
  '<link rel="stylesheet" href="brand/hearth-crumb.css">',
  `<script src="${DS}_ds_bundle.js"></script>`,
];
const emoji = /[\u{1F300}-\u{1FAFF}\u{2600}-\u{27BF}\u{1F000}-\u{1F2FF}]/u;
const count = (s, re) => (s.match(re) || []).length;
function lintBoard(file, w, h) {
  const p = join(proj, file);
  if (!existsSync(p)) { errors.push(`${file}: listed in a manifest but missing`); return; }
  const s = readFileSync(p, 'utf8');
  let at = -1;
  for (const line of requiredHead) {
    const i = s.indexOf(line);
    if (i < 0) { errors.push(`${file}: missing head line ${line}`); continue; }
    if (i < at) errors.push(`${file}: head line out of order ${line}`);
    at = i;
  }
  for (const tag of ['sc-if', 'sc-for', 'dc-import', 'x-import', 'div', 'a', 'span', 'section', 'main', 'button', 'nav', 'header', 'footer', 'ul', 'li', 'figure', 'label', 'svg']) {
    const open = count(s, new RegExp(`<${tag}[\\s>]`, 'g')), close = count(s, new RegExp(`</${tag}>`, 'g'));
    if (open !== close) errors.push(`${file}: <${tag}> opened ${open}× but closed ${close}×`);
  }
  if (/<(dc-import|x-import)[^>]*\/>/.test(s)) errors.push(`${file}: self-closed dc-import/x-import`);
  for (const m of s.matchAll(/\{\{([^}]*)\}\}/g)) {
    const e = m[1].trim();
    if (!/^(\$?[A-Za-z_][\w$]*(\.[\w$]+)*|true|false|null|-?\d+(\.\d+)?|'[^']*'|"[^"]*")$/.test(e)) errors.push(`${file}: expression in hole {{${m[1]}}}`);
  }
  if (emoji.test(s)) errors.push(`${file}: contains emoji`);
  if (/lorem ipsum/i.test(s)) errors.push(`${file}: contains lorem ipsum`);
  if (!/class Component extends DCLogic/.test(s)) errors.push(`${file}: missing DCLogic class`);
  const dp = s.match(/data-props='([^']*)'/);
  if (!dp) { errors.push(`${file}: missing data-props`); return; }
  let props;
  try { props = JSON.parse(dp[1].replace(/&#39;/g, "'").replace(/&amp;/g, '&')); } catch (e) { errors.push(`${file}: data-props is not valid JSON (${e.message})`); return; }
  const pv = props.$preview;
  if (!pv || pv.width !== w || pv.height !== h) errors.push(`${file}: $preview ${pv?.width}×${pv?.height} ≠ manifest ${w}×${h}`);
  if (/#[0-9a-fA-F]{6}\b/.test(s.replace(/<script type="text\/x-dc"[\s\S]*?<\/script>/, ''))) warnings.push(`${file}: raw hex color in markup (use tokens)`);
}
for (const b of boards) lintBoard(b.file, b.w, b.h);
for (const k of ['KitTopBar', 'KitTabBar', 'KitSideNav', 'KitPhoto', 'Main']) {
  const s = readFileSync(join(proj, `${k}.dc.html`), 'utf8');
  if (!s.includes(requiredHead[0])) errors.push(`${k}.dc.html: missing support.js line`);
}

// ---------- 2. screen coverage ----------
const byScreen = new Map();
for (const b of boards) {
  if (!byScreen.has(b.screen)) byScreen.set(b.screen, new Set());
  byScreen.get(b.screen).add(b.breakpoint);
}
for (const s of mustDraw) {
  const bp = byScreen.get(s.route) ?? new Set();
  for (const need of ['compact', 'expanded']) if (!bp.has(need)) errors.push(`screen ${s.route} (${s.release}): no ${need} board`);
}

// ---------- 3. story coverage ----------
const storyBoards = {};
for (const b of boards) for (const id of b.stories ?? []) (storyBoards[id] ??= []).push(b);
for (const id of Object.keys(storyBoards)) if (!stories.some((s) => s.id === id)) errors.push(`manifest references unknown story ${id}`);
for (const s of mustCover) {
  const bs = storyBoards[s.id] ?? [];
  for (const need of ['compact', 'expanded']) if (!bs.some((b) => b.breakpoint === need)) errors.push(`${s.id} (${s.priority}, ${s.release}): not shown on any ${need} board`);
}

// ---------- 5. outputs ----------
if (!check && errors.length === 0) {
  // canvas.json: keep foundations entries, lay out each page in rows (compact row, expanded row, states row)
  const cpath = join(proj, 'canvas.json');
  const canvas = JSON.parse(readFileSync(cpath, 'utf8'));
  const keep = Object.fromEntries(Object.entries(canvas.boards).filter(([, v]) => v.page === 'foundations'));
  canvas.boards = keep;
  canvas.order = canvas.order.filter((f) => keep[f]);
  canvas.notes = Object.fromEntries(Object.entries(canvas.notes ?? {}).filter(([, v]) => v.page === 'foundations'));
  const pages = [...new Set(boards.map((b) => b.page))];
  for (const page of pages) {
    const pb = boards.filter((b) => b.page === page);
    const rows = [
      ['Compact · 390', pb.filter((b) => b.breakpoint === 'compact' && b.screen !== 'States')],
      ['Expanded · 1280', pb.filter((b) => b.breakpoint === 'expanded')],
      ['States · loading, empty, error, offline', pb.filter((b) => b.screen === 'States')],
    ];
    let y = 0;
    rows.forEach(([label, list], i) => {
      if (!list.length) return;
      y += 260; // room for the row title
      let x = 0, rowH = 0;
      for (const b of list) {
        canvas.boards[b.file] = { x, y, w: b.w, h: b.h, title: b.title, page, ...(b.fill ? { expand: 'fill' } : {}), ...(b.interactive ? { is_interactive: true } : {}) };
        canvas.order.push(b.file);
        x += b.w + 80; rowH = Math.max(rowH, b.h);
      }
      canvas.notes[`${page}-row${i}`] = { x: 0, y: y - 240, text: label, kind: 'title1', maxW: Math.max(1200, x - 80), page };
      y += rowH + 120;
    });
  }
  writeFileSync(cpath, JSON.stringify(canvas, null, 2) + '\n');

  // trace.json → the Screen column of the traceability matrix
  const trace = {};
  for (const s of stories) {
    const bs = storyBoards[s.id];
    if (!bs) continue;
    const scr = [...new Set(bs.map((b) => b.screen).filter((x) => x !== 'States'))];
    const bp = [...new Set(bs.map((b) => b.breakpoint[0].toUpperCase()))].sort().join('+');
    trace[s.id] = { screen: `${scr.join(', ')} (${bp}) · [spec](../03-design/screens/${bs[0].group}.md)`, status: 'Designed' };
  }
  writeFileSync(join(L3, 'trace.json'), JSON.stringify(trace, null, 2) + '\n');
}

// ---------- report ----------
for (const w of warnings) console.warn(`⚠ ${w}`);
for (const e of errors) console.error(`✗ ${e}`);
const coveredStories = mustCover.filter((s) => (storyBoards[s.id] ?? []).length).length;
console.log(`${contrastLine}`);
console.log(`Design gate: ${boards.length} boards from ${manifests.length} manifests · screens ${mustDraw.filter((s) => (byScreen.get(s.route) ?? new Set()).size >= 2).length}/${mustDraw.length} with compact+expanded · P1/P2 R1–R2 stories ${coveredStories}/${mustCover.length} shown · ${errors.length} errors, ${warnings.length} warnings`);
process.exit(errors.length ? 1 : 0);
