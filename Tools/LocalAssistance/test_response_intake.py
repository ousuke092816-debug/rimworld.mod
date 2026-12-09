"""Boundary tests for transport normalization, not a claim of semantic correctness."""
import argparse
import json
from pathlib import Path
import unittest
from response_intake import IntakeError, assess, parse_response

def parse(raw, **options):
    return parse_response(raw, finish_reason=options.get('finish_reason', 'stop'),
                          reference_truncated=options.get('reference_truncated', False))

class TransportTests(unittest.TestCase):
    def test_plain_preserved(self):
        raw = b' {"x": 1}\r\n'
        value, meta = parse(raw)
        self.assertEqual(value, {'x': 1})
        self.assertEqual(meta['rawBytes'], len(raw))
        self.assertEqual(meta['transport'], 'plain_json')
        self.assertFalse(meta['semanticRepair'])

    def test_outer_fence_only(self):
        for raw in [b'```json\n{"x":1}\n```', b'```\r\n{"x":1}\r\n```']:
            with self.subTest(raw=raw):
                value, meta = parse(raw)
                self.assertEqual(value, {'x': 1})
                self.assertEqual(meta['transport'], 'outer_json_fence')

    def test_rejections(self):
        samples = [b'', b'[]', b'null', b'{"x":1,"x":2}', b'{"x":{"a":1,"a":2}}',
                   b'{"x":NaN}', b'{"x":Infinity}', b'{"x":-Infinity}', b'{"x":1e9999}',
                   b'{"x":"\\ud800"}', b'{"x":"\\u0000"}', b'{"x":1}{}',
                   b'Here is JSON:\n{"x":1}', b'```json\n{}\n```\nDone',
                   b'```json\n{}\n```\n```json\n{}\n```', b'```JSON\n{}\n```',
                   b'```json\n{"x":', b'{"x":\xff}', b'{"x":true,}', b' ' * 262145,
                   b'{"x":' + b'[' * 70 + b'0' + b']' * 70 + b'}']
        for raw in samples:
            with self.subTest(raw=raw[:70]):
                with self.assertRaises(IntakeError):
                    parse(raw)

    def test_incomplete_and_unknown(self):
        for options in [{'finish_reason':'length'}, {'finish_reason':None},
                        {'reference_truncated':True}, {'reference_truncated':None}]:
            with self.subTest(options=options):
                with self.assertRaises(IntakeError):
                    parse(b'{}', **options)

    def test_legal_string_fence_and_unicode(self):
        self.assertEqual(parse(b'{"x":"```"}')[0]['x'], '```')
        self.assertEqual(parse(b'{"x":"\\ud83d\\ude00"}')[0]['x'], '\U0001f600')

class SchemaTests(unittest.TestCase):
    def setUp(self):
        self.job = {'kind':'translate', 'spec':{'entries':[{'id':'T', 'english':'Only one colonist: {0}',
                                                        'japanese':'入植者一人：{0}'}]}}
    def run_case(self, text, note='変更理由'):
        return assess(self.job, json.dumps({'entries':[{'id':'T','textJa':text,'note':note}]},
                                          ensure_ascii=False).encode('utf-8'),
                      finish_reason='stop', reference_truncated=False)
    def test_unchanged_allows_empty_note(self):
        self.run_case('入植者一人：{0}', '')
    def test_changed_requires_note(self):
        with self.assertRaises(ValueError): self.run_case('一人の入植者：{0}', '')
    def test_literal_counter(self):
        with self.assertRaises(ValueError): self.run_case('入植者1人：{0}')
        self.run_case('一人の入植者：{0}')
    def test_placeholder(self):
        with self.assertRaises(ValueError): self.run_case('入植者一人：{1}')
    def test_reason_null_refused(self):
        job = {'kind':'code','spec':{'symbol':'F','sourceRef':'S'}}
        proposal = {'symbol':'F','changeNeeded':False,'reason':None,'sourceRef':'S','replacement':None}
        with self.assertRaises(ValueError):
            assess(job,json.dumps(proposal).encode(),finish_reason='stop',reference_truncated=False)
    def test_note_not_automatic_repair(self):
        with self.assertRaises(ValueError): self.run_case('一人の入植者：{0}', None)

if __name__ == '__main__':
    ap = argparse.ArgumentParser(); ap.add_argument('--output', required=True, type=Path); args=ap.parse_args()
    args.output.mkdir(parents=True, exist_ok=False)
    suite=unittest.defaultTestLoader.loadTestsFromModule(__import__(__name__))
    with (args.output/'Tests.log').open('x',encoding='utf-8') as log:
        result=unittest.TextTestRunner(stream=log,verbosity=2).run(suite)
    summary={'tests':result.testsRun,'failures':len(result.failures),'errors':len(result.errors),
             'passed':result.wasSuccessful(),'nativeVerified':False}
    (args.output/'Result.json').write_text(json.dumps(summary,indent=2),encoding='utf-8')
    print(json.dumps(summary));raise SystemExit(0 if result.wasSuccessful() else 1)
