// Shared by the CLI (run.mjs) and the dashboard server (serve.mjs).
import fs from 'node:fs';
import path from 'node:path';
import { UnoAppMcp } from './mcp-client.mjs';
import { Runner, loadTests, RESULTS_DIR, REPO } from './engine.mjs';

export async function runSuite({ ids = null, onEvent = () => {}, mcp: existing } = {}) {
  const tests = loadTests().filter((t) => !ids || ids.includes(t.id));
  const runId = new Date().toISOString().replace(/[:.]/g, '-').slice(0, 19);
  const runDir = path.join(RESULTS_DIR, runId);
  fs.mkdirSync(runDir, { recursive: true });
  const mcp = existing ?? await new UnoAppMcp({ cwd: REPO }).connect();
  const runner = new Runner(mcp, { onEvent, runDir });
  const t0 = Date.now();
  const results = [];
  onEvent({ type: 'run-start', runId, ids: tests.map((t) => t.id) });
  try {
    await runner.ensureApp();
    for (const t of tests) results.push(await runner.runTest(t));
  } catch (e) {
    onEvent({ type: 'log', message: `Run aborted: ${e.message}` });
    for (const t of tests.slice(results.length)) results.push({ id: t.id, title: t.title, status: 'fail', error: `Run aborted: ${e.message}`, steps: [], shots: [] });
  } finally {
    if (!existing) mcp.close();
  }
  const summary = {
    runId, finishedAt: new Date().toISOString(), ms: Date.now() - t0,
    total: results.length, passed: results.filter((r) => r.status === 'pass').length,
    failed: results.filter((r) => r.status !== 'pass').length, results,
  };
  fs.writeFileSync(path.join(runDir, 'run.json'), JSON.stringify(summary, null, 2));
  mergeLatest(summary);
  prune();
  onEvent({ type: 'run-end', summary });
  return summary;
}

/** results/latest.json keeps the newest result per test, so running one test doesn't erase the others. */
export function mergeLatest(summary) {
  const file = path.join(RESULTS_DIR, 'latest.json');
  let latest = { tests: {} };
  try { latest = JSON.parse(fs.readFileSync(file, 'utf8')); } catch {}
  for (const r of summary.results) latest.tests[r.id] = { ...r, runId: summary.runId, finishedAt: summary.finishedAt };
  latest.updatedAt = summary.finishedAt;
  fs.writeFileSync(file, JSON.stringify(latest, null, 2));
}

export function readLatest() {
  try { return JSON.parse(fs.readFileSync(path.join(RESULTS_DIR, 'latest.json'), 'utf8')); } catch { return { tests: {} }; }
}

/** Keep the newest KEEP runs, plus any run that latest.json still points at. */
function prune(KEEP = 10) {
  const keep = new Set(Object.values(readLatest().tests).map((r) => r.runId));
  const runs = fs.readdirSync(RESULTS_DIR, { withFileTypes: true }).filter((d) => d.isDirectory()).map((d) => d.name).sort().reverse();
  for (const r of runs.slice(KEEP)) if (!keep.has(r)) fs.rmSync(path.join(RESULTS_DIR, r), { recursive: true, force: true });
}
