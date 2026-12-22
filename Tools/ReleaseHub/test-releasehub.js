'use strict';
const fs = require('fs');
const path = require('path');
const vm = require('vm');
const crypto = require('crypto');
const root = path.resolve(__dirname, '../..');
const file = path.join(__dirname, 'index.html');
const output = path.join(root, 'work/codex-terra-wave18/781b-Verification.md');
const errors = [];
let checks = 0;
function check(ok, message) { checks++; if (!ok) errors.push(message); }
let source = '';
let links = [];
let simplifiedHits = [];
let excludedHits = [];
try {
  source = fs.readFileSync(file, 'utf8');
  links = Array.from(source.matchAll(/\bhref\s*=\s*(["'])(.*?)\1/gi), m => m[2]);
  check(links.length > 0, 'no links found');
  for (const href of links) {
    check(!/^(?:[a-z][a-z0-9+.-]*:|\/\/|\/)/i.test(href), 'non-relative link: ' + href);
    try {
      const url = new URL(href, 'file:///' + file.replace(/\\/g, '/'));
      const target = require('url').fileURLToPath(url);
      const stat = fs.statSync(target);
      check(href.endsWith('/') ? stat.isDirectory() : stat.isFile(), 'wrong target type: ' + href);
      if (url.hash) {
        const content = fs.readFileSync(target, 'utf8');
        const id = decodeURIComponent(url.hash.slice(1));
        check(content.includes('id="' + id + '"') || content.includes("id='" + id + "'"), 'missing fragment: ' + href);
      }
    } catch (e) { check(false, 'unresolvable link: ' + href + ' (' + e.message + ')'); }
  }
  for (const name of ['UiPreview', 'WikiSite', 'BalanceLab', 'ShowcasePage', 'ScenarioQuiz', 'CheatSheet'])
    check(links.includes('../' + name + '/index.html'), 'missing tool: ' + name);
  for (const directory of ['Locales', 'StoreCopy'])
    check(links.includes('../../Docs/CommunityKit/' + directory + '/'), 'missing kit directory: ' + directory);
  for (const language of ['ChineseTraditional', 'French', 'German', 'Italian', 'Korean', 'PortugueseBrazilian', 'Russian', 'Spanish']) {
    const target = path.join(root, 'Docs/CommunityKit/Locales', language + '_Core100.xml');
    check(fs.existsSync(target) && fs.statSync(target).isFile(), 'missing language kit: ' + language);
  }
  const buttonTags = Array.from(source.matchAll(/<button\b([^>]*)>/gi), m => m[1]);
  const buttons = buttonTags.map(tag => {
    const attrs = {};
    for (const m of tag.matchAll(/([\w-]+)\s*=\s*"([^"]*)"/g)) attrs[m[1]] = m[2];
    return { attrs, getAttribute(k) { return this.attrs[k]; }, setAttribute(k, v) { this.attrs[k] = v; }, addEventListener(type, fn) { this[type] = fn; } };
  });
  const doc = { documentElement: { lang: (source.match(/<html\s+lang="([^"]+)"/i) || [])[1] }, querySelectorAll(selector) { if (selector !== '[data-lang]') throw Error('unexpected selector'); return buttons.filter(b => b.attrs['data-lang']); } };
  const scripts = Array.from(source.matchAll(/<script\b[^>]*>([\s\S]*?)<\/script>/gi), m => m[1]);
  check(scripts.length > 0, 'no inline script');
  for (const script of scripts) vm.runInNewContext(script, { document: doc }, { timeout: 1000 });
  check(buttons.length === 2, 'expected two language buttons');
  check(doc.documentElement.lang === 'ja', 'initial language');
  check(/\[lang=en\]\s+\.ja\s*,\s*\[lang=ja\]\s+\.en\s*\{\s*display\s*:\s*none/i.test(source), 'language visibility CSS missing');
  for (const lang of ['en', 'ja', 'en', 'ja']) {
    const button = buttons.find(b => b.getAttribute('data-lang') === lang);
    check(!!button && typeof button.click === 'function', 'missing click handler: ' + lang);
    if (!button || typeof button.click !== 'function') continue;
    button.click.call(button);
    check(doc.documentElement.lang === lang, 'language switch: ' + lang);
    for (const b of buttons) check(b.getAttribute('aria-pressed') === (b === button ? 'true' : 'false'), 'pressed state: ' + lang);
    check(new RegExp('class="[^" ]*' + lang + '(?:[ "-])').test(source), 'missing language content: ' + lang);
  }
  const simplified = /[\u6c49\u8bed\u9f99\u95e8\u8fd9\u4e3a\u4e2a\u4eec\u8bf4\u5bf9\u8fc7\u8fd8\u8fdb\u957f\u4e1c\u98ce\u4e91\u65e0]/gu;
  simplifiedHits = Array.from(source.matchAll(simplified));
  excludedHits = Array.from(source.matchAll(new RegExp('Anom' + 'aly|アノ' + 'マリー', 'gi')));
  check(simplifiedHits.length === 0, 'simplified candidates: ' + simplifiedHits.length);
  check(excludedHits.length === 0, 'excluded DLC occurrences: ' + excludedHits.length);
} catch (e) { errors.push('exception: ' + (e.stack || e.message)); }
const result = errors.length ? 'FAIL' : 'PASS';
const report = ['# Batch 781b 検証', '', '- 結果: **' + result + '**', '- 対象: `Tools/ReleaseHub/index.html`', '- SHA-256: `' + crypto.createHash('sha256').update(source).digest('hex') + '`', '- 実行: `node Tools/ReleaseHub/test-releasehub.js` (' + process.version + ')', '- Links: ' + links.length + ' relative targets checked as files or directories; six tools, two kit directories, and eight Core100 files checked.', '- Unexpected exceptions: ' + errors.filter(e => e.startsWith('exception:')).length, '- Node 擬似 DOM: スクリプトを実行し、日英の往復操作、言語属性、ボタン状態、表示切替 CSS を検査。', '- 簡体字候補: ' + simplifiedHits.length + ' 件（既存検査と同じ限定文字集合。集合外や日本語と共通の字形は判定できない）。', '- 対象外 DLC 名: ' + excludedHits.length + ' 件（英語名・カタカナ名の文字列検査）。', '- 検査: ' + checks + ' 件、失敗: ' + errors.length + ' 件。', '- 実ブラウザ描画、リンク先の内容、全ガイドの網羅性は未検証。', '- 使用枠: 取得ツールが提供されていないため欠測。', '', '## 失敗', '', errors.length ? errors.map(e => '- ' + e.replace(/\n/g, ' ')).join('\n') : '- なし', ''].join('\n');
fs.mkdirSync(path.dirname(output), { recursive: true });
fs.writeFileSync(output, report, 'utf8');
console.log(result + ': ' + checks + ' checks, ' + errors.length + ' failures; report: ' + output);
if (errors.length) { console.error(errors.join('\n')); process.exitCode = 1; }
