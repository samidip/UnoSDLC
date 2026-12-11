// Runs declarative UI tests (tests/*.json) against the running app through the Uno App MCP.
// Every step becomes one or more uno_app_* tool calls; nothing here touches the app directly.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
export const REPO = path.resolve(ROOT, '..', '..');
export const TESTS_DIR = path.join(ROOT, 'tests');
export const RESULTS_DIR = path.join(ROOT, 'results');
export const PROJECT = path.join(REPO, 'src', 'HearthCrumb', 'HearthCrumb.csproj');
export const SIZES = { compact: [390, 844], medium: [800, 900], expanded: [1280, 800] };

export function loadTests() {
  return fs.readdirSync(TESTS_DIR)
    .filter((f) => f.endsWith('.json'))
    .sort()
    .map((f) => ({ ...JSON.parse(fs.readFileSync(path.join(TESTS_DIR, f), 'utf8')), file: `tests/${f}` }));
}

// ── find_elements output ───────────────────────────────────────────────
// "2 matched automationId 'X'\nTextBlock ^1 #Name :28:8 [s] "text" @@x,y,w,h @ file"
function parseFind(text) {
  const lines = (text ?? '').split('\n');
  const m = /^(\d+) matched/.exec(lines[0] ?? '');
  const count = m ? Number(m[1]) : 0;
  const items = lines.slice(1).filter((l) => /\^\S+/.test(l)).map((l) => ({
    line: l.trim(),
    type: l.trim().split(/\s+/)[0],
    ref: /\^(\S+)/.exec(l)?.[1],
    text: /"((?:[^"\\]|\\.)*)"/.exec(l)?.[1]?.replace(/\\"/g, '"') ?? '',
    hidden: /!hidden/.test(l),
    flags: /\[([^\]]*)\]/.exec(l)?.[1] ?? '',
  }));
  return { count, items, raw: text };
}

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

export class Runner {
  /** @param {import('./mcp-client.mjs').UnoAppMcp} mcp */
  constructor(mcp, { onEvent = () => {}, runDir }) {
    this.mcp = mcp; this.emit = onEvent; this.runDir = runDir;
    this.size = null;
  }

  // ── app lifecycle ────────────────────────────────────────────────────
  async ensureApp() {
    const probe = await this.mcp.tool('uno_app_find_elements', { automationId: 'Main.Page', detail: 'compact' }).catch((e) => ({ text: e.message }));
    if (!/No connected app|call uno_app_start/i.test(probe.text)) return 'attached';
    this.emit({ type: 'log', message: 'Starting the app (net10.0-desktop)…' });
    const r = await this.mcp.tool('uno_app_start', {
      projectPath: PROJECT, targetFramework: 'net10.0-desktop', connectionTimeoutSeconds: 120, windowSize: '390x844',
    }, 600_000);
    this.size = 'compact';
    this.emit({ type: 'log', message: r.text.split('\n')[0] });
    await this.waitFor({ id: 'Main.Page', visible: true, timeout: 30_000 }).catch(() => {});
    return 'started';
  }

  // ── primitives ───────────────────────────────────────────────────────
  async find(query, extra = {}) {
    const r = await this.mcp.tool('uno_app_find_elements', { detail: 'compact', maxResults: 20, ...query, ...extra });
    return parseFind(r.text);
  }

  async waitFor({ id, name, type, text, textContains, visible, absent, equals, contains, matches, enabled, checked, timeout = 8000 }) {
    const query = { ...(id && { automationId: id }), ...(name && { name }), ...(type && { type }), ...(text && { text, textContains: !!textContains }) };
    const wantVisible = visible || equals != null || contains != null || matches != null || checked != null;
    const start = Date.now(); let last;
    while (true) {
      last = await this.find(query, { includeHidden: !wantVisible && !absent ? true : false, detail: enabled != null || checked != null ? 'normal' : 'compact' });
      const el = last.items.find((i) => !i.hidden);
      let ok;
      if (absent) ok = !el;
      else if (!el) ok = false;
      else if (equals != null) ok = el.text === equals;
      else if (contains != null) ok = el.text.toLowerCase().includes(String(contains).toLowerCase());
      else if (matches != null) ok = new RegExp(matches).test(el.text);
      else if (checked != null) ok = /\{[^}]*\bchecked\b/.test(el.line) === !!checked;
      else if (enabled != null) ok = enabled ? !/disabled/i.test(el.line) : /disabled/i.test(el.line);
      else ok = true;
      if (ok) return el ?? { text: '' };
      if (Date.now() - start > timeout) {
        const what = id ?? name ?? type ?? text;
        const seen = el ? `saw "${el.text}"` : last.count ? 'only hidden matches' : 'no match';
        const want = absent ? 'to be absent' : equals != null ? `text == "${equals}"` : contains != null ? `text contains "${contains}"`
          : matches != null ? `text ~ /${matches}/` : checked != null ? (checked ? 'checked' : 'unchecked') : enabled != null ? (enabled ? 'enabled' : 'disabled') : 'visible';
        throw new Error(`Expected ${what} ${want} within ${timeout} ms; ${seen}`);
      }
      await sleep(250);
    }
  }

