#!/usr/bin/env node
// Run MCP UI tests from the command line.
//   node tests/mcp-ui/runner/run.mjs                 # all tests
//   node tests/mcp-ui/runner/run.mjs cart-add-item   # one or more by id
//   node tests/mcp-ui/runner/run.mjs --screen Cart   # every test for a screen
//   node tests/mcp-ui/runner/run.mjs --list
// Exit code 0 when every selected test passes.
import { runSuite } from './suite.mjs';
import { loadTests } from './engine.mjs';

const args = process.argv.slice(2);
const tests = loadTests();
if (args.includes('--list')) {
  for (const t of tests) console.log(`${t.id.padEnd(34)} ${t.screen.padEnd(18)} ${t.title}`);
  process.exit(0);
}
let ids = args.filter((a) => !a.startsWith('--'));
const si = args.indexOf('--screen');
if (si >= 0) { const screen = args[si + 1]; ids = tests.filter((t) => t.screen === screen).map((t) => t.id); }
const unknown = ids.filter((id) => !tests.some((t) => t.id === id));
if (si < 0 && unknown.length) { console.error(`Unknown test id(s): ${unknown.join(', ')}  (see --list)`); process.exit(2); }

const icon = { pass: '\u001b[32m✔\u001b[0m', fail: '\u001b[31m✘\u001b[0m' };
const summary = await runSuite({
  ids: ids.length ? ids : null,
  onEvent: (e) => {
    if (e.type === 'log') console.log(`  ${e.message}`);
    if (e.type === 'test-start') console.log(`\n▶ ${e.id}`);
    if (e.type === 'step' && e.step.status !== 'running') {
      console.log(`  ${icon[e.step.status]} ${e.step.say}${e.step.observed != null ? `  → "${e.step.observed}"` : ''}  (${e.step.ms} ms)`);
      if (e.step.error) console.log(`      ${e.step.error}`);
    }
  },
});
console.log(`\n${summary.passed}/${summary.total} passed, ${summary.failed} failed · ${(summary.ms / 1000).toFixed(1)} s · results/${summary.runId}/`);
process.exit(summary.failed ? 1 : 0);
