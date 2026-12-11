#!/usr/bin/env node
// Layer 4 gate: the code follows the constitution and the foundation conventions, and traces to stories.
//   1. Theme drift: src/HearthCrumb/Themes/*.xaml generated files == sdlc/03-design/generated (never hand-edited)
//   2. XAML rules (Constitution III/VI, Uno usage rules): no hex colors, no TextBlock FontSize, every Page has
//      AutomationId "<Route>.Page", no Binding StringFormat, no navigation/command handlers in code-behind
//   3. Shell: TabBar and NavigationView expose the same uen:Region.Name set, and each region has a registered route
//   4. Story trace: a story is "Built" when src/ references its ID and tests/ has a test named US_<AREA>_NN_S<n>_…
//      Writes sdlc/04-development/trace.json (Code column + status) unless --check
//   --build   also runs `dotnet build` (desktop) and `dotnet test` for Core + Data
//
//   node sdlc/04-development/scripts/validate-dev.mjs [--check] [--build]
import { readFileSync, writeFileSync, existsSync, readdirSync, statSync } from 'node:fs';
import { dirname, join, relative, basename } from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';

const here = dirname(fileURLToPath(import.meta.url));
const L4 = join(here, '..');
const root = join(L4, '..', '..');
const app = join(root, 'src', 'HearthCrumb');
const check = process.argv.includes('--check');
const build = process.argv.includes('--build');
const errors = [], warnings = [];
const rel = (p) => relative(root, p);

function walk(dir, filter, out = []) {
  if (!existsSync(dir)) return out;
  for (const n of readdirSync(dir)) {
    if (n === 'bin' || n === 'obj' || n.startsWith('.')) continue;
    const p = join(dir, n);
    if (statSync(p).isDirectory()) walk(p, filter, out);
    else if (filter(p)) out.push(p);
  }
  return out;
}

// ---------- 1. theme drift ----------
for (const f of ['ColorPaletteOverride.xaml', 'MaterialFontsOverride.xaml', 'HearthCrumbBrushes.xaml']) {
  const gen = join(root, 'sdlc/03-design/generated', f), used = join(app, 'Themes', f);
  if (!existsSync(used)) errors.push(`Themes/${f} missing (copy from sdlc/03-design/generated)`);
  else if (readFileSync(gen, 'utf8') !== readFileSync(used, 'utf8')) errors.push(`Themes/${f} differs from sdlc/03-design/generated/${f}: re-copy, never hand-edit`);
}
if (!existsSync(join(app, 'Assets/Fonts/Fraunces.ttf'))) errors.push('Assets/Fonts/Fraunces.ttf missing');

