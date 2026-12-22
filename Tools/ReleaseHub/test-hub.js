const fs=require('fs'),path=require('path'),vm=require('vm');
const file=path.resolve('Tools/ReleaseHub/index.html'), html=fs.readFileSync(file,'utf8');
let links=[...html.matchAll(/\bhref\s*=\s*(["'])(.*?)\1/gi)].map(m=>m[2]);
let failures=[], targets=new Set();
for(const link of links) {
  if(/^(?:[a-z][a-z0-9+.-]*:|\/\/|\/)/i.test(link) || /[?#]/.test(link)) { failures.push('unsupported link '+link); continue; }
  const target=path.resolve(path.dirname(file),link), key=target.toLowerCase();
  if(targets.has(key)) failures.push('duplicate target '+link);
  targets.add(key);
  try { const stat=fs.statSync(target); if(link.endsWith('/')?!stat.isDirectory():!stat.isFile()) failures.push('wrong target type '+link); }
  catch(e) { failures.push('missing target '+link); }
}
// Exact link contract: eleven destinations and this hub make twelve portals.
const expected = [
  "../UiPreview/index.html",
  "../WikiSite/index.html",
  "../BalanceLab/index.html",
  "../ShowcasePage/index.html",
  "../ScenarioQuiz/index.html",
  "../CheatSheet/index.html",
  "../CompatChecker/index.html",
  "../ChronicleAtlas/index.html",
  "../SaveInspectorWeb/index.html",
  "../XenotypePlanner/index.html",
  "../FestivalAndHeirloomTracker/index.html",
  "../../Docs/CommunityKit/ContributorTranslationPack_v050.md",
  "../../Docs/Release/v050_KnownIssuesAndFaqMatrix_JA_EN.md",
  ...['JA','EN','DE','ES','FR','IT','KO','PT-BR','RU','ZH-Hant'].map(lang => '../../Docs/Release/Workshop10LanguagesBBCode/' + lang + '.txt'),
  "../../Docs/PlayerGuide/01_EightScenariosStarterGuide_JA.md",
  "../../Docs/PlayerGuide/01_EightScenariosStarterGuide_EN.md",
  "../../Docs/PlayerGuide/02_SixCulturesAndDiplomacyGuide_JA.md",
  "../../Docs/PlayerGuide/02_SixCulturesAndDiplomacyGuide_EN.md",
  "../../Docs/PlayerGuide/03_TwentyFourCitiesAndTradeAtlas_JA.md",
  "../../Docs/PlayerGuide/03_TwentyFourCitiesAndTradeAtlas_EN.md",
  "../../Docs/PlayerGuide/04_DelegatedColoniesAndCaravans_JA.md",
  "../../Docs/PlayerGuide/04_DelegatedColoniesAndCaravans_EN.md",
  "../../Docs/PlayerGuide/05_ReductionSwarmCountermeasures_JA.md",
  "../../Docs/PlayerGuide/05_ReductionSwarmCountermeasures_EN.md",
  "../../Docs/PlayerGuide/06_FourDlcAndTroubleshootingFaq_JA.md",
  "../../Docs/PlayerGuide/06_FourDlcAndTroubleshootingFaq_EN.md",
  "../../Docs/PlayerGuide/13_ChallengeScenariosAndEndgameGuide_JA_EN.md",
  "../../Docs/PlayerGuide/14_PerformanceAndModCompatibilityFAQ_JA_EN.md",
  "../../Docs/CommunityKit/BugReportGuide_JA.md",
  "../../Docs/CommunityKit/BugReportGuide_EN.md",
  "../../Docs/CommunityKit/ModdingAndAddonApiGuide_JA.md",
  "../../Docs/CommunityKit/ModdingAndAddonApiGuide_EN.md",
  "../../Docs/CommunityKit/SixCultureLoreBible_JA.md",
  "../../Docs/CommunityKit/SixCultureLoreBible_EN.md",
  "../../Docs/CommunityKit/TranslatorStarterGuide_JA.md",
  "../../Docs/CommunityKit/TranslatorStarterGuide_EN.md",
  "../../Docs/CommunityKit/TranslationGlossary_Master.csv",
  "../../Docs/CommunityKit/ModderExtensionAPI_v050.md",
  "../../Docs/Release/v050_TrailerAndScreenshotShotList_JA_EN.md",
  "../../Docs/Release/ArtFinalPhaseRunbook_v050.md",
  "../../Docs/CommunityKit/Locales/",
  "../../Docs/CommunityKit/StoreCopy/"
];
for (const link of expected) if (!links.includes(link)) failures.push('missing expected link '+link);
for (const link of links) if (!expected.includes(link)) failures.push('unexpected link '+link);
if (links.length !== expected.length) failures.push('unexpected link count '+links.length);
if(/(?:https?:)?\/\/|Anomaly/i.test(html)) failures.push('external URL or excluded term');
let buttons=['ja','en'].map(lang=>({lang,attrs:{},getAttribute(k){return k==='data-lang'?this.lang:this.attrs[k]},setAttribute(k,v){this.attrs[k]=v},addEventListener(k,f){this.click=f}}));
let document={documentElement:{lang:'ja'},querySelectorAll(){return buttons}};
vm.runInNewContext(html.match(/<script>([\s\S]*?)<\/script>/)[1],{document});
buttons[1].click();if(document.documentElement.lang!=='en'||buttons[1].attrs['aria-pressed']!=='true'||buttons[0].attrs['aria-pressed']!=='false') failures.push('English switch');
buttons[0].click();if(document.documentElement.lang!=='ja'||buttons[0].attrs['aria-pressed']!=='true') failures.push('Japanese switch');
console.log('links='+links.length+' unique targets='+targets.size+' total failures='+failures.length);if(failures.length){console.error(failures);process.exit(1)}
