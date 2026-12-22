'use strict';
const fs=require('fs'),path=require('path'),cp=require('child_process');
const dir=__dirname, html=fs.readFileSync(path.join(dir,'index.html'),'utf8');
const test=`<script>
try {
 let count=0; function check(x,msg){if(!x)throw Error(msg);count++}
 const xml='<savegame><game><tickManager><ticksGame>120000</ticksGame></tickManager><components><li Class="Example"><x>'+ 'a'.repeat(1048576) +'</x></li></components><inheritanceHeader><schemaVersion>9</schemaVersion><worldMode>&lt;img src=x onerror=alert(1)&gt;</worldMode></inheritanceHeader></game></savegame>';
 let ja=inspect(xml,'ja'),en=inspect(xml,'en');
 check(ja.includes('schemaVersion: 9'),'header');check(ja.includes('2.00'),'days');check(ja.includes(words.ja.large),'size');check(en.includes('Size warning'),'english');
 document.getElementById('lang').value='en';document.getElementById('lang').onchange();check(document.getElementById('run').textContent==='Inspect','language switch');
 document.getElementById('xml').value=xml;run();check(document.getElementById('out').querySelector('img')===null,'xss');check(document.getElementById('out').textContent.includes('<img'),'text preserved');
 try{inspect('<savegame>','ja');throw Error('accepted malformed')}catch(e){check(e.message===words.ja.bad,'malformed')}
 try{inspect('<!DOCTYPE savegame><savegame/>','en');throw Error('accepted dtd')}catch(e){check(e.message===words.en.dtd,'dtd')}
 document.body.setAttribute('data-test','PASS '+count);
}catch(e){document.body.setAttribute('data-test','FAIL '+e.message)}
</script>`;
const file=path.join(dir,'.test-run.html'), profile=path.join(dir,'.chrome-profile');
try{fs.writeFileSync(file,html.replace('</body>',test+'</body>'));const chrome='C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe';const result=cp.spawnSync(chrome,['--headless','--disable-gpu','--disable-software-rasterizer','--no-sandbox','--no-first-run','--no-default-browser-check','--user-data-dir='+profile,'--dump-dom','file:///'+file.replace(/\\/g,'/')],{encoding:'utf8',timeout:60000,maxBuffer:8*1024*1024});const match=(result.stdout||'').match(/data-test="([^"]+)"/);if(result.error||result.status!==0||!match||!match[1].startsWith('PASS ')){console.error('FAIL',result.error||result.status,match&&match[1],(result.stdout||'').slice(-2500),result.stderr);process.exitCode=1}else console.log(match[1]);}finally{fs.rmSync(file,{force:true});fs.rmSync(profile,{recursive:true,force:true});}



