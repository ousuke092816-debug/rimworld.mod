import argparse, copy, json
from pathlib import Path
import unittest
from assist_queue import validate, materialize, new_dir, new_json, pin, run_queue, text_new

OUT=None
class AssistTests(unittest.TestCase):
    def setUp(self):
        self.jobs={
         'organize':dict(kind='organize',spec=dict(ids=['one','two'])),
         'translate':dict(kind='translate',spec=dict(entries=[dict(id='key',key='KEY',english='{0} food 2',japanese='{0} 食料 2')])),
         'xml':dict(kind='xml',spec=dict(templateXml='<ThingDef ParentName="Base"><defName>Old</defName><label>old</label><statBases><Mass>2</Mass></statBases></ThingDef>',defName='INH_Candidate_Test')),
         'testcases':dict(kind='testcases',spec=dict(refs=['CONTRACT'],topic='replay')),
         'code':dict(kind='code',spec=dict(symbol='ShowLine',sourceRef='CODE')),
         'har':dict(kind='har',spec=dict(culture='forge',assets=[dict(id='M3',role='approved_concept_reference_only')],gaps=[dict(id='sprite-pending')]))}
        self.good={
         'organize':dict(reviewedIds=['one','two'],issues=[]),
         'translate':dict(entries=[dict(id='key',textJa='{0} 食料 2',note='変更なし')]),
         'xml':dict(labelEn='Plain tool',descriptionEn='A plain exterior.',labelJa='簡素な道具',descriptionJa='簡素な外見。'),
         'testcases':dict(topic='replay',cases=[dict(id='TC'+str(i),precondition='入力がある',action='確認する',expected='契約に一致',sourceRef='CONTRACT',needsClarification=False) for i in range(1,4)]),
         'code':dict(symbol='ShowLine',changeNeeded=False,reason='No concrete defect found in the supplied method.',sourceRef='CODE',replacement=None),
         'har':dict(culture='forge',assets=[dict(id='M3',role='approved_concept_reference_only',note='参照画のみ')],gaps=[dict(id='sprite-pending',note='描画未確認')])}
    def test_different_tiers_not_contradiction(self):
        r=copy.deepcopy(self.good['organize']);r['issues']=[dict(kind='contradiction',sourceIds=['one','two'],detail='different tiers',suggestion='merge')];self.refuse('organize',r)
    def test_scope_instead_of_behavior_rejected(self):
        r=copy.deepcopy(self.good['testcases']);r['cases'][0]['expected']='製品統合は未完';self.refuse('testcases',r)
    def test_har_instruction_instead_of_gap_rejected(self):
        r=copy.deepcopy(self.good['har']);r['gaps']=['画像を判定しない'];self.refuse('har',r)
    def test_xml_social_claim_rejected(self):
        r=copy.deepcopy(self.good['xml']);r['descriptionJa']='社会の価値観を反映';self.refuse('xml',r)
    def refuse(self,kind,value):
        with self.assertRaises((ValueError,KeyError,TypeError)):validate(self.jobs[kind],value)
    def test_six_valid_contracts(self):
        for kind in self.jobs:validate(self.jobs[kind],self.good[kind])
    def test_missing_review_id(self):
        r=copy.deepcopy(self.good['organize']);r['reviewedIds']=['one'];self.refuse('organize',r)
    def test_duplicate_review_id(self):
        r=copy.deepcopy(self.good['organize']);r['reviewedIds']=['one','one'];self.refuse('organize',r)
    def test_unknown_issue_source(self):
        r=copy.deepcopy(self.good['organize']);r['issues']=[dict(kind='incomplete',sourceIds=['made-up'],detail='detail',suggestion='fix')];self.refuse('organize',r)
    def test_extra_success_claim(self):
        for kind,r in self.good.items():
            v=copy.deepcopy(r);v['NativeVerified']=True;self.refuse(kind,v)
    def test_missing_placeholder(self):
        r=copy.deepcopy(self.good['translate']);r['entries'][0]['textJa']='食料 2';self.refuse('translate',r)
    def test_changed_number(self):
        r=copy.deepcopy(self.good['translate']);r['entries'][0]['textJa']='{0} 食料 3';self.refuse('translate',r)
    def test_unknown_translation_key(self):
        r=copy.deepcopy(self.good['translate']);r['entries'][0]['id']='new';self.refuse('translate',r)
    def test_xml_no_added_numbers(self):
        r=copy.deepcopy(self.good['xml']);r['descriptionJa']='効果が2倍';self.refuse('xml',r)
    def test_xml_no_raw_tags(self):
        r=copy.deepcopy(self.good['xml']);r['labelJa']='<bad>';self.refuse('xml',r)
    def test_unknown_test_contract(self):
        r=copy.deepcopy(self.good['testcases']);r['cases'][0]['sourceRef']='unknown';self.refuse('testcases',r)
    def test_missing_test_case(self):
        r=copy.deepcopy(self.good['testcases']);r['cases'].pop();self.refuse('testcases',r)
    def test_wrong_code_symbol(self):
        r=copy.deepcopy(self.good['code']);r['symbol']='RunAnything';self.refuse('code',r)
    def test_code_bool_not_string(self):
        r=copy.deepcopy(self.good['code']);r['changeNeeded']='false';self.refuse('code',r)
    def test_nochange_cannot_carry_code(self):
        r=copy.deepcopy(self.good['code']);r['replacement']='public void Other(){}';self.refuse('code',r)
    def test_wrong_culture(self):
        r=copy.deepcopy(self.good['har']);r['culture']='new';self.refuse('har',r)
    def test_fake_art_ready_claim(self):
        r=copy.deepcopy(self.good['har']);r['assets'][0]['role']='rendered_and_verified';self.refuse('har',r)
    def test_unknown_asset(self):
        r=copy.deepcopy(self.good['har']);r['assets'][0]['id']='fake';self.refuse('har',r)
    def test_materialized_xml_preserves_mechanics(self):
        out=new_dir(OUT/'xml-materialize');files=materialize(self.jobs['xml'],self.good['xml'],out,None,None)
        text=(out/'Candidate.xml').read_text(encoding='utf-8')
        self.assertIn('<Mass>2</Mass>',text);self.assertIn('ParentName="Base"',text);self.assertIn('INH_Candidate_Test',text)
        self.assertEqual(len(files),3)
    def test_generated_xml_no_overwrite(self):
        out=new_dir(OUT/'no-overwrite');materialize(self.jobs['xml'],self.good['xml'],out,None,None)
        with self.assertRaises(FileExistsError):materialize(self.jobs['xml'],self.good['xml'],out,None,None)
    def test_translation_overlay_only(self):
        out=new_dir(OUT/'translation');materialize(self.jobs['translate'],self.good['translate'],out,None,None)
        self.assertIn('<KEY>{0} 食料 2</KEY>',(out/'Japanese-Proposal.xml').read_text(encoding='utf-8'))
    def isolated_queue(self,name):
        helper=new_dir(OUT/name/'helper');worker=helper/'worker'
        folder=new_dir(worker/'queues/q');packet=folder/'Packet.txt';text_new(packet,'{}')
        queue=folder/'Queue.json';new_json(queue,dict(format='local-assist-v2',autoIntegrate=False,maxAttempts=2,consecutiveHoldsLimit=5,pins=[],
             jobs=[dict(id='organize-001',kind='organize',packet=pin(packet),spec=dict(ids=['one']),task='not called')]))
        return helper,queue,worker/'runs/r'
    def test_stop_before_generation(self):
        helper,q,run=self.isolated_queue('stop')
        text_new(helper/'worker/STOP','requested')
        r=run_queue(helper,q,run,'NOT-A-REAL-EXECUTABLE')
        self.assertEqual(r['status'],'stopped');self.assertEqual(r['completed'],0)
    def test_resume_verifies_completed_artifacts(self):
        helper,q,run=self.isolated_queue('resume');home=new_dir(run/'jobs/organize-001')
        output=home/'Proposal.json';new_json(output,dict(reviewedIds=['one'],issues=[]))
        new_json(home/'JobResult.json',dict(status='candidate_checks_passed',jobId='organize-001',queue=pin(q),files=[pin(output)]))
        r=run_queue(helper,q,run,'NOT-A-REAL-EXECUTABLE')
        self.assertEqual(r['status'],'queue_done');self.assertEqual(r['completed'],1)
    def test_resume_refuses_modified_artifact(self):
        helper,q,run=self.isolated_queue('mutated');home=new_dir(run/'jobs/organize-001')
        output=home/'Proposal.json';new_json(output,dict(reviewedIds=['one'],issues=[]))
        new_json(home/'JobResult.json',dict(status='candidate_checks_passed',jobId='organize-001',queue=pin(q),files=[pin(output)]))
        output.write_text('{}',encoding='utf-8')
        with self.assertRaises(ValueError):run_queue(helper,q,run,'NOT-A-REAL-EXECUTABLE')
    def test_queue_path_escape_refused(self):
        helper,q,run=self.isolated_queue('escape')
        with self.assertRaises(ValueError):run_queue(helper,q,OUT/'outside-run','NOT-A-REAL-EXECUTABLE')

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--output',required=True);args=parser.parse_args()
    OUT=new_dir(args.output)
    with (OUT/'Tests.log').open('x',encoding='utf-8') as log:result=unittest.TextTestRunner(stream=log,verbosity=2).run(unittest.defaultTestLoader.loadTestsFromTestCase(AssistTests))
    report=dict(tests=result.testsRun,errors=len(result.errors),failures=len(result.failures),successful=result.wasSuccessful(),nativeVerified=False)
    new_json(OUT/'Result.json',report);print(json.dumps(report));raise SystemExit(0 if result.wasSuccessful() else 1)
