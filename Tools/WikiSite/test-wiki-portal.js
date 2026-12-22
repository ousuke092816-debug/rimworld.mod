'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), assert = require('assert'), crypto = require('crypto');
const dir = __dirname, reportPath = path.resolve(dir, '../../work/codex-terra-wave14/641b-Verification.md');
const results = [], hashes = [], errors = [];
class Element {
  constructor(tag) { this.tagName = tag; this.children = []; this.attributes = {}; this.listeners = {}; this.value = ''; this._text = ''; }
  set textContent(v) { this._text = String(v); this.children = []; }
  get textContent() { return this._text + this.children.map(c => c.textContent).join(''); }
  appendChild(e) { this.children.push(e); return e; }
  replaceChildren(...es) { this.children = es; this._text = ''; }
  setAttribute(k, v) { this.attributes[k] = String(v); }
  addEventListener(k, f) { (this.listeners[k] ||= []).push(f); }
  dispatch(k) { for (const f of this.listeners[k] || []) f({target: this, type: k}); if (this['on' + k]) this['on' + k]({target: this, type: k}); }
}
function check(name, fn) { try { fn(); results.push('PASS ' + name); } catch(e) { errors.push(name + ': ' + (e.stack || e)); results.push('FAIL ' + name); } }
try {
  const html = fs.readFileSync(path.join(dir, 'index.html'), 'utf8');
  const elements = {};
  for (const m of html.matchAll(/<([a-z][a-z0-9]*)\b[^>]*\bid="([^"]+)"[^>]*>/gi)) elements[m[2]] = new Element(m[1]);
  const document = { documentElement: {lang: 'ja'}, getElementById(id) { assert(elements[id], 'missing element: ' + id); return elements[id]; }, createElement(tag) { return new Element(tag); } };
  const context = vm.createContext({document, console}); context.window = context;
  const scripts = [...html.matchAll(/<script\b([^>]*)>([\s\S]*?)<\/script>/gi)];
  const expected = ['data-scenarios.js','data-cultures.js','data-cities.js','data-gear-swarm.js','data-colony-dlc.js'];
  const loaded = [];
  hashes.push('index.html: ' + crypto.createHash('sha256').update(html).digest('hex'));
  for (const m of scripts) {
    const src = /\bsrc="([^"]+)"/.exec(m[1]);
    if (src) { assert(expected.includes(src[1]), 'unexpected script: ' + src[1]); const body = fs.readFileSync(path.join(dir, src[1]), 'utf8'); hashes.push(src[1] + ': ' + crypto.createHash('sha256').update(body).digest('hex')); vm.runInContext(body, context, {filename: src[1], timeout: 2000}); loaded.push(src[1]); }
    else vm.runInContext(m[2], context, {filename: 'index.html inline script', timeout: 2000});
  }
  assert.deepStrictEqual(loaded, expected);
  results.push('PASS HTML and five data scripts loaded');
  const el = id => elements[id];
  const cards = e => (e.className === 'card' ? 1 : 0) + e.children.reduce((n,c) => n + cards(c), 0);
  function verifyTabs(language) {
    assert.strictEqual(el('tabs').children.length, 5);
    for (let i=0;i<5;i++) check(language + ' tab ' + (i+1), () => {
      el('tabs').children[i].dispatch('click');
      assert.strictEqual(el('tabs').children[i].attributes['aria-selected'], 'true');
      assert.strictEqual(el('tabs').children.filter(b => b.attributes['aria-selected'] === 'true').length, 1);
      const n = cards(el('content')); assert(n > 0, 'no cards rendered'); assert.strictEqual(parseInt(el('status').textContent,10), n);
      assert(el('content').children.some(c => c.tagName === 'h2'), 'missing section');
      results.push('  cards=' + n);
    });
  }
  verifyTabs('JA');
  check('search hit and empty and reset', () => {
    el('tabs').children[0].dispatch('click'); const before = cards(el('content'));
    const id = context.WIKI_SCENARIOS.scenarios[0].id; assert(id);
    el('search').value = id; el('search').dispatch('input'); assert(cards(el('content')) > 0); assert(cards(el('content')) < before);
    el('search').value = '___no_such_entry_641b___'; el('search').dispatch('input'); assert.strictEqual(cards(el('content')),0); assert(el('content').textContent.includes('該当'));
    el('search').value = ''; el('search').dispatch('input'); assert.strictEqual(cards(el('content')),before);
  });
  check('culture filter and reset', () => {
    el('tabs').children[1].dispatch('click'); const before = cards(el('content')); const culture = context.WIKI_CULTURES.cultures[0].id.toLowerCase();
    el('culture').value = culture; el('culture').dispatch('change'); assert(cards(el('content')) > 0); assert(cards(el('content')) < before);
    el('culture').value = 'all'; el('culture').dispatch('change'); assert.strictEqual(cards(el('content')),before);
  });
  check('switch to EN', () => { el('language').dispatch('click'); assert.strictEqual(document.documentElement.lang,'en'); assert.strictEqual(el('heading').textContent,'Inheritance Sphere Field Guide'); });
  verifyTabs('EN');
  check('EN search and switch back to JA', () => { el('search').value='___no_such_entry_641b___'; el('search').dispatch('input'); assert(el('content').textContent.includes('No matching entries.')); el('search').value=''; el('search').dispatch('input'); el('language').dispatch('click'); assert.strictEqual(document.documentElement.lang,'ja'); assert(el('heading').textContent.includes('継承圏')); });
} catch(e) { errors.push('load or execution: ' + (e.stack || e)); }
const pass = errors.length === 0;
const report = ['# Batch 641b 検証', '', '- 結果: **' + (pass ? 'PASS' : 'FAIL') + '**', '- 実行: `node Tools/WikiSite/test-wiki-portal.js` (' + process.version + ')', '- 実行中の未処理例外・検証失敗: ' + errors.length, '- 実 HTML のスクリプト順で 5 データと画面スクリプトを Node VM に読み込み。', '- 擬似 DOM はこの画面が使う API の限定実装。実ブラウザのレイアウト・表示・イベント伝播は検証対象外。', '- 使用枠: get_usage_limits ツールが利用できず開始・終了とも観測欠測。', '', '## 結果', '', ...results.map(x => '- ' + x), '', '## 入力 SHA-256', '', ...hashes.map(x => '- `' + x + '`'), ...(errors.length ? ['', '## 失敗', '', ...errors.map(x => '```\n' + x + '\n```')] : []), ''].join('\n');
fs.mkdirSync(path.dirname(reportPath), {recursive:true}); fs.writeFileSync(reportPath, report, 'utf8'); console.log(report); process.exitCode = pass ? 0 : 1;