  async act(id, action = 'invoke', params) {
    await this.waitFor({ id, visible: true });
    const r = await this.mcp.tool('uno_app_element_peer_action', { automationId: id, action, ...(params && { actionParameters: params }) });
    if (/not found|no element|failed|does not support/i.test(r.text) && !/succe/i.test(r.text)) throw new Error(`${action} ${id}: ${r.text.slice(0, 300)}`);
    if (id.startsWith('DevPanel.') && action === 'invoke') await this.settle(id);
    return r.text;
  }

  /** Wait until an async command button is enabled again (MVUX disables it while the command runs). */
  async settle(id, timeout = 10_000) {
    const start = Date.now();
    await sleep(100);
    while (Date.now() - start < timeout) {
      const f = await this.find({ automationId: id }, { detail: 'normal' });
      if (!f.items.some((i) => /\{[^}]*disabled|!disabled|IsEnabled=False/i.test(i.line))) return;
      await sleep(150);
    }
    throw new Error(`${id} stayed busy for ${timeout} ms`);
  }

  async tab(name) {
    // Compact shows the TabBar, Medium/Expanded the NavigationView: use whichever is visible.
    for (const id of [`Main.Tab.${name}`, `Main.Nav.${name}`]) {
      const f = await this.find({ automationId: id }, { includeHidden: false });
      if (f.items.some((i) => !i.hidden)) { await this.act(id, 'select'); return id; }
    }
    throw new Error(`No visible tab or nav item for ${name}`);
  }

  /** Toggle the chip whose label reads `label` (category chips carry their AutomationId on the inner text, see O-3). */
  async chip(label) {
    let chips;
    for (const start = Date.now(); Date.now() - start < 8000; await sleep(250)) {
      chips = await this.find({ type: 'Chip' }, { includeHidden: false, maxResults: 50, detail: 'normal' });
      if (chips.count) break;
    }
    for (const c of chips.items) {
      const t = await this.find({ type: 'TextBlock', scopeRef: c.ref }, { includeHidden: false });
      if (t.items.some((x) => x.text === label)) {
        // "Pick" semantics: leave an already-selected chip alone (toggling it would deselect it).
        if (/\{[^}]*\bchecked\b/.test(c.line)) return;
        await this.mcp.tool('uno_app_element_peer_action', { elementRef: c.ref, action: 'toggle' });
        await sleep(300);
        return;
      }
    }
    throw new Error(`No visible chip labelled "${label}" (saw ${chips.count} chips)`);
  }

  /** Select the item labelled `label` in the list with AutomationId `listId` (ListView / NavigationView-style lists). */
  async listItem(listId, label) {
    const list = await this.waitFor({ id: listId, visible: true });
    const scope = (await this.find({ automationId: listId }, { includeHidden: false })).items[0]?.ref;
    for (const start = Date.now(); Date.now() - start < 8000; await sleep(250)) {
      const items = await this.find({ type: 'ListViewItem', scopeRef: scope }, { includeHidden: false, maxResults: 50 });
      for (const it of items.items) {
        const t = await this.find({ type: 'TextBlock', scopeRef: it.ref }, { includeHidden: false });
        if (t.items.some((x) => x.text === label)) {
          await this.mcp.tool('uno_app_element_peer_action', { elementRef: it.ref, action: 'select' });
          await sleep(300);
          return list;
        }
      }
    }
    throw new Error(`No item labelled "${label}" in ${listId}`);
  }

  async back() {
    const f = await this.find({ type: 'AppBarButton' }, { includeHidden: false });
    const btn = f.items.find((i) => !i.hidden);
    if (!btn) throw new Error('No visible back button (AppBarButton)');
    await this.mcp.tool('uno_app_element_peer_default_action', { elementRef: btn.ref });
    await sleep(400);
  }

  async resize(size) {
    const [w, h] = Array.isArray(size) ? size : SIZES[size];
    await this.mcp.tool('uno_app_resize', { width: w, height: h });
    this.size = Array.isArray(size) ? `${w}x${h}` : size;
    await sleep(500);
  }

