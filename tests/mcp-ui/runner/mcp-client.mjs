// Minimal MCP stdio client for the Uno App MCP (`dotnet dnx -y uno.devserver --mcp-app`).
// Speaks newline-delimited JSON-RPC 2.0. Exposes tool(name, args) → parsed result.
import { spawn } from 'node:child_process';

export class UnoAppMcp {
  constructor({ cwd, command = 'dotnet', args = ['dnx', '-y', 'uno.devserver', '--mcp-app'], log = () => {} } = {}) {
    this.cwd = cwd; this.command = command; this.args = args; this.log = log;
    this.nextId = 1; this.pending = new Map(); this.buffer = '';
    this.direct = new Set();
  }

  async connect() {
    this.proc = spawn(this.command, this.args, { cwd: this.cwd, stdio: ['pipe', 'pipe', 'pipe'] });
    this.proc.stdout.setEncoding('utf8');
    this.proc.stdout.on('data', (chunk) => this.#onData(chunk));
    this.proc.stderr.on('data', (d) => this.log(`[mcp stderr] ${String(d).trim()}`));
    this.proc.on('exit', (code) => {
      for (const { reject } of this.pending.values()) reject(new Error(`MCP server exited (${code})`));
      this.pending.clear();
    });
    await this.#request('initialize', {
      protocolVersion: '2025-06-18',
      capabilities: {},
      clientInfo: { name: 'hearth-crumb-mcp-ui', version: '1.0.0' },
    }, 120_000);
    this.#notify('notifications/initialized', {});
    const { tools } = await this.#request('tools/list', {}, 60_000);
    for (const t of tools ?? []) this.direct.add(t.name);
    if (this.direct.has('uno_discover_tools')) await this.#callRaw('uno_discover_tools', {}, 120_000);
    return this;
  }

  /** Call an app tool (e.g. uno_app_find_elements). Routes through uno_execute_tool when needed. */
  async tool(name, args = {}, timeoutMs = 60_000) {
    if (this.direct.has(name) || !this.direct.has('uno_execute_tool')) return this.#callRaw(name, args, timeoutMs);
    return this.#callRaw('uno_execute_tool', { toolName: name, arguments: args }, timeoutMs);
  }

  async #callRaw(name, args, timeoutMs) {
    const res = await this.#request('tools/call', { name, arguments: args }, timeoutMs);
    const texts = [], images = [];
    for (const c of res?.content ?? []) {
      if (c.type === 'text') texts.push(c.text);
      else if (c.type === 'image') images.push({ data: c.data, mimeType: c.mimeType });
    }
    const text = texts.join('\n');
    let json = null;
    try { json = JSON.parse(text); } catch { /* not JSON */ }
    if (res?.isError) {
      const err = new Error(`${name} failed: ${text.slice(0, 600)}`); err.result = { text, json }; throw err;
    }
    return { text, json, images, structured: res?.structuredContent };
  }

  close() {
    try { this.proc?.stdin.end(); } catch {}
    setTimeout(() => { try { this.proc?.kill(); } catch {} }, 1500).unref();
  }

  #onData(chunk) {
    this.buffer += chunk;
    let nl;
    while ((nl = this.buffer.indexOf('\n')) >= 0) {
      const line = this.buffer.slice(0, nl).trim(); this.buffer = this.buffer.slice(nl + 1);
      if (!line) continue;
      let msg; try { msg = JSON.parse(line); } catch { this.log(`[mcp] ${line}`); continue; }
      if (msg.id != null && this.pending.has(msg.id)) {
        const p = this.pending.get(msg.id); this.pending.delete(msg.id); clearTimeout(p.timer);
        msg.error ? p.reject(new Error(`${msg.error.code}: ${msg.error.message}`)) : p.resolve(msg.result);
      } else if (msg.method && msg.id != null) {
        // Server → client request (roots/list, ping…): answer minimally.
        const result = msg.method === 'roots/list' ? { roots: [{ uri: `file://${this.cwd}`, name: 'workspace' }] } : {};
        this.#send({ jsonrpc: '2.0', id: msg.id, result });
      }
    }
  }

  #send(obj) { this.proc.stdin.write(JSON.stringify(obj) + '\n'); }
  #notify(method, params) { this.#send({ jsonrpc: '2.0', method, params }); }
  #request(method, params, timeoutMs) {
    const id = this.nextId++;
    return new Promise((resolve, reject) => {
      const timer = setTimeout(() => { this.pending.delete(id); reject(new Error(`${method} timed out after ${timeoutMs} ms`)); }, timeoutMs);
      this.pending.set(id, { resolve, reject, timer });
      this.#send({ jsonrpc: '2.0', id, method, params });
    });
  }
}
