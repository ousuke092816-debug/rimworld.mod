"""Six bounded local-assistant queues. Drafts only; no product integration or native launch."""
from __future__ import annotations
import argparse
from collections import Counter, defaultdict
import copy
import datetime as dt
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import uuid
import xml.etree.ElementTree as ET

PROJECT = Path(__file__).resolve().parents[2]
WORKSPACE = PROJECT.parents[1]
sys.path.insert(0, str(PROJECT/'Tools/Workflow'))
from rim_workflow import need, safe, pin, same, load, new_json, new_dir, copy_input, utc

KINDS = ('organize','translate','xml','testcases','code','har')

def text_new(path, value):
    path = safe(path)
    path.parent.mkdir(parents=True,exist_ok=True)
    with path.open('x',encoding='utf-8',newline='\n') as f: f.write(value)

def old_pin(p):
    return dict(path=p['Path'],bytes=p['Bytes'],sha256=p['SHA256'])

def xml_root(path):
    raw = safe(path).read_bytes()
    need(b'<!DOCTYPE' not in raw.upper() and b'<!ENTITY' not in raw.upper(),'DTD/entity refused')
    return ET.fromstring(raw)

def pack(rows, limit=3900):
    batch=[]
    for row in rows:
        need(len(json.dumps(row,ensure_ascii=False))<=limit,'Single packet item exceeds bounded budget')
        if batch and len(json.dumps(batch+[row],ensure_ascii=False))>limit:
            yield batch;batch=[]
        batch.append(row)
    if batch: yield batch

TASKS={
 'organize': '既存の未採用草案だけを点検。JSON keysはreviewedIds,issues。reviewedIdsは全入力jobIdを各1回。issuesは配列で各要素keysはkind,sourceIds,detail,suggestion。kindはduplicate/contradiction/incomplete。sourceIdsは根拠となる入力jobIdのみ。contradictionは同じ一草案内部の明白な不一致だけでsourceIdsは1件。異なる建築の用途/段階/研究条件の違いは矛盾ではない。duplicateは最低2草案必要。問題を見つける義務はなくissues空配列を推奨。固定効果・国家・数値を変更せず、草案を確定仕様と扱わない。',
 'translate': '既存UIの日本語を必要な箇所だけ改善。JSON keysはentries。entries全件についてkeysはid,textJa,note。idは入力と同じ。良い既存訳はそのまま。英語と現在訳の制約を守り、動作を追加しない。置換記号{0}等・数値・装飾タグを完全保持。日本語で短く自然に。',
 'xml': 'XMLの外見説明用の未採用文案。JSON keysはlabelEn,descriptionEn,labelJa,descriptionJaだけ。文字列。既存テンプレートの機能・値はホストがそのまま複製するので、説明は物体の材質・形・色だけ。社会/歴史/文化の価値観は記述しない。能力、数値、DLC効果、実装済み宣言を追加しない。各label70字以内、description300字以内。XMLそのものやタグは出さない。',
 'testcases': '契約資料から指定topicだけの未実行試験ケースを3件作る。JSON keysはtopic,cases。topicは入力どおり。各要素keysはid,precondition,action,expected,sourceRef,needsClarification。idはTC1,TC2,TC3。sourceRefは提供されたref。needsClarificationはbool。比較すべき台帳・保存データや拒否条件をexpectedに書く。実装/契約が足りなければneedsClarification=trueで不足を明示。完成率や未完一覧の維持は試験結果ではない。対象外のUI/互換/製品統合を試すケースを作らない。不明なAPI名や観測済み結果を作らず、コマンドを出さない。',
 'code': '指定された一関数だけの限定修正案。JSON keysはsymbol,changeNeeded,reason,sourceRef,replacement。symbol/sourceRefは入力どおり。具体的な不具合がなければchangeNeeded=false,replacement=null。変更が必要な場合だけtrueと完全な一メソッド文字列。元のシグネチャと安全ガードを維持し、他の関数・型・using・属性を足さない。これはコード提案で、製品へ適用しない。',
 'har': '画像を見ずに素材台帳を整理。JSON keysはculture,assets,gaps。cultureは入力と同じ。assetsは全入力assetsを各1回、各要素keysはid,role,note。id/roleは入力値どおり。gapsは入力gapFactsの全idを各1回、各要素keysはid,note。noteはその不足事実を日本語で説明し、作業指示を反復しない。コンセプト画像をHARスプライトと扱わず、存在しないファイルや完成宣言を作らない。'
}