// ---------- 2. XAML + code-behind rules ----------
const generated = new Set(['ColorPaletteOverride.xaml', 'MaterialFontsOverride.xaml', 'HearthCrumbBrushes.xaml']);
const xamls = walk(app, (p) => p.endsWith('.xaml') && !p.includes('/Platforms/'));
const pageCount = { pages: 0 };
for (const f of xamls) {
  const s = readFileSync(f, 'utf8').replace(/<!--[\s\S]*?-->/g, '');
  const r = rel(f);
  if (!generated.has(basename(f)) && /(?<![&\w])#[0-9A-Fa-f]{6}([0-9A-Fa-f]{2})?\b/.test(s)) errors.push(`${r}: hex color (use a theme resource)`);
  for (const m of s.matchAll(/<TextBlock\b[^>]*\bFontSize=/g)) errors.push(`${r}: TextBlock FontSize (use a typography style)`);
  if (/StringFormat=/.test(s)) errors.push(`${r}: Binding StringFormat (use Run elements)`);
  const page = s.match(/<Page\s+x:Class="[\w.]+\.(\w+)Page"/);
  if (page) {
    pageCount.pages++;
    const route = page[1];
    if (!new RegExp(`AutomationProperties\\.AutomationId="${route}\\.Page"`).test(s)) errors.push(`${r}: Page root needs AutomationProperties.AutomationId="${route}.Page"`);
  }
}
for (const f of walk(app, (p) => p.endsWith('.xaml.cs') && !p.endsWith('App.xaml.cs'))) { // App.xaml.cs is the host: initial navigation lives there
  const s = readFileSync(f, 'utf8');
  if (/\bNavigate\w*Async\(|\.Navigate\(/.test(s)) errors.push(`${rel(f)}: navigation in code-behind (use uen:Navigation.Request or the model's INavigator)`);
  if (/_Click\(|\.Click\s*\+=/.test(s)) warnings.push(`${rel(f)}: Click handler in code-behind (prefer an MVUX command)`);
}

// ---------- 3. shell regions ----------
const mainXaml = readFileSync(join(app, 'Presentation/Shell/MainPage.xaml'), 'utf8');
const tabRegions = [...mainXaml.matchAll(/<utu:TabBarItem[^>]*uen:Region\.Name="(\w+)"/g)].map((m) => m[1]).sort();
const navRegions = [...mainXaml.matchAll(/<NavigationViewItem[^>]*uen:Region\.Name="(\w+)"/g)].map((m) => m[1]).sort();
if (tabRegions.join() !== navRegions.join()) errors.push(`MainPage: TabBar regions [${tabRegions}] ≠ NavigationView regions [${navRegions}]`);
const routesSrc = walk(join(app, 'Presentation'), (p) => p.endsWith('Routes.cs')).map((p) => readFileSync(p, 'utf8')).join('\n');
for (const r of tabRegions) if (!new RegExp(`Regions\\.Add\\(new RouteMap\\("${r}"`).test(routesSrc)) errors.push(`region ${r}: no route in app.Regions`);

// ---------- 4. story trace ----------
const stories = [];
for (const dir of readdirSync(join(root, 'specs')).filter((d) => /^\d{3}-/.test(d)).sort()) {
  const spec = readFileSync(join(root, 'specs', dir, 'spec.md'), 'utf8');
  for (const m of spec.matchAll(/\*\*Story ID\*\*: `(US-[A-Z]+-\d{2})`/g)) stories.push({ id: m[1], folder: dir });
}
// Seams (Core Models/Services) cite every story they serve; implementation is everything else in src/.
const srcFiles = walk(join(root, 'src'), (p) => /\.(cs|xaml)$/.test(p) && !/HearthCrumb\.Core\/(Models|Services|Telemetry)\//.test(p));
const testFiles = walk(join(root, 'tests'), (p) => p.endsWith('.cs'));
// Unimplemented rule stubs (still throwing NotImplementedException) don't count as built code.
const srcText = new Map(srcFiles.map((p) => [p, readFileSync(p, 'utf8')]).filter(([, t]) => !t.includes('NotImplementedException')));
const testText = testFiles.map((p) => readFileSync(p, 'utf8')).join('\n');
const trace = {};
let built = 0;
for (const s of stories) {
  const refs = [...srcText].filter(([, t]) => t.includes(s.id)).map(([p]) => p);
  const testPrefix = s.id.replace(/-/g, '_') + '_S';
  const tests = (testText.match(new RegExp(`\\b${testPrefix}\\d+\\w*`, 'g')) ?? []);
  if (!refs.length) continue;
  const names = [...new Set(refs.map((p) => basename(p).replace(/\.xaml(\.cs)?$|\.cs$/, '')))].sort();
  const shown = names.filter((n) => /Page$|Model$|Service$|Rules$|Control$/.test(n));
  const list = (shown.length ? shown : names).slice(0, 4).join(', ') + (names.length > 4 ? ` (+${names.length - 4})` : '');
  const status = tests.length ? 'Built' : 'In progress';
  if (tests.length) built++;
  trace[s.id] = { code: `${list} · ${new Set(tests).size} unit test(s)`, status };
  if (!tests.length) warnings.push(`${s.id}: referenced in src/ but no test named ${testPrefix}<n>_…`);
}

// ---------- optional build ----------
let buildLine = 'build: skipped (pass --build)';
if (build) {
  const run = (args) => spawnSync('dotnet', args, { cwd: root, encoding: 'utf8' });
  const b = run(['build', 'src/HearthCrumb/HearthCrumb.csproj', '-f', 'net10.0-desktop', '-v', 'q', '-nologo']);
  if (b.status !== 0) errors.push(`dotnet build (desktop) failed:\n${(b.stdout + b.stderr).split('\n').filter((l) => / error /.test(l)).slice(0, 15).join('\n')}`);
  const results = [];
  for (const t of ['tests/HearthCrumb.Core.Tests', 'tests/HearthCrumb.Data.Tests']) {
    const r = run(['test', t, '-nologo']);
    const line = (r.stdout.match(/(Passed|Failed)!.*/) ?? [`${t}: no result`])[0];
    // "Passed!  - Failed: 0, Passed: 147, Skipped: 0, Total: 147, Duration: 1 s - X.Tests.dll (net10.0)"
    const n = (k) => (line.match(new RegExp(`${k}:\\s*(\\d+)`)) ?? [, '?'])[1];
    const name = t.split('/').pop().replace('HearthCrumb.', '');
    results.push(/(Passed|Failed)!/.test(line) ? `${name} ${n('Passed')}/${n('Total')} passed, ${n('Failed')} failed` : line);
    if (r.status !== 0) errors.push(`dotnet test ${t} failed: ${line}`);
  }
  buildLine = `build: desktop ${b.status === 0 ? 'OK' : 'FAILED'} · ${results.join(' · ')}`;
}

if (!check && errors.length === 0) writeFileSync(join(L4, 'trace.json'), JSON.stringify(trace, null, 2) + '\n');

for (const w of warnings) console.warn(`⚠ ${w}`);
for (const e of errors) console.error(`✗ ${e}`);
console.log(buildLine);
console.log(`Dev gate: ${xamls.length} XAML files · ${pageCount.pages} pages · regions [${tabRegions.join(', ')}] · stories built ${built} (referenced ${Object.keys(trace).length}) · ${errors.length} errors, ${warnings.length} warnings`);
process.exit(errors.length ? 1 : 0);
