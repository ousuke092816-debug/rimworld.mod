'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const source = fs.readFileSync(path.join(__dirname, 'index.html'), 'utf8');
const errors = []; let exceptions = 0, checks = 0;
function check(ok, label) { checks++; if (!ok) errors.push(label); }
class Element {
  constructor(id, tag, attrs) { this.id=id; this.tag=tag; this.value=attrs.value || ''; this.min=attrs.min || ''; this.max=attrs.max || ''; this.listeners={}; this._html=''; this.textContent=''; this.dataset={}; }
  set innerHTML(v) { this._html=v; if (this.tag === 'select') { const m=/<option value="([^"]*)"/.exec(v); this.value=m ? m[1] : ''; } }
  get innerHTML() { return this._html; }
  addEventListener(type, fn) { this.listeners[type]=fn; }
  fire(type) { try { if (!this.listeners[type]) throw Error('missing listener: '+this.id); this.listeners[type](); } catch(e) { exceptions++; errors.push(this.id+': '+e.stack); } }
}
const elements={};
for (const m of source.matchAll(/<(input|select|table|output|p|button)\b([^>]*\bid="([^"]+)"[^>]*)>/g)) {
  const attrs={}; for(const a of m[2].matchAll(/\b(value|min|max)="([^"]*)"/g)) attrs[a[1]]=a[2];
  elements[m[3]]=new Element(m[3],m[1],attrs);
}
elements.metfilter.value='all';
const translated=[];
for (const m of source.matchAll(/data-ja="([^"]*)"\s+data-en="([^"]*)"/g)) { const e=new Element('', '', {}); e.dataset={ja:m[1],en:m[2]}; translated.push(e); }
const document={documentElement:{lang:'ja'},getElementById(id){if(!elements[id]) throw Error('unknown id '+id); return elements[id];},querySelectorAll(q){if(q==='[data-ja]') return translated; if(q==='input,select') return Object.values(elements).filter(e=>e.tag==='input'||e.tag==='select'); throw Error('unknown selector '+q);}};
const script=source.match(/<script>([\s\S]*?)<\/script>/);
try { if (!script) throw Error('script missing'); vm.runInNewContext(script[1],{document,console},{timeout:3000}); } catch(e) { exceptions++; errors.push('initial render: '+e.stack); }
function rows(id){return (elements[id].innerHTML.match(/<tbody>[\s\S]*?<\/tbody>/)||[''])[0].match(/<tr>/g)?.length || 0;}
function change(id,value){elements[id].value=String(value); elements[id].fire('input');}
if (!exceptions) {
  check(rows('met')===16,'met initial rows'); check(rows('gear')===6,'gear initial rows'); check(rows('heir')===18,'heir initial rows'); check(rows('tiers')===3,'tiers initial rows');
  check(elements.combat.textContent.includes('10.00') && elements.combat.textContent.includes('10.00'), 'combat default');
  change('metfilter',0); check(rows('met')===4,'met filter'); change('metfilter','all');
  for(const culture of ['Starmound','Irontree','Forge','Whitecrown','Tidering','Skymark']) { change('culture',culture); check(rows('gear')===1 && rows('heir')===3,'culture '+culture); }
  for(const unit of ['Glider','Ingestor','MembraneShield','PressureSpitter','HardenedShell','Carrier','NodeCommander','GreatReductionBed']) { change('unit',unit); check(!!elements.tactics.textContent,'unit '+unit); }
  change('hp',101); change('damage',10); change('rate',2); check(elements.combat.textContent.includes('20.00') && elements.combat.textContent.includes('5.50'),'combat rounding');
  change('damage',0); check(elements.combat.textContent.includes('算出不可'),'zero damage'); change('hp',0); check(elements.combat.textContent.includes('撃破時間: 0'),'zero hp');
  change('hp',-1); check(elements.combat.textContent.includes('入力範囲'),'invalid hp');
  for(const [v,phase] of [[100,1],[75,1],[74,2],[50,2],[49,3],[25,3],[24,4],[0,4]]) { change('boss',v); check(elements.phase.textContent.endsWith(String(phase)),'phase '+v); }
  change('boss',101); check(elements.phase.textContent.includes('0〜100'),'invalid boss');
  change('base',10); change('days',10); check(elements.tiers.innerHTML.includes('135.00') && elements.tiers.innerHTML.includes('175.00'),'outpost totals');
  change('base',''); check(elements.tiers.innerHTML.includes('—'),'invalid outpost');
  elements.lang.fire('click'); check(document.documentElement.lang==='en' && elements.phase.textContent.includes('Enter'),'English render'); check(rows('met')===16 && rows('tiers')===3,'English tables');
  elements.lang.fire('click'); check(document.documentElement.lang==='ja','Japanese render');
}
const simplified = /[\u6c49\u8bed\u9f99\u95e8\u8fd9\u4e3a\u4e2a\u4eec\u8bf4\u5bf9\u8fc7\u8fd8\u8fdb\u957f\u4e1c\u98ce\u4e91\u65e0]/gu;
const hits=[...source.matchAll(simplified)]; const excluded=new RegExp('Anom'+'aly|アノ'+'マリー','gi'); const excludedHits=[...source.matchAll(excluded)];
check(hits.length===0,'simplified candidates '+hits.length); check(excludedHits.length===0,'excluded DLC '+excludedHits.length);
const report=['# Batch 644b 検証','','- 結果: **'+(errors.length?'FAIL':'PASS')+'**','- 実行: `node Tools/BalanceLab/test-balancelab.js` ('+process.version+')','- 対象: `Tools/BalanceLab/index.html`','- SHA-256: `'+crypto.createHash('sha256').update(source).digest('hex')+'`','- 検査: '+checks+' 件、失敗 '+errors.length+' 件、捕捉した例外 '+exceptions+' 件','- 描画: 代謝 16 行、装備 6 行、家宝 18 行、拠点 3 行。絞込、8 対象、戦闘計算、境界値、日英切替を検査。','- 簡体字候補: '+hits.length+' 件（既存 Wiki 検査の識別文字集合。集合外や日中共通字は判別できない）。','- 対象外 DLC 名: '+excludedHits.length+' 件（英語名・カタカナ名の文字列検査）。','- Node 擬似 DOM による検証。実ブラウザでの見た目や資料との数値照合は対象外。','- 使用枠: 取得ツール未提供のため欠測。','','## 失敗','',''+(errors.length?errors.map(e=>'- '+e).join('\n'):'- なし'),''].join('\n');
const out=path.resolve(__dirname,'../../work/codex-terra-wave14/644b-Verification.md'); fs.mkdirSync(path.dirname(out),{recursive:true}); fs.writeFileSync(out,report,'utf8'); console.log(report); if(errors.length) process.exitCode=1;