def make_queue(helper):
    helper=safe(helper);worker=helper/'worker'
    old=load(worker/'CurrentPlan.json')
    need(old['Kind']=='bulk-content-v1','Use the preserved completed content plan as source')
    same(old_pin(old['Queue'])); source_queue=load(old['Queue']['Path'])
    directory=new_dir(worker/'queues'/('assist-'+dt.datetime.now().strftime('%Y%m%d-%H%M%S')+'-'+uuid.uuid4().hex[:6]))
    sources=new_dir(directory/'Sources'); packets=new_dir(directory/'Packets')
    provenance=[];pins=[];jobs=[]
    def snapshot(path):
        original=pin(path);target=sources/(str(len(provenance)).zfill(4)+'-'+Path(path).name)
        copy_input(path,target);cp=pin(target);pins.append(cp)
        provenance.append(dict(original=original,snapshot=cp));return target
    snapshot(worker/'CurrentPlan.json');snapshot(old['Queue']['Path'])
    q_jobs={j['Id']:j for j in source_queue['Jobs']}
    cards=[]
    for path in sorted((Path(old['RunDirectory'])/'jobs').glob('*/JobResult.json')):
        record=load(path)
        if record['Status']!='draft_checks_passed':continue
        need(record['JobId'] in q_jobs,'Unknown legacy candidate ID')
        for f in record['Files']: same(old_pin(f))
        same(old_pin(record['Response']))
        snapshot(path);response=snapshot(record['Response']['Path']);candidate=load(response)
        need(isinstance(candidate,dict),'Legacy response must be JSON')
        j=q_jobs[record['JobId']]
        row=dict(jobId=j['Id'],category=j.get('Category'),culture=j.get('Culture'),copy=candidate,
                 fixedRules={k:j[k] for k in ('Kind','Parent','Stat','Factor','Met','MechanicsJa') if k in j})
        cards.append(row)
    need(len(cards)==151,'Legacy passed count changed; inspect before creating new assignments')
    def add(kind, data, **spec):
        index=sum(j['kind']==kind for j in jobs)+1
        identity=kind+'-'+str(index).zfill(3)
        body=json.dumps(data,ensure_ascii=False,indent=1)
        need(len(body)<=4900,'Packet too large for bounded fallback: '+identity)
        file=packets/(identity+'.txt');text_new(file,body)
        jobs.append(dict(id=identity,kind=kind,packet=pin(file),task=TASKS[kind],spec=spec))
    groups=defaultdict(list)
    for card in cards:groups[(card['category'],card['culture'])].append(card)
    for key,rows in sorted(groups.items(),key=lambda x:str(x[0])):
        for group in pack(rows):add('organize',dict(status='UNADOPTED_CANDIDATES',items=group),ids=[x['jobId'] for x in group])
    # A small cross-culture sample makes cross-group naming/role duplication visible too.
    summaries=[dict(jobId=c['jobId'],category=c['category'],culture=c['culture'],labelEn=c['copy'].get('labelEn'),labelJa=c['copy'].get('labelJa')) for c in cards]
    for group in pack(summaries):add('organize',dict(status='CROSS_GROUP_LABEL_INDEX_ONLY',items=group),ids=[x['jobId'] for x in group])
    # Existing translation keys only; the output is a proposal overlay, never an overwrite.
    language_keys=set()
    for en_path in sorted((PROJECT/'Mods').glob('*/Languages/English/Keyed/*.xml')):
        en_copy=snapshot(en_path);en=xml_root(en_copy)
        ja_path=Path(str(en_path).replace('/English/','/Japanese/').replace('\\English\\','\\Japanese\\'))
        ja_copy=snapshot(ja_path) if ja_path.exists() else None
        ja={n.tag:n.text or '' for n in xml_root(ja_copy)} if ja_copy else {}
        rows=[]
        for node in en:
            key=(en_path.parents[3].name,node.tag)
            need(key not in language_keys,'Duplicate original translation key')
            language_keys.add(key)
            rows.append(dict(id=en_path.parents[3].name+':'+node.tag,key=node.tag,english=node.text or '',japanese=ja.get(node.tag)))
        for group in pack(rows,3500):add('translate',dict(entries=group),entries=group)
    baseline=WORKSPACE/'work/rimworld17-core10-save-probe-stage-v4/Runs/base-only/Run-001/Runtime'
    need((baseline/'Version.txt').read_text(encoding='utf-8-sig').strip()=='1.7.4982 rev1280','Fixed baseline version differs')
    need(pin(baseline/'Assembly-CSharp.dll')['sha256']=='69CF35594DCC55D1D77CAE482887E880EC2D7C043E139D54D5C59B2DD2B940D4','Fixed game assembly differs')
    snapshot(baseline/'Version.txt')
    cultures=[('starmound','星墓','M1'),('irontree','鉄樹','M2'),('forge','炉','M3'),('whitecrown','白冠','M4'),('tidering','潮環','M5'),('skymarker','空標','M6')]
    templates=[('weapon','ThingDefs_Misc/Weapons/MeleeNeolithic.xml','ThingDef','MeleeWeapon_Club'),
               ('research','ResearchProjectDefs/ResearchProjects_1.xml','ResearchProjectDef','Smithing'),
               ('recipe','RecipeDefs/Recipes_Butchery.xml','RecipeDef','ButcherCorpseFlesh')]
    for kind,relative,tag,name in templates:
        src=snapshot(baseline/'Data/Core/Defs'/relative)
        elements=[e for e in xml_root(src) if e.tag==tag and e.findtext('defName')==name]
        need(len(elements)==1,'Template identity mismatch: '+name)
        template=ET.tostring(elements[0],encoding='unicode')
        for culture,label,code in cultures:
            identity='INH_Candidate_'+culture+'_'+kind
            add('xml',dict(culture=label,templateDef=name,existingDescription=elements[0].findtext('description',''),
                           rule='Mechanics remain exactly the vanilla template. New names/appearance text only; not a completed culture item.'),
                templateXml=template,defName=identity,tag=tag,source=pin(src))
    contract=WORKSPACE/'work/rimworld17-four-dlc-prepared-cold-stage/NextSession.md'
    contract_copy=snapshot(contract)
    text=contract_copy.read_text(encoding='utf-8-sig')
    need(len(text)<4500,'Cold contract unexpectedly grew; select explicit excerpts')
    for theme in ('既存原因replay','競合操作拒否','保存データ欠損','新fixture生成の禁止','全PawnとCaravanの厳密照合','旧observerの保存型保持'):
        add('testcases',dict(topic=theme,ref='CONTRACT',contract=text),refs=['CONTRACT'],topic=theme)
    code_source=snapshot(PROJECT/'Tools/LogIndex/TokenLogIndex.cs')
    source=code_source.read_text(encoding='utf-8-sig')
    for symbol in ('Verify','Restore','ShowLine'):
        pattern=r'(?ms)^        public static [^\n]+\b'+symbol+r'\([^\n]*\)\r?\n.*?^        }\r?$'
        found=list(re.finditer(pattern,source));need(len(found)==1,'Code method boundary mismatch')
        m=found[0]
        add('code',dict(symbol=symbol,sourceRef='CODE',method=m.group(),context='Existing private Load verifies hashes and reconstructs exact bytes. New writes reject existing files. Preserve these guards.'),
            symbol=symbol,sourceRef='CODE',original=pin(code_source),start=m.start(),end=m.end(),method=m.group())
    art=PROJECT/'Art/Concepts/Species-v10-stronger'
    art_manifest=snapshot(art/'ImageManifest.json')
    har_doc=snapshot(PROJECT/'Docs/HARIntegrationPlan.md')
    for culture,label,code in cultures:
        files=sorted(art.glob(code+'-*.png'));need(files,'Approved culture reference missing')
        assets=[dict(id=code+'-reference-'+str(i+1),role='approved_concept_reference_only',path=str(f.relative_to(PROJECT)),sha256=pin(f)['sha256']) for i,f in enumerate(files)]
        gaps=[dict(id='species-module-not-present',fact='製品ModsにはCore/World/Colonyのみで、この文化の種族パックはまだない。'),
              dict(id='concept-not-runtime-sprites',fact='登録ファイルは男女のコンセプト参照画であり、方向別の実行時スプライトではない。'),
              dict(id='rendering-17-unverified',fact='HAR計画に古い1.6記述があり、この文化の1.7描画は未検証。')]
        add('har',dict(culture=culture,label=label,assets=assets,gapFacts=gaps),culture=culture,assets=assets,gaps=gaps)
    # Cover every kind at the start, so a six-job pilot exercises every output contract.
    first=[next(j for j in jobs if j['kind']==kind) for kind in KINDS]
    ordered=first+[j for j in jobs if j not in first]
    for file in ('LocalModels.ps1','InputLimits.json','ModelRuntime.json','ModelPolicy.json','Start-RimLocal.ps1','Invoke-RimLocal.ps1'):
        pins.append(pin(helper/file))
    for file in ('Invoke-AssistPacket.ps1','Run-AssistWorker.ps1','Compile-AssistCandidate.ps1'):
        pins.append(pin(worker/file))
    pins.extend([pin(__file__),pin(PROJECT/'Tools/Workflow/rim_workflow.py')])
    new_json(directory/'Provenance.json',provenance)
    new_json(directory/'SourceIndex.json',dict(legacyPassed=151,cards=cards,translationKeys=len(language_keys)))
    pins.extend([pin(directory/'Provenance.json'),pin(directory/'SourceIndex.json')])
    queue=dict(format='local-assist-v2',baseline='1.7.4982 rev1280',createdUtc=utc(),pins=pins,jobs=ordered,
               sourceCards=151,maxAttempts=2,consecutiveHoldsLimit=5,nativeVerified=False,autoIntegrate=False)
    new_json(directory/'Queue.json',queue)
    text_new(directory/'Worklist.md','# Additional local assignments\n\nDrafts only.\n\n'+'\n'.join(j['id']+' / '+j['kind'] for j in ordered))
    return dict(queue=pin(directory/'Queue.json'),jobs=len(ordered),counts=dict(Counter(j['kind'] for j in ordered)))

