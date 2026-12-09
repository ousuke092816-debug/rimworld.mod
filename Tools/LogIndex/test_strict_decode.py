import argparse,json,unittest
from pathlib import Path
from strict_decode import decode_exact

class DecodeTests(unittest.TestCase):
    def test_utf8_roundtrip(self):
        for text in ('', 'ASCII\r\n', '日本語\n末尾', '\ufeffログ\r\n'):
            with self.subTest(text=text):self.assertEqual(decode_exact(text.encode('utf-8'),'utf-8'),text)
    def test_cp932_roundtrip(self):
        raw='日本語の原本\r\nWARNING\n'.encode('cp932')
        self.assertEqual(decode_exact(raw,'cp932').encode('cp932'),raw)
    def test_invalid_utf8_refused(self):
        with self.assertRaises(UnicodeError):decode_exact('日本語'.encode('cp932'),'utf-8')
    def test_invalid_cp932_refused(self):
        with self.assertRaises(UnicodeError):decode_exact(b'\x81','cp932')
    def test_noncanonical_cp932_refused(self):
        # NEC/IBM duplicate character encodings can decode but re-encode differently.
        with self.assertRaises(ValueError):decode_exact(b'\xfa\x40','cp932')
    def test_unknown_refused(self):
        with self.assertRaises(ValueError):decode_exact(b'abc','auto')
    def test_no_silent_replacement(self):
        with self.assertRaises(UnicodeError):decode_exact(b'bad\xff','utf-8')

if __name__=='__main__':
    ap=argparse.ArgumentParser();ap.add_argument('--output',required=True,type=Path);args=ap.parse_args()
    args.output.mkdir(parents=True,exist_ok=False)
    with (args.output/'Tests.log').open('x',encoding='utf-8') as log:
        result=unittest.TextTestRunner(stream=log,verbosity=2).run(unittest.defaultTestLoader.loadTestsFromTestCase(DecodeTests))
    summary=dict(tests=result.testsRun,failures=len(result.failures),errors=len(result.errors),passed=result.wasSuccessful(),nativeVerified=False)
    (args.output/'Result.json').write_text(json.dumps(summary,indent=2),encoding='utf-8')
    print(json.dumps(summary));raise SystemExit(0 if result.wasSuccessful() else 1)
