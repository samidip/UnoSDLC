#!/usr/bin/env node
// Local dashboard for the MCP UI tests: http://localhost:4517
//   node tests/mcp-ui/runner/serve.mjs [--port 4517]
// Keeps one Uno App MCP connection open and runs tests on request; progress streams over SSE.
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { UnoAppMcp } from './mcp-client.mjs';
import { loadTests, ROOT, REPO, RESULTS_DIR } from './engine.mjs';
import { runSuite, readLatest } from './suite.mjs';

const port = Number(process.argv[process.argv.indexOf('--port') + 1]) || Number(process.env.PORT) || 4517;
const DASH = path.join(ROOT, 'dashboard');
const MOCKUPS = path.join(REPO, 'sdlc', '03-design', 'mockups');
const TYPES = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.css': 'text/css', '.json': 'application/json', '.png': 'image/png', '.jpg': 'image/jpeg', '.svg': 'image/svg+xml' };

let mcp = null, connecting = null, running = null;
const clients = new Set();
const broadcast = (e) => { const data = `data: ${JSON.stringify(e)}\n\n`; for (const c of clients) c.write(data); };

async function getMcp() {
  if (mcp && mcp.proc?.exitCode == null) return mcp;
  connecting ??= new UnoAppMcp({ cwd: REPO, log: () => {} }).connect().then((m) => { mcp = m; connecting = null; return m; }, (e) => { connecting = null; throw e; });
  return connecting;
}

function sendFile(res, file, root) {
  const full = path.resolve(root, file);
  if (!full.startsWith(root) || !fs.existsSync(full) || fs.statSync(full).isDirectory()) { res.writeHead(404).end('Not found'); return; }
  res.writeHead(200, { 'Content-Type': TYPES[path.extname(full)] ?? 'application/octet-stream', 'Cache-Control': 'no-store' });
  fs.createReadStream(full).pipe(res);
}

const json = (res, code, body) => { res.writeHead(code, { 'Content-Type': 'application/json' }); res.end(JSON.stringify(body)); };

const server = http.createServer(async (req, res) => {
  const url = new URL(req.url, `http://localhost:${port}`);
  const p = decodeURIComponent(url.pathname);
  try {
    if (p === '/' || p === '/index.html') return sendFile(res, 'index.html', DASH);
    if (p === '/api/tests') return json(res, 200, { mode: 'live', tests: loadTests(), latest: readLatest(), running: running?.ids ?? null });
    if (p === '/api/events') {
      res.writeHead(200, { 'Content-Type': 'text/event-stream', 'Cache-Control': 'no-store', Connection: 'keep-alive' });
      res.write(`data: ${JSON.stringify({ type: 'hello', running: running?.ids ?? null })}\n\n`);
      clients.add(res); req.on('close', () => clients.delete(res));
      return;
    }
    if (p === '/api/run' && req.method === 'POST') {
      if (running) return json(res, 409, { error: 'A run is already in progress', running: running.ids });
      let body = ''; for await (const chunk of req) body += chunk;
      const { ids = null } = body ? JSON.parse(body) : {};
      const all = loadTests().map((t) => t.id);
      const selected = ids?.length ? ids.filter((id) => all.includes(id)) : all;
      running = { ids: selected };
      json(res, 202, { accepted: selected });
      broadcast({ type: 'log', message: 'Connecting to the Uno App MCP…' });
      getMcp()
        .then((m) => runSuite({ ids: selected, mcp: m, onEvent: broadcast }))
        .catch((e) => broadcast({ type: 'log', message: `Run failed: ${e.message}` }))
        .finally(() => { running = null; broadcast({ type: 'idle' }); });
      return;
    }
    if (p === '/api/live.png') {
      // The app as it is right now (used for the live view while a test runs).
      const m = await getMcp();
      const r = await m.tool('uno_app_get_screenshot', { fileType: 'png', returnImage: true, maxWidth: 640 }, 20_000);
      if (!r.images[0]) return json(res, 503, { error: r.text });
      res.writeHead(200, { 'Content-Type': 'image/png', 'Cache-Control': 'no-store' });
      return res.end(Buffer.from(r.images[0].data, 'base64'));
    }
    if (p.startsWith('/results/')) return sendFile(res, p.slice('/results/'.length), RESULTS_DIR);
    if (p.startsWith('/mockups/')) return sendFile(res, p.slice('/mockups/'.length), MOCKUPS);
    res.writeHead(404).end('Not found');
  } catch (e) {
    json(res, 500, { error: e.message });
  }
});

server.listen(port, () => console.log(`MCP UI test dashboard → http://localhost:${port}`));
process.on('SIGINT', () => { mcp?.close(); process.exit(0); });
