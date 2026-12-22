'use strict';
require('./test-data-common')('data-gear-swarm.js','WIKI_GEAR_SWARM',(d,check,unique,local)=>{
 const cultures=['Starmound','Irontree','Forge','Whitecrown','Tidering','Skymark'];
 for(const [key,n,per] of [['weapons',6,1],['buildings',24,4],['heirlooms',18,3]]) { unique(d[key],n,key); for(const c of cultures) check((d[key]||[]).filter(x=>x.culture===c).length===per,key+' '+c); }
 for(const h of d.heirlooms||[]) { local(h.name,h.id+' name'); local(h.description,h.id+' description'); check(h.marketValue>0 && h.mass>0 && h.stackLimit>0,h.id+' values'); }
 const units=d.swarm && d.swarm.units || []; unique(units,8,'swarm'); const ids=['Glider','Ingestor','MembraneShield','PressureSpitter','HardenedShell','Carrier','NodeCommander','GreatReductionBed']; for(const id of ids) check(units.some(x=>x.id===id),'unit '+id); for(const u of units){local(u.name,u.id+' name');local(u.codexTactics,u.id+' tactics');check(u.observation>0,u.id+' observation');}
});