def exact_keys(obj,keys):
    need(isinstance(obj,dict) and set(obj)==set(keys),'Unexpected/missing JSON fields')

def sentence(value, maximum=1000):
    need(isinstance(value,str) and 0<len(value)<=maximum and '\x00' not in value,'Invalid text value')

def validate(job, response):
    spec=job['spec'];kind=job['kind']
    if kind=='organize':
        exact_keys(response,('reviewedIds','issues'))
        need(isinstance(response['reviewedIds'],list) and Counter(response['reviewedIds'])==Counter(spec['ids']),'Incomplete/duplicate reviewed IDs')
        need(isinstance(response['issues'],list) and len(response['issues'])<=20,'Invalid issues')
        for row in response['issues']:
            exact_keys(row,('kind','sourceIds','detail','suggestion'))
            need(row['kind'] in ('duplicate','contradiction','incomplete'),'Invalid issue kind')
            need(isinstance(row['sourceIds'],list) and row['sourceIds'] and set(row['sourceIds'])<=set(spec['ids']),'Unknown source citation')
            if row['kind']=='contradiction':need(len(set(row['sourceIds']))==1,'Different designs/tiers are not an internal contradiction')
            if row['kind']=='duplicate':need(len(set(row['sourceIds']))>=2,'A duplicate requires multiple designs')
            sentence(row['detail']);sentence(row['suggestion'])
    elif kind=='translate':
        exact_keys(response,('entries',));need(isinstance(response['entries'],list),'Entries must be array')
        need(Counter(x['id'] for x in response['entries'])==Counter(x['id'] for x in spec['entries']),'Translation IDs differ')
        by_id={x['id']:x for x in spec['entries']}
        for row in response['entries']:
            exact_keys(row,('id','textJa','note'));sentence(row['textJa'],2000);sentence(row['note'],400)
            original=by_id[row['id']];source=original['japanese'] if original['japanese'] is not None else original['english']
            for regex in (r'\{[^{}]+\}',r'\d+(?:[.,]\d+)*',r'<[^>]+>'):
                need(re.findall(regex,row['textJa'])==re.findall(regex,source),'Placeholder/number/tag changed')
    elif kind=='xml':
        exact_keys(response,('labelEn','descriptionEn','labelJa','descriptionJa'))
        for key,value in response.items():
            sentence(value,70 if key.startswith('label') else 300)
            need(not re.search(r'[<>0-9]',value),'XML text must not add tags or numbers')
            if key.startswith('description'):need(not re.search(r'\bsociety\b|\bcivilization\b|社会|価値観|歴史',value,re.I),'Appearance text added unsupported social/history claims')
    elif kind=='testcases':
        exact_keys(response,('topic','cases'));need(response['topic']==spec['topic'],'Wrong test topic');need(isinstance(response['cases'],list),'Cases must be array')
        need(Counter(x['id'] for x in response['cases'])==Counter(('TC1','TC2','TC3')),'Exactly TC1/TC2/TC3 required')
        for row in response['cases']:
            exact_keys(row,('id','precondition','action','expected','sourceRef','needsClarification'))
            need(row['sourceRef'] in spec['refs'],'Unknown contract citation')
            need(type(row['needsClarification']) is bool,'Clarification flag must be boolean')
            need(not re.search(r'完成率|約20|約60|通常UI|HAR描画|DLC個別進行|製品統合|旧1\.6',row['action']+row['expected']),'Case replaced concrete behavior with scope/progress claims')
            for key in ('precondition','action','expected'):sentence(row[key],600)
    elif kind=='code':
        exact_keys(response,('symbol','changeNeeded','reason','sourceRef','replacement'))
        need(response['symbol']==spec['symbol'] and response['sourceRef']==spec['sourceRef'],'Wrong code target/citation')
        need(type(response['changeNeeded']) is bool,'changeNeeded must be bool');sentence(response['reason'],800)
        if response['changeNeeded']:sentence(response['replacement'],14000)
        else:need(response['replacement'] is None,'No-change must have null replacement')
    elif kind=='har':
        exact_keys(response,('culture','assets','gaps'));need(response['culture']==spec['culture'],'Wrong culture')
        need(isinstance(response['assets'],list) and Counter(x['id'] for x in response['assets'])==Counter(x['id'] for x in spec['assets']),'Asset IDs differ')
        known={x['id']:x for x in spec['assets']}
        for row in response['assets']:
            exact_keys(row,('id','role','note'));need(row['role']==known[row['id']]['role'],'Asset role escalated');sentence(row['note'],500)
        need(isinstance(response['gaps'],list) and Counter(x['id'] for x in response['gaps'])==Counter(x['id'] for x in spec['gaps']),'Missing/unknown material gap')
        for gap in response['gaps']:
            exact_keys(gap,('id','note'));sentence(gap['note'],500)
    else:raise ValueError('Unknown job kind')

