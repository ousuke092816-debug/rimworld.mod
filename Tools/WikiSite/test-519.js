'use strict';
const fs = require('fs');
const path = require('path');
const vm = require('vm');
const crypto = require('crypto');
const sourcePath = path.join(__dirname, 'data-scenarios.js');
const source = fs.readFileSync(sourcePath, 'utf8');
const context = { window: {} };
const errors = [];
function check(ok, message) { if (!ok) errors.push(message); }
try { vm.runInNewContext(source, context, { filename: sourcePath, timeout: 1000 }); }
catch (e) { errors.push('load: ' + e.message); }
const data = context.window.WIKI_SCENARIOS || {};
const expected = ['starmound', 'irontree', 'forge', 'whitecrown', 'tidering', 'skymark', 'four_fires_one_home', 'six_hands_home'].map(x => 'INH_Scenario_' + x);
const list = Array.isArray(data.scenarios) ? data.scenarios : [];
check(list.length === 8, 'scenario count: ' + list.length);
for (const id of expected) check(list.filter(s => s.id === id).length === 1, 'missing or duplicate: ' + id);
function localized(obj, fields, label) {
  for (const lang of ['ja', 'en']) for (const field of fields)
    check(obj && obj[lang] && typeof obj[lang][field] === 'string' && obj[lang][field].trim().length > 0, label + '.' + lang + '.' + field);
}
for (const lang of ['ja', 'en']) check(data.rosterNote && typeof data.rosterNote[lang] === 'string' && data.rosterNote[lang].trim(), 'rosterNote.' + lang);
for (const s of list) {
  localized(s, ['name', 'roster', 'features', 'suggestedDifficulty', 'earlyGuide'], s.id);
  check(Number.isInteger(s.colonists) && s.colonists > 0, s.id + ' colonists');
  for (const key of ['xenotypesWithBiotech', 'supplies']) {
    const items = s[key];
    check(Array.isArray(items) && items.length > 0, s.id + ' ' + key);
    if (Array.isArray(items)) {
      const ids = new Set();
      for (const item of items) {
        check(item && typeof item.id === 'string' && item.id.trim() && Number.isInteger(item.count) && item.count > 0, s.id + ' invalid ' + key);
        if (item) { check(!ids.has(item.id), s.id + ' duplicate ' + key); ids.add(item.id); }
      }
      if (key === 'xenotypesWithBiotech') check(items.reduce((sum, item) => sum + (item && item.count || 0), 0) === s.colonists, s.id + ' roster total');
    }
  }
}
// These forms are distinctive simplified Chinese; shared Japanese/Chinese forms cannot be classified by character alone.
const simplified = /[汉语龙门国体后发这为与个们来时会说对过还进开关长东风云万无]/g;
const values = JSON.stringify(data);
const simplifiedHits = (values.match(simplified) || []);
// Common Japanese forms also appear in this sample; only unambiguous forms are used below.
const distinctive = /[汉语龙门国体后发这为与个们来时会说对过还进开关长东风云万无]/g;
const jaStrings = [];
function gather(value, key) {
  if (typeof value === 'string' && key === 'ja') jaStrings.push(value);
  else if (value && typeof value === 'object') for (const k of Object.keys(value)) gather(value[k], key === 'ja' ? 'ja' : k);
}
gather(data, '');
const hits = (jaStrings.join('\n').match(distinctive) || []);
const excluded = /anomaly|異常事態|アノマリー/i;
check(hits.length === 0, 'distinctive simplified characters: ' + hits.join(''));
check(!excluded.test(source) && !excluded.test(values), 'excluded DLC reference');
const result = errors.length ? 'FAIL' : 'PASS';
const report = ['# Batch 519b 検証', '', '- 結果: ' + result, '- 実行: `node Tools/WikiSite/test-519.js`', '- 対象: `Tools/WikiSite/data-scenarios.js`', '- SHA-256: `' + crypto.createHash('sha256').update(source).digest('hex') + '`', '- シナリオ: ' + list.length + '/8（指定 ID の重複・欠落を検査）', '- 日英: 各シナリオの名称・編成・特徴・難易度・序盤案内、および編成注記の非空を検査', '- 人数・異種族構成・物資: 正の整数、重複 ID、編成人数の合計を検査', '- 簡体字: 識別用文字集合による日本語文字列の検出 ' + hits.length + ' 件。日中共通字や集合外の字形は自動判定できない。', '- 対象外 DLC 名の検出: ' + (excluded.test(source) || excluded.test(values) ? 'あり' : '0 件'), '- 検証範囲: Node による静的データ読み込み。ゲーム内の動作や翻訳の意味的正確性は未検証。', '', '## エラー', '', errors.length ? errors.map(e => '- ' + e).join('\n') : '- なし', ''].join('\n');
const reportPath = path.join(__dirname, '../../work/codex-terra-wave14/642a-519-Verification.md');
fs.mkdirSync(path.dirname(reportPath), { recursive: true });
fs.writeFileSync(reportPath, report, 'utf8');
console.log(report);
if (errors.length) process.exitCode = 1;
