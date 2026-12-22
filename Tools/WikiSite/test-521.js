const fs = require('fs');
const path = require('path');
const vm = require('vm');
const crypto = require('crypto');

const input = path.join(__dirname, 'data-cities.js');
const source = fs.readFileSync(input, 'utf8');
const context = { window: {} };
vm.runInNewContext(source, context, { filename: input, timeout: 1000 });
const data = context.window.WIKI_CITIES;
const errors = [];
function check(ok, message) { if (!ok) errors.push(message); }
const cultures = ['starmound', 'irontree', 'forge', 'whitecrown', 'tidering', 'skymark'];
const expected = cultures.flatMap(c => [1, 2, 3, 4].map(t => `${c}-l${t}`));
const cities = data && Array.isArray(data.cities) ? data.cities : [];
const ids = cities.map(c => c.id);
const duplicates = ids.length - new Set(ids).size;
const missing = expected.filter(id => !ids.includes(id));
const extra = ids.filter(id => !expected.includes(id));
check(cities.length === 24 && missing.length === 0 && extra.length === 0, 'city ID coverage');
check(duplicates === 0, 'duplicate city IDs');
for (const city of cities) {
  check(city.id === `${city.cultureId}-l${city.tier}`, `city identity: ${city.id}`);
  check(city.capital === (city.tier === 4), `capital: ${city.id}`);
  for (const field of ['culture', 'name', 'landmark', 'specialty']) {
    for (const lang of ['ja', 'en']) check(typeof city[field]?.[lang] === 'string' && city[field][lang].trim().length > 0, `${city.id}: ${field}.${lang}`);
  }
}
const seasons = Array.isArray(data?.seasonalTrade) ? data.seasonalTrade : [];
check(seasons.length === 4 && ['spring', 'summer', 'autumn', 'winter'].every(id => seasons.filter(s => s.id === id).length === 1), 'seasonal trade coverage');
for (const season of seasons) for (const field of ['name', 'advice']) for (const lang of ['ja', 'en']) check(typeof season[field]?.[lang] === 'string' && season[field][lang].trim().length > 0, `season ${season.id}: ${field}.${lang}`);
// Distinctive simplified forms only: shared Japanese/Chinese characters cannot be classified by code point alone.
const simplified = /[\u6c49\u8bed\u9f99\u95e8\u8fd9\u4e3a\u4e2a\u4eec\u8bf4\u5bf9\u8fc7\u8fd8\u8fdb\u957f\u4e1c\u98ce\u4e91\u65e0]/gu;
const text = JSON.stringify(data);
const simplifiedHits = [...text.matchAll(simplified)].map(m => m[0]);
const excludedHits = (text.match(/anomaly|アノマリー/gi) || []).length;
check(simplifiedHits.length === 0, `simplified-character candidates: ${simplifiedHits.join('')}`);
check(excludedHits === 0, 'excluded DLC reference');
const report = `# Batch 521b 検証\n\n- 対象: \`Tools/WikiSite/data-cities.js\`\n- SHA-256: \`${crypto.createHash('sha256').update(source).digest('hex')}\`\n- 実行: \`node Tools/WikiSite/test-521.js\` (Node ${process.version})\n- 結果: **${errors.length ? 'FAIL' : 'PASS'}**\n- 都市: ${24 - missing.length}/24、実件数 ${cities.length}、重複 ID ${duplicates}、想定外 ${extra.length}\n- 都市の文化・階層・首都属性、日英名称・ランドマーク・特産: ${errors.filter(e => /city|capital|culture|name|landmark|specialty/.test(e)).length ? '要確認' : '検査済み'}\n- 季節交易: ${seasons.length}/4、日英名称・助言を検査\n- 簡体字候補: ${simplifiedHits.length} 件（指定文字集合による検査。日本語と共通する字形は文字単位で判別できない）\n- 除外 DLC 名: ${excludedHits} 件（英語名・カタカナ表記を検査）\n- エラー: ${errors.length}${errors.length ? '\n\n' + errors.map(e => '- ' + e).join('\n') : ''}\n\n静的データの検査であり、交易ルートの実装やゲーム内動作の検証は含みません。\n`;
const output = path.resolve(__dirname, '../../work/codex-terra-wave14/642a-521-Verification.md');
fs.mkdirSync(path.dirname(output), { recursive: true });
fs.writeFileSync(output, report, 'utf8');
console.log(report);
process.exitCode = errors.length ? 1 : 0;