def materialize(job, response, out, worker, pwsh):
    validate(job,response);new_json(out/'Proposal.json',response)
    spec=job['spec'];files=[pin(out/'Proposal.json')]
    if job['kind']=='xml':
        original=ET.fromstring(spec['templateXml']);candidate=copy.deepcopy(original)
        candidate.find('defName').text=spec['defName']
        for field,key in (('label','labelEn'),('description','descriptionEn')):
            child=candidate.find(field)
            if child is None:child=ET.SubElement(candidate,field)
            child.text=response[key]
        a,b=copy.deepcopy(original),copy.deepcopy(candidate)
        for tree in (a,b):
            for field in ('defName','label','description'):
                child=tree.find(field)
                if child is not None:tree.remove(child)
        need(ET.tostring(a)==ET.tostring(b),'XML mechanics/reference fields changed')
        defs=ET.Element('Defs');defs.append(candidate)
        text_new(out/'Candidate.xml',ET.tostring(defs,encoding='unicode'))
        language=ET.Element('LanguageData')
        for suffix,key in (('label','labelJa'),('description','descriptionJa')):ET.SubElement(language,spec['defName']+'.'+suffix).text=response[key]
        text_new(out/'Japanese.xml',ET.tostring(language,encoding='unicode'))
        files.extend([pin(out/'Candidate.xml'),pin(out/'Japanese.xml')])
    elif job['kind']=='translate':
        language=ET.Element('LanguageData');original={x['id']:x for x in spec['entries']}
        for row in response['entries']:ET.SubElement(language,original[row['id']]['key']).text=row['textJa']
        text_new(out/'Japanese-Proposal.xml',ET.tostring(language,encoding='unicode'));files.append(pin(out/'Japanese-Proposal.xml'))
    elif job['kind']=='code':
        same(spec['original']);source=Path(spec['original']['path']).read_text(encoding='utf-8-sig')
        need(source[spec['start']:spec['end']]==spec['method'],'Code source span changed')
        replacement=response['replacement'] if response['changeNeeded'] else spec['method']
        text_new(out/'Replacement.cs',replacement)
        text_new(out/'Candidate.cs',source[:spec['start']]+replacement+source[spec['end']:])
        args=[pwsh,'-NoProfile','-NonInteractive','-File',str(worker/'Compile-AssistCandidate.ps1'),
              '-OriginalPath',spec['original']['path'],'-SourcePath',str(out/'Candidate.cs'),
              '-ReplacementPath',str(out/'Replacement.cs'),'-Symbol',spec['symbol'],'-OutputPath',str(out/'Candidate.dll')]
        with (out/'Compile.log').open('xb') as log:result=subprocess.run(args,stdout=log,stderr=subprocess.STDOUT,timeout=120)
        need(result.returncode==0,'Proposed method did not pass syntax/signature/compile-only checks')
        files.extend([pin(out/'Candidate.cs'),pin(out/'Candidate.dll'),pin(out/'Compile.log')])
    return files