  async screenshot(label) {
    const r = await this.mcp.tool('uno_app_get_screenshot', { fileType: 'png', returnImage: true, maxWidth: 640 }, 30_000);
    const img = r.images[0];
    if (!img) return null;
    const file = `${String(this.shotIndex++).padStart(2, '0')}-${label.replace(/[^\w.-]+/g, '-').slice(0, 40)}.png`;
    fs.mkdirSync(this.testDir, { recursive: true });
    fs.writeFileSync(path.join(this.testDir, file), Buffer.from(img.data, 'base64'));
    return path.relative(RESULTS_DIR, path.join(this.testDir, file)).split(path.sep).join('/');
  }

  // ── fixture: a known world through the DevPanel (F035) ────────────────
  /** Back out of pushed pages (StorePicker, Cart, Checkout…) until the tab shell is showing. */
  async toShell() {
    for (let i = 0; i < 6; i++) {
      const tabs = await this.find({ automationId: 'Main.Tab.Account' }, { includeHidden: false });
      const nav = await this.find({ automationId: 'Main.Nav.Account' }, { includeHidden: false });
      if ([...tabs.items, ...nav.items].some((x) => !x.hidden)) return;
      // Pages that end a flow have an explicit exit instead of a back button.
      const exit = await this.find({ automationId: 'OrderConfirmation.BackToHome' }, { includeHidden: false });
      if (exit.items.some((x) => !x.hidden)) { await this.act('OrderConfirmation.BackToHome'); await sleep(400); continue; }
      await this.back();
    }
    throw new Error('Could not get back to the tab shell');
  }

  async setup(s = {}) {
    await this.resize(s.size ?? 'compact');
    await this.toShell();
    await this.tab('Account');
    for (let i = 0; i < 7; i++) await this.act('Account.Version');
    await this.waitFor({ id: 'DevPanel.Status', visible: true, timeout: 10_000 });
    await this.act('DevPanel.ResetDeviceState');
    await this.act('DevPanel.SetLatency.0');
    await this.act('DevPanel.SignInAs.Guest');
    const status = await this.waitFor({ id: 'DevPanel.Status', visible: true });
    if (/Offline/i.test(status.text) && !/Online/i.test(status.text)) await this.act('DevPanel.SetOffline', 'toggle');
    const clock = s.clock ?? 'morning';
    if (clock === 'morning') { await this.act('DevPanel.SetNow.Morning'); await this.waitFor({ id: 'DevPanel.Status', contains: '07:45' }); }
    else if (clock === 'evening') { await this.act('DevPanel.SetNow.Evening'); await this.waitFor({ id: 'DevPanel.Status', contains: '19:30' }); }
    for (const sc of [].concat(s.scenario ?? [])) {
      await this.act(`DevPanel.Scenario.${sc}`);
      await sleep(500);
    }
    await this.back();
    if (s.store) {
      await this.waitFor({ id: 'Main.StoreChip.Name', contains: 'Choose', timeout: 5000 }).catch(() => {});
      await this.chooseStore(s.store);
    }
    const tab = s.tab ?? 'Home';
    await this.tab(tab);
    // Only the selected tab's page may be showing: a page left visible underneath once made menu tests pass on a hidden menu.
    await this.waitFor({ id: `${tab}.Page`, visible: true });
    for (const other of ['Home', 'Menu', 'Orders', 'Account'].filter((t) => t !== tab)) {
      await this.waitFor({ id: `${other}.Page`, absent: true, timeout: 3000 })
        .catch(() => { throw new Error(`After selecting the ${tab} tab, the ${other} page is still showing`); });
    }
  }

  async chooseStore(storeId) {
    await this.act('Main.StoreChip');
    await this.waitFor({ id: 'StorePicker.Page', visible: true });
    await this.act(`StorePicker.Store.${storeId}.OrderFromHere`);
    // A cart from another store asks first (US-STORE-02).
    const warn = await this.find({ automationId: 'StorePicker.SwitchWarning.Confirm' }, { includeHidden: false });
    if (warn.items.some((i) => !i.hidden)) await this.act('StorePicker.SwitchWarning.Confirm');
    await this.waitFor({ id: 'StorePicker.Page', absent: true });
    await this.waitFor({ id: 'Main.StoreChip.Name', matches: '^(?!Choose)', timeout: 5000 });
  }

