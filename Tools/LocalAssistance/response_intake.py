"""Versioned intake for NEW local-assistant jobs; never edits a sealed job/result.

Outer JSON fences are transport syntax, not permission to repair response content.
The old validator remains intact and is followed by narrower v3 checks.
"""
from __future__ import annotations
import argparse
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
import re

MAX_RESPONSE_BYTES = 262144
MAX_DEPTH = 64
JAPANESE_COUNTS = re.compile(r'[〇零一二三四五六七八九十百千万億兆]+(?:人|個|日|件|回|枚|体|拠点|都市|時間|分|秒)')

class IntakeError(ValueError):
    pass

def require(ok, message):
    if not ok:
        raise IntakeError(message)

def unique(pairs):
    result = {}
    for key, value in pairs:
        require(key not in result, 'Duplicate JSON key: ' + key)
        result[key] = value
    return result

def invalid_constant(value):
    raise IntakeError('Nonfinite JSON constant: ' + value)

def check_tree(value, depth=0):
    require(depth <= MAX_DEPTH, 'JSON nesting exceeds limit')
    if isinstance(value, float):
        require(math.isfinite(value), 'Nonfinite JSON number')
    elif isinstance(value, str):
        require(not any(0xD800 <= ord(c) <= 0xDFFF for c in value), 'Unpaired Unicode surrogate')
        require('\x00' not in value, 'NUL in JSON string')
    elif isinstance(value, dict):
        for key, item in value.items():
            check_tree(key, depth + 1)
            check_tree(item, depth + 1)
    elif isinstance(value, list):
        for item in value:
            check_tree(item, depth + 1)

def parse_response(raw: bytes, *, finish_reason: str, reference_truncated: bool):
    require(finish_reason == 'stop', 'Generation did not finish normally')
    require(reference_truncated is False, 'Reference was truncated or status is unknown')
    require(0 < len(raw) <= MAX_RESPONSE_BYTES, 'Response size outside limit')
    try:
        text = raw.decode('utf-8-sig', errors='strict').strip()
    except UnicodeDecodeError as exc:
        raise IntakeError('Response is not strict UTF-8') from exc
    # Only a fence on the very first/last line, with exactly one JSON object.
    fenced = re.fullmatch(r'```(?:json)?[ \t]*\r?\n([\s\S]*?)\r?\n```', text)
    candidate = fenced.group(1) if fenced else text
    try:
        value = json.loads(candidate, object_pairs_hook=unique, parse_constant=invalid_constant)
        check_tree(value)
    except (ValueError, RecursionError) as exc:
        raise IntakeError(str(exc)) from exc
    require(isinstance(value, dict), 'Response root must be an object')
    return value, {'transport': 'outer_json_fence' if fenced else 'plain_json',
                   'rawSHA256': hashlib.sha256(raw).hexdigest().upper(),
                   'rawBytes': len(raw), 'semanticRepair': False}

def validate_proposal(job, proposal):
    # No materialize(), compile, subprocess, integration or game API is called.
    from assist_queue import validate
    if job['kind'] != 'translate':
        validate(job, proposal)
    else:
        require(isinstance(proposal, dict) and set(proposal) == {'entries'}, 'Unexpected translation fields')
        require(isinstance(proposal['entries'], list), 'Entries must be an array')
        originals = {row['id']: row for row in job['spec']['entries']}
        require(all(isinstance(row, dict) and set(row) == {'id','textJa','note'} for row in proposal['entries']),
                'Unexpected translation entry fields')
        require(len(originals) == len(job['spec']['entries']), 'Duplicate input translation IDs')
        require(Counter(row['id'] for row in proposal['entries']) == Counter(list(originals)), 'Translation IDs differ')
        for row in proposal['entries']:
            origin = originals[row['id']]
            previous = origin.get('japanese')
            if previous is None:
                previous = origin.get('textJa', '')
            source = previous or origin.get('english', '')
            require(isinstance(row['textJa'], str) and 0 < len(row['textJa']) <= 2000, 'Invalid translation text')
            require(isinstance(row['note'], str) and len(row['note']) <= 400, 'Invalid translation note')
            for pattern in (r'\{[^{}]+\}', r'\d+(?:[.,]\d+)*', r'<[^>]+>'):
                require(re.findall(pattern, row['textJa']) == re.findall(pattern, source),
                        'Placeholder/number/tag changed')
            require(bool(row['note'].strip()) or row['textJa'] == previous,
                    'Changed translation requires a nonempty note')
            require(Counter(JAPANESE_COUNTS.findall(source)) == Counter(JAPANESE_COUNTS.findall(row['textJa'])),
                    'Japanese numeral/counter spelling changed')

def pin(path):
    raw = path.read_bytes()
    return {'path': str(path.resolve()), 'bytes': len(raw), 'sha256': hashlib.sha256(raw).hexdigest().upper()}

def assess(job, raw, *, finish_reason, reference_truncated):
    proposal, provenance = parse_response(raw, finish_reason=finish_reason, reference_truncated=reference_truncated)
    validate_proposal(job, proposal)
    return proposal, provenance

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--response', required=True, type=Path)
    parser.add_argument('--job', required=True, type=Path, help='One NEW or archived job object, read only')
    parser.add_argument('--finish-reason', required=True)
    parser.add_argument('--reference-complete', action='store_true', help='Only set after checking original generation metadata')
    parser.add_argument('--output', required=True, type=Path)
    args = parser.parse_args()
    require(not args.output.exists(), 'Output already exists')
    inputs = [pin(args.response), pin(args.job)]
    args.output.mkdir(parents=True, exist_ok=False)
    raw = args.response.read_bytes()
    # Preserve exact bytes even when syntax/semantics are rejected.
    (args.output / 'OriginalResponse.bin').write_bytes(raw)
    record = {'version': 3, 'inputs': inputs, 'nativeVerified': False, 'productIntegrated': False}
    try:
        job, _ = parse_response(args.job.read_bytes(), finish_reason='stop', reference_truncated=False)
        proposal, provenance = assess(job, raw, finish_reason=args.finish_reason,
                                     reference_truncated=not args.reference_complete)
        record.update(status='CANDIDATE_REQUIRES_SOL_REVIEW', provenance=provenance)
        with (args.output / 'Proposal.json').open('x', encoding='utf-8') as stream:
            json.dump(proposal, stream, ensure_ascii=False, indent=2, allow_nan=False)
    except (ValueError, TypeError, KeyError) as exc:
        record.update(status='HELD', reason=str(exc))
    require(inputs == [pin(args.response), pin(args.job)], 'Input changed during assessment')
    with (args.output / 'Intake.json').open('x', encoding='utf-8') as stream:
        json.dump(record, stream, ensure_ascii=False, indent=2, allow_nan=False)
    print(json.dumps({'status': record['status'], 'output': str(args.output)}))
    return 0 if record['status'] == 'CANDIDATE_REQUIRES_SOL_REVIEW' else 2

if __name__ == '__main__':
    raise SystemExit(main())
