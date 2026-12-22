'use strict';
require('./test-data-common')('data-cultures.js','WIKI_CULTURES', (d, check, unique, local) => {
 const names={Starmound:'星墓',Irontree:'鉄樹',Forge:'炉',Whitecrown:'白冠',Tidering:'潮環',Skymark:'空標'};
 unique(d.cultures,6,'cultures'); for(const c of d.cultures || []) { check(names[c.id] === c.name.ja && c.id === c.name.en,'culture name '+c.id); local(c.focus,c.id+' focus'); local(c.support,c.id+' support'); }
 const expected={BioPurifier:-2,CataclysmVanguard:-2,DeepArchiveSage:-2,Forge:-1,FortressArtificer:-2,FrontierExplorer:-2,HeavyArtificer:-2,HorizonPathfinder:-2,Irontree:0,Skymark:0,SphereArbiter:-2,Starmound:0,ThermalColossus:-2,TideStrider:-2,Tidering:-1,Whitecrown:0};
 unique(d.xenotypes,16,'xenotypes'); for(const x of d.xenotypes || []) { const id=x.id.replace(/^INH_Xeno_/,''); check(Object.prototype.hasOwnProperty.call(expected,id) && x.id === 'INH_Xeno_'+id && x.metabolism === expected[id], 'metabolism '+x.id); check(Number.isInteger(x.geneCount) && x.geneCount > 0 && Array.isArray(x.representativeGenes) && x.representativeGenes.length > 0 && x.representativeGenes.every(g=>typeof g==='string' && g.length>0),'genes '+x.id); local(x.name,x.id+' name'); local(x.description,x.id+' description'); }
});