  // ── steps ────────────────────────────────────────────────────────────
  describe(step) {
    if (step.say) return step.say;
    const k = Object.keys(step).find((x) => !['timeout', 'say', 'text', 'value', 'equals', 'contains', 'matches', 'visible', 'absent', 'enabled', 'checked'].includes(x));
    const v = step[k];
    switch (k) {
      case 'invoke': return `Tap ${v}`;
      case 'toggle': return `Toggle ${v}`;
      case 'select': return `Select ${v}`;
      case 'type': return `Type "${step.text}" into ${v}`;
      case 'setValue': return `Set ${v} to "${step.value}"`;
      case 'tab': return `Go to the ${v} tab`;
      case 'back': return 'Go back';
      case 'resize': return `Resize to ${Array.isArray(v) ? v.join('×') : v}`;
      case 'chooseStore': return `Choose the ${v} store`;
      case 'chip': return `Pick the "${v}" chip`;
      case 'listItem': return `Pick "${step.text}" in ${v}`;
      case 'screenshot': return `Screenshot: ${v}`;
      case 'wait': return `Wait ${v} ms`;
      case 'expect': {
        const how = step.absent ? 'is gone' : step.equals != null ? `reads "${step.equals}"` : step.contains != null ? `contains "${step.contains}"`
          : step.matches != null ? `matches /${step.matches}/` : step.checked === true ? 'is checked' : step.checked === false ? 'is unchecked' : step.enabled === false ? 'is disabled' : step.enabled ? 'is enabled' : 'is visible';
        return `Expect ${v} ${how}`;
      }
      default: return JSON.stringify(step);
    }
  }

  async step(step) {
    const k = Object.keys(step).find((x) => !['timeout', 'say'].includes(x));
    const v = step[k];
    switch (k) {
      case 'invoke': case 'toggle': case 'select': return this.act(v, k);
      case 'setValue': return this.act(v, 'setValue', [String(step.value)]);
      case 'type': await this.waitFor({ id: v, visible: true }); return this.mcp.tool('uno_app_type_text', { automationId: v, text: step.text, intervalInMs: 10 });
      case 'tab': return this.tab(v);
      case 'back': return this.back();
      case 'resize': return this.resize(v);
      case 'chooseStore': return this.chooseStore(v);
      case 'chip': return this.chip(v);
      case 'listItem': return this.listItem(v, step.text);
      case 'wait': return sleep(v);
      case 'screenshot': return { shot: await this.screenshot(v) };
      case 'expect': {
        const el = await this.waitFor({ id: v, ...step, timeout: step.timeout ?? 8000 });
        return { observed: el?.text };
      }
      default: throw new Error(`Unknown step ${JSON.stringify(step)}`);
    }
  }

  async runTest(test) {
    this.testDir = path.join(this.runDir, test.id); this.shotIndex = 1;
    const result = { id: test.id, title: test.title, status: 'running', steps: [], shots: [], startedAt: new Date().toISOString() };
    const t0 = Date.now();
    this.emit({ type: 'test-start', id: test.id });
    const all = [{ setup: test.setup ?? {}, say: setupLabel(test.setup ?? {}) }, ...test.steps];
    for (let i = 0; i < all.length; i++) {
      const s = all[i];
      const say = s.say ?? this.describe(s);
      const st = { index: i, say, status: 'running' };
      this.emit({ type: 'step', id: test.id, step: st });
      const s0 = Date.now();
      try {
        const out = s.setup ? await this.setup(s.setup) : await this.step(s);
        st.status = 'pass';
        if (out?.observed != null) st.observed = out.observed;
        if (out?.shot) { st.shot = out.shot; result.shots.push({ label: s.screenshot, file: out.shot }); }
      } catch (e) {
        st.status = 'fail'; st.error = e.message;
        try { const shot = await this.screenshot('failure'); if (shot) { st.shot = shot; result.shots.push({ label: 'At failure', file: shot }); } } catch {}
      }
      st.ms = Date.now() - s0;
      result.steps.push(st);
      this.emit({ type: 'step', id: test.id, step: st });
      if (st.status === 'fail') break;
    }
    result.status = result.steps.every((s) => s.status === 'pass') && result.steps.length === all.length ? 'pass' : 'fail';
    result.ms = Date.now() - t0;
    result.error = result.steps.find((s) => s.status === 'fail')?.error;
    this.emit({ type: 'test-end', id: test.id, result });
    return result;
  }
}

function setupLabel(s) {
  const parts = [`${s.size ?? 'compact'} window`, 'reset device', s.clock === 'real' ? 'real time' : `clock ${s.clock === 'evening' ? '7:30 PM' : '7:45 AM'} Seattle`];
  if (s.scenario) parts.push(`scenario ${[].concat(s.scenario).join(' + ')}`);
  if (s.store) parts.push(`store ${s.store}`);
  return `Setup via DevPanel: ${parts.join(', ')}`;
}
