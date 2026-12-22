param([string]$Root = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$outDir = Join-Path $Root 'work/codex-terra-wave15'
[IO.Directory]::CreateDirectory($outDir) | Out-Null
$registry = Join-Path $outDir '692a-ScribeRegistry.md'
$out = Join-Path $outDir '692a-SaveSchemaEvolutionMatrix.md'
& (Join-Path $Root 'Tools/Audit-CompleteScribeRegistry_Wave12.ps1') -Root $Root -Output $registry
$node = (Get-Command node.exe -ErrorAction Stop).Source
$js = @'
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const [root,registry,out]=process.argv.slice(2);
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
let sources=[];function walk(d){for(const e of fs.readdirSync(d,{withFileTypes:true})){let p=path.join(d,e.name);if(e.isDirectory())walk(p);else if(e.name.endsWith('.cs'))sources.push(path.relative(root,p).replace(/\\/g,'/'))}}walk(path.join(root,'Source'));
let reg=fs.readFileSync(registry,'utf8'), manifest=reg.split('\n').filter(x=>x.startsWith('- `Source/')).map(x=>x.slice(3).split(' ')[0]);
if(sources.length!==manifest.length||sources.some(x=>!manifest.includes(x)))throw Error('Registry does not cover all Source files');
let evidence=[];function add(label,rel){let p=path.join(root,rel),b=fs.readFileSync(p),lines=b.toString('utf8').split(/\r?\n/).filter(Boolean),keys=new Set();for(let line of lines){let field=line.split('\t')[0];for(let m of field.matchAll(/(?:^|\/)([^\/@#\[]+)\[\d+\]/g))keys.add(m[1])}evidence.push({label,rel,hash:hash(b),lines:lines.length,keys})}
for(let n of [1,2])for(let f of ['Original','Loaded','Migrated','Rechecked','Migrated-Rechecked'])add('p'+n+' '+f,`work/stage2-legacy-save-1219/p${n}/fields/${f}.tsv`);
for(let n=1;n<=9;n++)for(let f of ['Day15','Loaded','Day15-Loaded'])add('s'+n+' '+f,`work/stage5-scenarios-1219/final/s${n}/fields/${f}.tsv`);
let diff=evidence.filter(x=>/Migrated-Rechecked|Day15-Loaded/.test(x.label));
let rows=[],group='';for(let line of reg.split('\n')){if(line.startsWith('### '))group=line.slice(4);let m=line.match(/^\| (\d+) \| (Scribe_[^|]+) \| ([^|]*) \| ([^|]*) \| (.*) \|$/);if(m)rows.push({group,line:m[1],api:m[2].trim(),field:m[3].trim(),key:m[4].trim(),def:m[5].trim()})}
if(!rows.length||!evidence.length)throw Error('Empty registry or evidence');
let text=['# Save schema evolution matrix','','Audit execution: PASS (inventory and evidence cross-reference only).','',`Source files: ${sources.length}; Scribe calls: ${rows.length}; evidence files: ${evidence.length}; nonempty same-tick difference files: ${diff.filter(x=>x.lines).length}.`,'','Each evidence column counts files containing the exact literal key as a path segment. Presence alone does not establish type, owner, value correctness, or migration. Missing/default-omitted keys and dynamic expressions are unverified. Names may occur in unrelated nodes. The source snapshot can differ from the binaries used in the historical tests. Consult the original reports and saves for the test scope and full field review.','', '[Static registry and source hashes](692a-ScribeRegistry.md) | [Stage 2 report](../stage2-legacy-save-1219/LegacySaveMigrationReport.md) | [Stage 5 report](../stage5-scenarios-1219/EightScenariosReport.md)','','Stage 2 covers missing keys within schema 9, not migration from every schema. Stage 5 uses historical scenario evidence; no game was launched by this audit.','','## Evidence files','','| Evidence | Lines | SHA-256 |','|---|---:|---|'];
for(let e of evidence)text.push(`| [${e.label}](../${e.rel.slice(5)}) | ${e.lines} | ${e.hash} |`);
text.push('','## Static calls and evidence presence','','Columns are Original / Loaded / Migrated / Rechecked (out of 2 each), and Day15 / Loaded (out of 9 each). Counts do not prove round-trip equality.','','| Source and type | Line | API | Field | Key expression | Defaults or modes | Stage 2 | Stage 5 |','|---|---:|---|---|---|---|---|---|');
function esc(s){return s.replace(/\|/g,'\\|').replace(/`/g,"'")}
for(let r of rows){let literal=/^"([^"\\]+)"$/.exec(r.key),key=literal&&literal[1];function count(suffix){return key?evidence.filter(e=>e.label.endsWith(' '+suffix)&&e.keys.has(key)).length:'?'}let a=['Original','Loaded','Migrated','Rechecked'].map(x=>key?evidence.filter(e=>e.label.startsWith('p')&&e.label.endsWith(' '+x)&&e.keys.has(key)).length:'?').join('/');let b=['Day15','Loaded'].map(x=>key?evidence.filter(e=>e.label.startsWith('s')&&e.label.endsWith(' '+x)&&e.keys.has(key)).length:'?').join('/');text.push(`| ${esc(r.group)} | ${r.line} | ${esc(r.api)} | ${esc(r.field)} | ${esc(r.key)} | ${esc(r.def)} | ${a} | ${b} |`)}
fs.writeFileSync(out,text.join('\n')+'\n','utf8');console.log(`AUDIT_PASS calls=${rows.length} evidence=${evidence.length} nonempty_diffs=${diff.filter(x=>x.lines).length}`);
'@
$js | & $node - $Root $registry $out
if ($LASTEXITCODE -ne 0) { throw "Audit failed: $LASTEXITCODE" }
