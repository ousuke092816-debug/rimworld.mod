"""Explicit, reversible log decoding for diagnostic text, never a game verdict."""
import argparse
import hashlib
import json
from pathlib import Path

MAX_BYTES=64*1024*1024

def decode_exact(raw, encoding):
    if encoding not in ('utf-8','cp932'):
        raise ValueError('Choose an explicit supported encoding')
    if len(raw)>MAX_BYTES:
        raise ValueError('Log exceeds bounded input size')
    text=raw.decode(encoding,errors='strict')
    if text.encode(encoding,errors='strict')!=raw:
        raise ValueError('Decode/encode did not preserve all original bytes')
    return text

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source',type=Path,required=True)
    parser.add_argument('--encoding',choices=('utf-8','cp932'),required=True)
    parser.add_argument('--output',type=Path,required=True)
    args=parser.parse_args()
    if args.output.exists():raise ValueError('Output already exists')
    if args.source.stat().st_size>MAX_BYTES:raise ValueError('Log exceeds limit')
    raw=args.source.read_bytes();digest=hashlib.sha256(raw).hexdigest().upper()
    args.output.mkdir(parents=True,exist_ok=False)
    with (args.output/'Original.bin').open('xb') as f:f.write(raw)
    result=dict(source=str(args.source.resolve()),bytes=len(raw),sha256=digest,encoding=args.encoding,
                nativeTestPassed=False,automaticEncodingDetection=False)
    try:
        text=decode_exact(raw,args.encoding)
        # newline='' avoids platform newline conversion in this readable derivative.
        with (args.output/'Decoded.txt').open('x',encoding='utf-8',newline='') as f:f.write(text)
        result.update(status='STRICT_DECODE_ROUNDTRIP_ONLY',originalBytesRoundtrip=True)
    except (UnicodeError,ValueError) as exc:
        result.update(status='DECODE_REFUSED',reason=str(exc),originalBytesRoundtrip=False)
    if args.source.read_bytes()!=raw:raise ValueError('Source changed during decoding')
    with (args.output/'Result.json').open('x',encoding='utf-8') as f:json.dump(result,f,ensure_ascii=False,indent=2)
    print(json.dumps(dict(status=result['status'],bytes=len(raw))))
    return 0 if result['originalBytesRoundtrip'] else 2

if __name__=='__main__':raise SystemExit(main())
