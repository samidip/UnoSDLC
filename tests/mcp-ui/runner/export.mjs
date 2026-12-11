#!/usr/bin/env node
// Writes a static snapshot of the dashboard (latest results, mockups, screenshots) to tests/mcp-ui/snapshot/.
// The snapshot can be opened from disk or published; it shows results but cannot run tests.
//   node tests/mcp-ui/runner/export.mjs
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { loadTests, ROOT, REPO, RESULTS_DIR } from './engine.mjs';
import { readLatest } from './suite.mjs';

const OUT = path.join(ROOT, 'snapshot');
fs.rmSync(OUT, { recursive: true, force: true });
fs.mkdirSync(path.join(OUT, 'img'), { recursive: true });

const toJpg = (src, name, max) => {
  const dest = path.join(OUT, 'img', name);
  if (!fs.existsSync(dest)) execFileSync('sips', ['-s', 'format', 'jpeg', '-s', 'formatOptions', '82', '-Z', String(max), src, '--out', dest], { stdio: 'ignore' });
  return `img/${name}`;
};

const latest = readLatest();
const tests = loadTests().map((t) => {
  const out = { ...t };
  if (t.mockup && fs.existsSync(path.join(REPO, t.mockup))) out.mockupUrl = toJpg(path.join(REPO, t.mockup), `m-${path.basename(t.mockup, '.png')}.jpg`, 1100);
  return out;
});
for (const [id, r] of Object.entries(latest.tests)) {
  r.shots = (r.shots ?? []).filter((s) => fs.existsSync(path.join(RESULTS_DIR, s.file))).map((s, i) => ({ ...s, url: toJpg(path.join(RESULTS_DIR, s.file), `a-${id}-${i + 1}.jpg`, 720) }));
  for (const st of r.steps ?? []) delete st.shot;
}
fs.writeFileSync(path.join(OUT, 'data.json'), JSON.stringify({ mode: 'snapshot', tests, latest }, null, 1));
fs.copyFileSync(path.join(ROOT, 'dashboard', 'index.html'), path.join(OUT, 'index.html'));
const n = fs.readdirSync(path.join(OUT, 'img')).length;
console.log(`Snapshot → ${path.relative(REPO, OUT)}/ (${tests.length} tests, ${n} images)`);
