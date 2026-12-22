// Read-only browser exercise of the UI preview. Requires Node 18+ and Chrome or Edge.
// Set CHROME_PATH if the browser is installed elsewhere.
const fs = require('fs');
const os = require('os');
const path = require('path');
const cp = require('child_process');
const { pathToFileURL } = require('url');
const crypto = require('crypto');

const source = path.resolve(__dirname, '../../Tools/UiPreview/index.html');
const bytes = fs.readFileSync(source);
const hash = b => crypto.createHash('sha256').update(b).digest('hex');
const browsers = [process.env.CHROME_PATH, 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', '/usr/bin/chromium', '/usr/bin/google-chrome'].filter(Boolean);
const browser = browsers.find(p => fs.existsSync(p));
if (!browser) throw new Error('Chrome or Edge not found; set CHROME_PATH.');

function runInPage() {
  const failures = [];
  const counts = { screens: 0, tabs: 0, clicks: 0, contexts: 0, globalClicks: 0 };
  let where = 'startup';
  window.addEventListener('error', e => {
    failures.push(where + ': ' + (e.error && e.error.stack || e.message));
    e.preventDefault();
  });
  window.addEventListener('unhandledrejection', e => {
    failures.push(where + ': unhandled rejection: ' + String(e.reason));
    e.preventDefault();
  });
  const copy = x => JSON.parse(JSON.stringify(x));
  const initial = copy(state);
  function restore(snapshot) {
    for (const k of Object.keys(state)) delete state[k];
    Object.assign(state, copy(snapshot));
    render();
  }
  function check(condition, message) { if (!condition) failures.push(where + ': ' + message); }
  function click(el) {
    check(!!el && typeof el.onclick === 'function', 'missing/invalid onclick: ' + (el && el.outerHTML));
    if (el && typeof el.onclick === 'function') el.click();
  }
  try {
    check(SCREENS.length === 29, 'Expected exactly 29 screens, got ' + SCREENS.length);
    check(new Set(SCREENS.map(s => s.id)).size === SCREENS.length, 'duplicate screen IDs');
    for (const lang of ['ja', 'en']) for (const screen of SCREENS) {
      where = screen.id + '/render';
      restore(initial);
      if (state.lang !== lang) click(document.getElementById('btnToggleLang'));
      check(state.lang === lang, 'language switch failed');
      const ids = Array.from(document.querySelectorAll('[id]')).map(e => e.id);
      check(ids.length === new Set(ids).size, 'duplicate DOM IDs');
      const nav = Array.from(document.querySelectorAll('#sidebar [onclick]'))
        .find(e => e.getAttribute('onclick') === "selectScreen('" + screen.id + "')");
      click(nav);
      check(state.screen === screen.id, 'navigation did not select screen');
      check(document.querySelector('#winBody').textContent.trim().length > 0, 'empty screen body');
      check(document.querySelector('#winTitle').textContent.includes(lang === 'ja' ? screen.titleJa : screen.titleEn), 'wrong screen title');
      counts.screens++;
      const base = copy(state);
      const tabs = document.querySelectorAll('#winBody .rw-tabs button').length;
      const seeds = [];
      if (!tabs) seeds.push(base);
      for (let i = 0; i < tabs; i++) {
        where = screen.id + '/tab ' + i;
        restore(base);
        const tab = document.querySelectorAll('#winBody .rw-tabs button')[i];
        click(tab);
        const selected = document.querySelectorAll('#winBody .rw-tabs button')[i];
        check(!!selected && selected.classList.contains('active'), 'tab did not become active');
        check(document.querySelector('#winBody').textContent.trim().length > 0, 'empty tab body');
        const ids = Array.from(document.querySelectorAll('[id]')).map(e => e.id);
        check(ids.length === new Set(ids).size, 'duplicate DOM IDs');
        counts.tabs++;
        seeds.push(copy(state));
      }
      // Explore newly exposed handler strings after actions; reset before every click.
      // This covers both clickability and state-dependent controls without unbounded counters.
      const seen = new Set();
      const queue = seeds.slice();
      for (let q = 0; q < queue.length; q++) {
        if (q >= 500) { failures.push(screen.id + ': context limit reached'); break; }
        where = screen.id + '/context ' + q;
        restore(queue[q]);
        counts.contexts++;
        const handlers = Array.from(document.querySelectorAll('#winBody [onclick]')).map(e => e.getAttribute('onclick'));
        for (let i = 0; i < handlers.length; i++) {
          const key = handlers[i];
          // Exercise every element in each original tab, even when handlers repeat.
          // Further states only need handlers that have not been exercised yet.
          if (q >= seeds.length && seen.has(key)) continue;
          seen.add(key);
          where = screen.id + '/context ' + q + '/handler ' + i + ' ' + key;
          restore(queue[q]);
          const el = document.querySelectorAll('#winBody [onclick]')[i];
          check(!!el && el.getAttribute('onclick') === key, 'handler changed during reset');
          click(el);
          counts.clicks++;
          if (state.screen === screen.id) {
            const next = Array.from(document.querySelectorAll('#winBody [onclick]')).map(e => e.getAttribute('onclick'));
            if (next.some(h => !seen.has(h) && !handlers.includes(h))) queue.push(copy(state));
          }
        }
      }
    }
    // Static controls outside the body, including sidebar, alert and bottom navigation.
    restore(initial);
    const globalHandlers = Array.from(document.querySelectorAll('[onclick]')).filter(e => !e.closest('#winBody'))
      .map(e => ({ selector: e.getAttribute('onclick'), tag: e.tagName, text: e.textContent.trim() }));
    for (const item of globalHandlers) {
      where = 'global/' + item.selector + ' ' + item.text;
      restore(initial);
      const el = Array.from(document.querySelectorAll('[onclick]')).filter(e => !e.closest('#winBody'))
        .find(e => e.tagName === item.tag && e.getAttribute('onclick') === item.selector && e.textContent.trim() === item.text);
      click(el);
      counts.globalClicks++;
    }
  } catch (e) { failures.push(where + ': harness: ' + (e.stack || e)); }
  const out = document.createElement('pre');
  out.id = 'batch517-result';
  out.textContent = btoa(unescape(encodeURIComponent(JSON.stringify({ counts, failures }))));
  document.body.appendChild(out);
}

const temp = fs.mkdtempSync(path.join(os.tmpdir(), 'inheritance-ui517-'));
try {
  let html = bytes.toString('utf8');
  // Register early, so exceptions during initial render are captured too.
  html = html.replace('<script>', '<script>window.__batch517EarlyErrors=[];window.addEventListener("error",e=>window.__batch517EarlyErrors.push(e.message));</script><script>');
  html = html.replace('</body>', '<script>(' + runInPage.toString().replace('const failures = [];', 'const failures = window.__batch517EarlyErrors.slice();') + ')();</script></body>');
  const page = path.join(temp, 'index.html');
  fs.writeFileSync(page, html, 'utf8');
  const result = cp.spawnSync(browser, ['--headless', '--disable-gpu', '--no-sandbox', '--disable-extensions',
    '--no-first-run', '--user-data-dir=' + path.join(temp, 'profile'), '--dump-dom', pathToFileURL(page).href],
    { encoding: 'utf8', timeout: 120000, maxBuffer: 32 * 1024 * 1024, windowsHide: true });
  if (result.error || result.status !== 0) throw new Error('Browser failed: ' + (result.error || result.stderr));
  const match = result.stdout.match(/<pre id="batch517-result">([A-Za-z0-9+/=]+)<\/pre>/);
  if (!match) throw new Error('Browser did not return test results: ' + result.stderr.slice(-2000));
  const report = JSON.parse(Buffer.from(match[1], 'base64').toString('utf8'));
  // This finite diagnostic set cannot identify every simplified Chinese character.
  const simplified = /[\u4e2a\u4eec\u8fd9\u9f99\u8bed\u8fdb\u8fd8\u8fdc\u5f00\u95ed\u8ba1\u5212\u65e0\u8d44\u9879]/g;
  const excluded = /anomaly|\u30a2\u30ce\u30de\u30ea\u30fc|\u7570\u5e38\u4f53/ig;
  const sourceText = bytes.toString('utf8');
  const hits = [...sourceText.matchAll(simplified)].map(x => x[0] + '@' + (sourceText.slice(0,x.index).split('\n').length));
  const dlc = [...sourceText.matchAll(excluded)].map(x => x[0] + '@' + (sourceText.slice(0,x.index).split('\n').length));
  if (hits.length) report.failures.push('Simplified-character candidate hits: ' + hits.join(', '));
  if (dlc.length) report.failures.push('Excluded DLC hits: ' + dlc.join(', '));
  console.log('Static scan: simplified candidate hits=' + hits.length + ', excluded DLC hits=' + dlc.length);
  if (hash(fs.readFileSync(source)) !== hash(bytes)) report.failures.push('Source file changed during test');
  console.log('Source SHA256:', hash(bytes));
  console.log('Coverage:', JSON.stringify(report.counts));
  for (const failure of report.failures) console.error('FAIL:', failure);
  console.log(report.failures.length ? 'FAIL: ' + report.failures.length + ' problem(s)' : 'PASS: no observed errors');
  process.exitCode = report.failures.length ? 1 : 0;
} finally {
  fs.rmSync(temp, { recursive: true, force: true, maxRetries: 5, retryDelay: 300 });
}
