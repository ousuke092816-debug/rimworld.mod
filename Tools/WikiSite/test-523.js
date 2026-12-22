'use strict';
require('./test-data-common')('data-colony-dlc.js','WIKI_COLONY_DLC',(d,check,unique,local)=>{
 unique(d.dlcComparison,5,'DLC'); for(const id of ['Base','Royalty','Ideology','Biotech','Odyssey']) { const found=(d.dlcComparison||[]).filter(x=>x.id===id); check(found.length===1,'DLC '+id); if(found.length) local(found[0],id); }
 check(Array.isArray(d.colonies)&&d.colonies.length===5,'colonies count'); for(const c of d.colonies||[]){local(c,'colony');local(c.specialty,'specialty');local(c.skill,'skill');}
 check(Array.isArray(d.faq)&&d.faq.length===6,'FAQ count');for(const f of d.faq||[]){local(f.question,'question');local(f.answer,'answer');}
 check(Array.isArray(d.facilityTiers)&&d.facilityTiers.length===3 && d.facilityTiers.every((t,i)=>t.tier===i+1 && t.efficiency>0),'facility tiers');
 unique(d.crisisChoices,3,'crises'); for(const c of d.crisisChoices||[]){local(c.title,c.id+' title');local(c.detail,c.id+' detail');}
 for(const id of ['Royalty','Ideology','Biotech','Odyssey']) check((d.hubActions||[]).some(x=>x.dlc===id),'action '+id); for(const a of d.hubActions||[]){check(['Royalty','Ideology','Biotech','Odyssey'].includes(a.dlc),'action DLC');local(a.title,'action title');local(a.detail,'action detail');}
});
