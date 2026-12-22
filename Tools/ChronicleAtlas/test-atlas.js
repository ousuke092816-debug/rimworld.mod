const fs=require('fs'),vm=require('vm'),assert=require('assert');
const html=fs.readFileSync(__dirname+'/index.html','utf8');
class Element{constructor(tag){this.tag=tag;this.children=[];this.events={};this.value='';this.checked=false;this.textContent='';this.attributes={};}appendChild(e){this.children.push(e);return e}replaceChildren(){this.children=[]}setAttribute(k,v){this.attributes[k]=v}addEventListener(k,f){this.events[k]=f}fire(k){assert(this.events[k],k);this.events[k]()} }
const ids={};['title','intro','lang','tabs','search','nation','type','spoiler','nationLabel','typeLabel','spoilerLabel','status','content','footer'].forEach(x=>ids[x]=new Element(x));
const document={documentElement:{},getElementById:id=>ids[id],createElement:tag=>new Element(tag)};
const script=html.match(/<script>([\s\S]*?)<\/script>/)[1];vm.runInNewContext(script,{document});
function text(e){return e.textContent+' '+e.children.map(text).join(' ')}
function tab(i){ids.tabs.children[i].fire('click')}
function change(id,value){ids[id].value=value;ids[id].fire(id==='search'?'input':'change')}
assert.deepStrictEqual([0,1,2,3,4].map(i=>{tab(i);return ids.content.children.length}),[30,24,18,12,10]);
assert(text(ids.content).includes('ネタバレを隠しています'));assert(!text(ids.content).includes('次の世代が家に集う'));
ids.spoiler.checked=true;ids.spoiler.fire('change');assert(text(ids.content).includes('次の世代が家に集う'));tab(3);assert(text(ids.content).includes('大還元床'));ids.spoiler.checked=false;ids.spoiler.fire('change');assert(!text(ids.content).includes('回収中枢'));
change('search','碑守');assert.strictEqual(ids.content.children.length,1);assert(text(ids.content).includes('碑守村'));change('search','');tab(0);change('nation','0');assert.strictEqual(ids.content.children.length,5);change('type','city');assert.strictEqual(ids.content.children.length,4);change('nation','all');change('type','all');
ids.lang.fire('click');assert.strictEqual(document.documentElement.lang,'en');assert(text(ids.tabs).includes('Nations & cities'));change('search','seed vessel');assert.strictEqual(ids.content.children.length,1);assert(text(ids.content).includes('Irontree seed vessel'));ids.lang.fire('click');assert.strictEqual(document.documentElement.lang,'ja');
for(const term of ['星墓','鉄樹','炉','白冠','潮環','空標','還元群','継承圏','リラ','継ぎ手','この星の家'])assert(html.includes(term),term);
assert(!/anomaly/i.test(html));assert(!/https?:\/\//i.test(html));
console.log('PASS tabs=5 counts=30,24,18,12,10 languages=2 search=2 filters=2 spoiler=2 canonical=11 excluded=0 exceptions=0');
