const fs=require('fs'),vm=require('vm'),assert=require('assert'),path=require('path');
const html=fs.readFileSync(path.join(__dirname,'index.html'),'utf8');
const scripts=[...html.matchAll(/<script\b[^>]*>([\s\S]*?)<\/script>/gi)];
assert.strictEqual(scripts.length,1);
const elements={};
const document={getElementById(id){return elements[id]||(elements[id]={innerHTML:'',textContent:'',style:{},classList:{toggle(){}}});}};
const context=vm.createContext({document,console});
vm.runInContext(scripts[0][1],context,{timeout:3000});
const screens=vm.runInContext('SCREENS.map(s => ({id:s.id, titleJa:s.titleJa, titleEn:s.titleEn}))',context);
assert.strictEqual(screens.length,29); assert.strictEqual(new Set(screens.map(s=>s.id)).size,29);
for(const screen of screens){
  context.screenId=screen.id;
  vm.runInContext('selectScreen(screenId)',context,{timeout:3000});
  assert.ok(elements.winBody.innerHTML.trim().length>50,screen.id+' empty body');
  assert.ok(elements.winTitle.innerHTML.includes(screen.titleJa),screen.id+' wrong title');
  assert.ok(elements.screenMeta.innerHTML.length>0,screen.id+' missing metadata');
  console.log('PASS '+screen.id);
}
console.log('29/29 screens passed');
