'use strict';
const fs = require('fs');
const path = require('path');
const vm = require('vm');
const crypto = require('crypto');
const assert = require('assert');
const file = path.join(__dirname, 'index.html');
const html = fs.readFileSync(file, 'utf8');
const report = path.resolve(__dirname, '../../work/codex-terra-wave14/660b-Verification.md');
const errors = [];
function check(name, fn) { try { fn(); return 'PASS'; } catch (e) { errors.push(name + ': ' + e.message); return 'FAIL'; } }
const results = [];
function test(name, fn) { results.push([name, check(name, fn)]); }
const root = { lang: (html.match(/<html\s+lang="([^"]+)"/i) || [])[1] };
let handler;
const document = { documentElement: root, title: (html.match(/<title>([^<]*)<\/title>/i) || [])[1], getElementById(id) { assert.strictEqual(id, 'language'); return { addEventListener(type, fn) { assert.strictEqual(type, 'click'); assert.strictEqual(handler, undefined); handler = fn; } }; } };
test('JA → EN → JA', () => {
  assert.match(html, /<button\b[^>]*id="language"/i);
  const scripts = [...html.matchAll(/<script\b[^>]*>([\s\S]*?)<\/script>/gi)];
  assert.strictEqual(scripts.length, 1);
  vm.runInNewContext(scripts[0][1], { document }, { timeout: 1000 });
  assert.strictEqual(typeof handler, 'function');
  assert.strictEqual(root.lang, 'ja');
  assert.strictEqual(document.title, '継承圏 | Inheritance Sphere');
  handler(); assert.strictEqual(root.lang, 'en'); assert.strictEqual(document.title, 'Inheritance Sphere | 継承圏');
  handler(); assert.strictEqual(root.lang, 'ja'); assert.strictEqual(document.title, '継承圏 | Inheritance Sphere');
});
test('日英コンテンツと表示規則', () => {
  assert.ok((html.match(/lang="ja"/g) || []).length > 1);
  assert.ok((html.match(/lang="en"/g) || []).length > 1);
  assert.match(html, /\[lang=en\]\{display:none\}/);
  assert.match(html, /html\[lang=en\] \[lang=ja\]\{display:none\}/);
  assert.match(html, /html\[lang=en\] \[lang=en\]\{display:initial\}/);
});
const terms = ['星墓','鉄樹','炉','白冠','潮環','空標','還元群','継承圏','リラ・継ぎ手','この星の家','Starmound','Irontree','Forge','Whitecrown','Tidering','Skymark','Reduction Swarm','Inheritance Sphere','Lira, the Inheritor','Home on This World'];
test('正準用語', () => { for (const term of terms) assert.ok(html.includes(term), term); });
// Conservative sample of simplified-specific forms.
const detectable = Array.from('这为个们说过还进远车见长风云专严乐习乡买仓仪众伙伪俩倾儿兰兽冈凉凤凭凯击刘则刚创删剂剑劝办务动励劲劳势勋华协卖卢历厉压厌县参双变叙叶叹听启吴员呜响哑哗唤啸喷团园围图圆圣场坏块坚坛坝坟坠垄垒垦垫堑堕墙壮声壳够夺奋奖妈妆娄娅娇娱婴婵婶孙宠宪宾寻尝岂岖岗岛岭峡币帅庐废归彻怂恳恼悬惊惧戏扑执扬扰抚抛报担拟拢择挚挛挠挡挣挤挥掳掴掷掸掺揽搀搁搂搅摆摇摊撑斓旷晕枪栏桥档检欢歼毕氢沟浇浊浑涛涝涡涣涤润涨涩渐渔渗溃滚滞滤滨滩灭炼烧烛犹独狮狱玺珑琐畅痈痉痒痪瘫癞睁瞒瞩码砖硕碍碱祸秃窃窍窑窜窝窥笃笋笺筛筝筹签纠纤纵纷纺纽线练组织绊绍绑绒绕绘绚络绳缀缝缠缴肿胀胶腻腾舰芜苇苍苏苹茧荆荐莳获萧萨虑蚀蚁蚂蛊蛮裤讯该诧诬诺谁谅谊谎谐谱谴账贪贮贱赃赈赊赌赚赛赶趋跃践跷踪轩轰辆辉辖辙迈迩递逻酝酱钓钥钦钱钳钻锄锡锣闯闷闸闹闻阀颗驭驮驯驰驶骂骄骗骚鸦鸽鸿鹏');
const simplifiedHits = Array.from(html).filter(c => detectable.includes(c));
test('簡体字候補（限定集合）', () => assert.deepStrictEqual(simplifiedHits, []));
const excludedHits = (html.match(/anomaly/gi) || []).length;
test('対象外 DLC 名', () => assert.strictEqual(excludedHits, 0));
const lines = ['# 660b 検証結果', '', `対象: Tools/ShowcasePage/index.html`, `SHA-256: ${crypto.createHash('sha256').update(html, 'utf8').digest('hex')}`, `Node: ${process.version}`, '', ...results.map(([n, r]) => `- ${n}: ${r}`), '', `- 捕捉した例外・検証失敗: ${errors.length}`, `- 簡体字候補ヒット: ${simplifiedHits.length}`, `- 対象外 DLC 名ヒット: ${excludedHits}`, '', '擬似 DOM はイベントと言語属性・タイトルを検証する。CSS 描画や実ブラウザの動作は検証しない。文字検査は限定集合による検出であり、日中共通文字や集合外の文字を含む簡体字の不存在を証明しない。', ...(errors.length ? ['', ...errors.map(e => '- ' + e)] : []), ''];
fs.mkdirSync(path.dirname(report), { recursive: true });
fs.writeFileSync(report, lines.join('\n'), 'utf8');
console.log(lines.join('\n'));
if (errors.length) process.exitCode = 1;
