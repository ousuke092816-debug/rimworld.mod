import argparse
import importlib.util
import json
from pathlib import Path
import shutil
import sys
import unittest

from rim_workflow import new_json, pin, preflight, usage_compare, usage_record, xml_diff

ROOT = None


class WorkflowTests(unittest.TestCase):
    def setUp(self):
        self.home = ROOT / self.id().split('.')[-1]
        self.home.mkdir()

    def xml(self, a, b):
        before, after = self.home / 'a.xml', self.home / 'b.xml'
        before.write_bytes(a)
        after.write_bytes(b)
        return xml_diff(before, after, self.home / 'diff')

    def test_equal_xml(self):
        r = self.xml(b'<save><id a="x">75</id></save>', b'<save><id a="x">75</id></save>')
        self.assertTrue(r['byte_identical'])
        self.assertEqual(r['differences'], 0)
        self.assertFalse(r['native_test_passed'])

    def test_changed_value_and_line(self):
        r = self.xml(b'<s>\n<p>75</p></s>', b'<s>\n<p>76</p></s>')
        self.assertGreater(r['differences'], 0)
        changes = [json.loads(l) for l in (self.home/'diff/Differences.jsonl').read_text().splitlines()]
        self.assertTrue(any(c['before'] and c['before']['line'] == 2 for c in changes))

    def test_added_element(self):
        self.assertGreater(self.xml(b'<s/>', b'<s><p/></s>')['differences'], 0)

    def test_removed_element(self):
        self.assertGreater(self.xml(b'<s><p/></s>', b'<s/>')['differences'], 0)

    def test_whitespace(self):
        self.assertGreater(self.xml(b'<s> </s>', b'<s>  </s>')['differences'], 0)

    def test_element_order(self):
        self.assertGreater(self.xml(b'<s><a/><b/></s>', b'<s><b/><a/></s>')['differences'], 0)

    def test_attribute_order(self):
        self.assertGreater(self.xml(b'<s a="1" b="2"/>', b'<s b="2" a="1"/>')['differences'], 0)

    def test_comment(self):
        self.assertGreater(self.xml(b'<s><!--x--></s>', b'<s><!--y--></s>')['differences'], 0)

    def test_processing_instruction(self):
        self.assertGreater(self.xml(b'<?hi a?><s/>', b'<?hi b?><s/>')['differences'], 0)

    def test_lexical_difference_not_byte_equality(self):
        r = self.xml(b'<s>&amp;</s>', b'<s><![CDATA[&]]></s>')
        self.assertEqual(r['status'], 'XML_EVENTS_EQUAL_BYTES_DIFFER')
        self.assertFalse(r['byte_identical'])

    def test_line_endings_not_byte_equality(self):
        r = self.xml(b'<s>\r\nx</s>', b'<s>\nx</s>')
        self.assertFalse(r['byte_identical'])

    def test_unicode(self):
        r = self.xml('<s>種族</s>'.encode(), '<s>文化</s>'.encode())
        self.assertGreater(r['differences'], 0)

    def test_namespaces(self):
        self.assertGreater(self.xml(b'<s xmlns="a"/>', b'<s xmlns="b"/>')['differences'], 0)

    def test_dtd_refused(self):
        r = self.xml(b'<!DOCTYPE s [<!ENTITY x "bad">]><s>&x;</s>', b'<s/>')
        self.assertEqual(r['status'], 'XML_DIFF_FAILED')
        self.assertFalse(r['formal_review_complete'])

    def test_malformed_refused(self):
        self.assertEqual(self.xml(b'<s>', b'<s/>')['status'], 'XML_DIFF_FAILED')

    def test_no_xml_overwrite(self):
        self.xml(b'<s/>', b'<s/>')
        with self.assertRaises(FileExistsError):
            xml_diff(self.home/'a.xml', self.home/'b.xml', self.home/'diff')

    def test_all_differences_retained(self):
        a = ('<s>'+''.join('<p>'+str(i)+'</p>' for i in range(30))+'</s>').encode()
        b = a.replace(b'<p>', b'<p x="new">')
        r = self.xml(a, b)
        self.assertGreater(r['differences'], 12)
        self.assertEqual(len(r['preview']), 12)
        self.assertEqual(len((self.home/'diff/Differences.jsonl').read_text().splitlines()), r['differences'])

    def manifest(self, **kwargs):
        source = self.home/'Input.txt'
        source.write_text('pinned original')
        spec = dict(version=1, stage='tool-selftest', inputs=[pin(source)], builds=[])
        spec.update(kwargs)
        path = self.home/'Manifest.json'
        new_json(path, spec)
        return path, source

    def test_preflight_copies_and_checks(self):
        manifest, source = self.manifest()
        r = preflight(manifest, self.home/'work/Run', self.home)
        self.assertEqual(r['status'], 'INPUTS_VERIFIED_BUILD_NOT_REQUESTED')
        self.assertEqual(Path(r['inputs'][0]['copy']).read_bytes(), source.read_bytes())
        self.assertFalse(r['native_test_passed'])

    def test_preflight_wrong_hash(self):
        manifest, source = self.manifest()
        source.write_text('changed')
        self.assertEqual(preflight(manifest, self.home/'work/Run', self.home)['status'], 'PREFLIGHT_FAILED')

    def test_preflight_duplicate_input(self):
        manifest, source = self.manifest()
        spec = json.loads(manifest.read_text())
        spec['inputs'].append(pin(source))
        manifest.write_text(json.dumps(spec))
        self.assertEqual(preflight(manifest, self.home/'work/Run', self.home)['status'], 'PREFLIGHT_FAILED')

    def test_preflight_output_guard(self):
        manifest, _ = self.manifest()
        with self.assertRaises(ValueError):
            preflight(manifest, self.home/'outside/Run', self.home)

    def test_preflight_no_overwrite(self):
        manifest, _ = self.manifest()
        preflight(manifest, self.home/'work/Run', self.home)
        with self.assertRaises(FileExistsError):
            preflight(manifest, self.home/'work/Run', self.home)

    def test_build_requires_optin(self):
        manifest, _ = self.manifest(allow_build=False)
        self.assertEqual(preflight(manifest, self.home/'work/Run', self.home, True)['status'], 'PREFLIGHT_FAILED')

    def test_unpinned_builder_refused(self):
        script = self.home/'build.ps1'
        script.write_text('throw "must not run"')
        manifest, _ = self.manifest(allow_build=True, builds=[dict(script=str(script))])
        self.assertEqual(preflight(manifest, self.home/'work/Run', self.home, True)['status'], 'PREFLIGHT_FAILED')

    def test_duplicate_json_refused(self):
        manifest = self.home/'bad.json'
        manifest.write_text('{"version":1,"version":1,"inputs":[]}')
        self.assertEqual(preflight(manifest, self.home/'work/Run', self.home)['status'], 'PREFLIGHT_FAILED')

    def usage(self, used=25, reset=100, **extra):
        raw = self.home/('Raw-'+str(len(list(self.home.glob('Raw*'))))+'.json')
        data = dict(rateLimits=dict(limitId='codex', primary=dict(usedPercent=used, windowDurationMins=300, resetsAt=reset)))
        data.update(extra)
        new_json(raw, data)
        usage_record(raw, self.home/'snapshots', 'test')
        return sorted((self.home/'snapshots').glob('*.json'), key=lambda x:x.stat().st_mtime_ns)[-1]

    def test_usage_legacy(self):
        p = self.usage()
        r = json.loads(p.read_text())
        self.assertEqual(r['windows'][0]['remaining_percent'], 75)
        self.assertIsNone(r['exact_token_usage'])

    def test_usage_zero_valid(self):
        p = self.usage(0)
        self.assertEqual(json.loads(p.read_text())['windows'][0]['remaining_percent'], 100)

    def test_usage_missing_not_zero(self):
        p = self.usage(None)
        self.assertIsNone(json.loads(p.read_text())['windows'][0]['remaining_percent'])

    def test_usage_invalid_refused(self):
        with self.assertRaises(ValueError):
            self.usage(101)

    def test_usage_no_rate_limits(self):
        p = self.home/'empty.json'
        new_json(p, {})
        self.assertEqual(usage_record(p,self.home/'snapshots','test')['windows'], [])

    def test_usage_tool_envelope(self):
        p = self.home/'raw.json'
        new_json(p, dict(content=[dict(type='text', text=json.dumps(dict(rateLimitsByLimitId=dict(codex=dict(primary=dict(usedPercent=3,windowDurationMins=300,resetsAt=10))))))]))
        self.assertEqual(usage_record(p,self.home/'snapshots','test')['windows'][0]['used_percent'],3)

    def test_usage_delta(self):
        a, b = self.usage(25), self.usage(27)
        r = usage_compare(a,b,self.home/'Compare.json')
        self.assertEqual(r['windows'][0]['observed_percentage_points'],2)
        self.assertIsNone(r['exact_credit_cost'])

    def test_usage_reset_not_delta(self):
        a, b = self.usage(25,100), self.usage(5,200)
        r = usage_compare(a,b,self.home/'Compare.json')
        self.assertIsNone(r['windows'][0]['observed_percentage_points'])
        self.assertEqual(r['windows'][0]['incomparable_reason'],'reset_or_window_changed')

    def test_usage_decrease_not_credit(self):
        a, b = self.usage(25), self.usage(5)
        self.assertIsNone(usage_compare(a,b,self.home/'Compare.json')['windows'][0]['observed_percentage_points'])

    def test_usage_unknown_delta(self):
        a, b = self.usage(None), self.usage(5)
        self.assertEqual(usage_compare(a,b,self.home/'Compare.json')['windows'][0]['incomparable_reason'],'measurement_unavailable')

    def test_usage_missing_window(self):
        a = self.usage()
        b = self.home/'NoWindows.json'
        new_json(b,dict(windows=[]))
        self.assertEqual(usage_compare(a,b,self.home/'Compare.json')['windows'][0]['incomparable_reason'],'window_missing')

    def test_usage_comparison_no_overwrite(self):
        a,b = self.usage(),self.usage()
        usage_compare(a,b,self.home/'Compare.json')
        with self.assertRaises(FileExistsError):
            usage_compare(a,b,self.home/'Compare.json')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--output', required=True)
    args = parser.parse_args()
    ROOT = Path(args.output).absolute()
    ROOT.mkdir(parents=True, exist_ok=False)
    suite = unittest.defaultTestLoader.loadTestsFromTestCase(WorkflowTests)
    with (ROOT/'Tests.log').open('x',encoding='utf-8') as log:
        r = unittest.TextTestRunner(stream=log,verbosity=2).run(suite)
    report = dict(status='TOOL_SELFTESTS_ONLY', tests=r.testsRun, failures=len(r.failures), errors=len(r.errors),
                  successful=r.wasSuccessful(), native_test_passed=False)
    new_json(ROOT/'Result.json',report)
    print(json.dumps(report))
    sys.exit(0 if r.wasSuccessful() else 1)