def run_queue(helper, queue_path, run_dir, pwsh, max_jobs=0):
    helper=safe(helper);worker=helper/'worker';queue_path=safe(queue_path);run_dir=safe(run_dir)
    need(queue_path.is_relative_to(worker/'queues') and run_dir.is_relative_to(worker/'runs'),'Paths outside worker queues/runs')
    queue_pin=pin(queue_path);q=load(queue_path)
    need(q['format']=='local-assist-v2' and not q['autoIntegrate'] and q['maxAttempts']==2,'Unsupported queue')
    need(len({j['id'] for j in q['jobs']})==len(q['jobs']),'Duplicate job ID')
    for p in q['pins']:same(p)
    for j in q['jobs']:
        need(j['kind'] in KINDS and re.fullmatch(r'[a-z]+-\d{3}',j['id']),'Invalid job identity')
        same(j['packet'])
    run_dir.mkdir(parents=True,exist_ok=True)
    binding=run_dir/'QueueBinding.json'
    if binding.exists():need(load(binding)==queue_pin,'Run bound to a different queue')
    else:new_json(binding,queue_pin)
    invocation=new_dir(run_dir/'invocations'/uuid.uuid4().hex)
    status='failed';completed=held=processed=consecutive=0;model='saluki'
    try:
        for job in q['jobs']:
            same(queue_pin)
            for p in q['pins']:same(p)
            if (worker/'STOP').exists() or (run_dir/'STOP').exists():status='stopped';break
            home=run_dir/'jobs'/job['id'];record=home/'JobResult.json'
            if record.exists():
                old=load(record);need(old['jobId']==job['id'] and old['queue']==queue_pin,'Saved result identity mismatch')
                need(old['status'] in ('candidate_checks_passed','held_after_two_attempts'),'Unknown result status')
                for p in old.get('files',[]):same(p)
                if old['status']=='candidate_checks_passed':completed+=1
                else:held+=1
                continue
            if max_jobs and processed>=max_jobs:status='pilot_limit';break
            home.mkdir(parents=True,exist_ok=True);passed=False;attempts=[];processed+=1
            for attempt in (1,2):
                if (worker/'STOP').exists() or (run_dir/'STOP').exists():status='stopped';break
                path=home/('Attempt-'+str(attempt).zfill(3))
                if path.exists():
                    # Preserve interrupted attempts and count them; never rewrite or loop forever.
                    attempts.append(dict(attempt=attempt,status='retained_existing_attempt'));continue
                new_dir(path);same(job['packet'])
                if attempt==2:model='qwen'
                task_path=path/'Task.txt'
                text_new(task_path,job['task']+' 出力は未採用・未検証の候補。JSON以外を付けない。'+(' 前回の検査エラー: '+attempts[-1].get('error','')[:180] if attempts else ''))
                args=[pwsh,'-NoProfile','-NonInteractive','-File',str(worker/'Invoke-AssistPacket.ps1'),
                      '-PacketPath',job['packet']['path'],'-TaskPath',str(task_path),'-OutputDirectory',str(path),'-ModelKey',model]
                try:
                    with (path/'Invoke.log').open('xb') as log:response=subprocess.run(args,stdout=log,stderr=subprocess.STDOUT,timeout=720)
                    need(response.returncode==0,'Local generation wrapper failed; inspect Invoke.log')
                    generated=load(path/'Generation.json')
                    need(generated['truncated'] is False,'Local reference packet was truncated')
                    proposal=load(path/'Response.json')
                    files=materialize(job,proposal,path,worker,pwsh)
                    new_json(record,dict(status='candidate_checks_passed',jobId=job['id'],kind=job['kind'],queue=queue_pin,
                                         attempt=attempt,model=generated['model'],files=files,generation=pin(path/'Generation.json'),
                                         needsSolReview=True,nativeVerified=False,productIntegrated=False,utc=utc()))
                    completed+=1;consecutive=0;passed=True;break
                except Exception as exc:
                    failure=dict(attempt=attempt,status='not_accepted',error=str(exc),model=model,utc=utc())
                    new_json(path/'Failure.json',failure);attempts.append(failure)
            if status=='stopped':break
            if not passed:
                new_json(record,dict(status='held_after_two_attempts',jobId=job['id'],kind=job['kind'],queue=queue_pin,attempts=attempts,
                                     files=[],needsSolReview=True,nativeVerified=False,productIntegrated=False,utc=utc()))
                held+=1;consecutive+=1
                if consecutive>=q['consecutiveHoldsLimit']:status='consecutive_holds';break
        else:status='queue_done'
    finally:
        new_json(invocation/'Finished.json',dict(status=status,completed=completed,held=held,processed=processed,utc=utc(),nativeVerified=False))
    return dict(status=status,completed=completed,held=held,run=str(run_dir))

def main():
    parser=argparse.ArgumentParser(description=__doc__);sub=parser.add_subparsers(dest='command',required=True)
    b=sub.add_parser('build');b.add_argument('--helper',required=True)
    r=sub.add_parser('run');r.add_argument('--helper',required=True);r.add_argument('--queue',required=True);r.add_argument('--run',required=True);r.add_argument('--pwsh',required=True);r.add_argument('--max-jobs',type=int,default=0)
    args=parser.parse_args()
    result=make_queue(args.helper) if args.command=='build' else run_queue(args.helper,args.queue,args.run,args.pwsh,args.max_jobs)
    print(json.dumps(result,ensure_ascii=False))

if __name__=='__main__': main()
