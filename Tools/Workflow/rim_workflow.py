"""Deterministic developer aids. None of these results certify a native game PASS."""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import json
import os
from pathlib import Path
import shutil
import sqlite3
import subprocess
import sys
import uuid
from xml.parsers import expat

MAX_INPUT = 256 * 1024 * 1024


def need(value, message):
    if not value:
        raise ValueError(message)


def utc():
    return dt.datetime.now(dt.timezone.utc).isoformat()


def safe(path):
    p = Path(os.path.abspath(path))
    for item in [p, *p.parents]:
        if item.exists() or item.is_symlink():
            need(not item.is_symlink() and not getattr(item, 'is_junction', lambda: False)(),
                 'Refuse linked path: ' + str(item))
    return p


def pin(path):
    p = safe(path)
    need(p.is_file() and p.stat().st_size <= MAX_INPUT, 'Missing/oversized input: ' + str(p))
    h = hashlib.sha256()
    with p.open('rb') as f:
        for block in iter(lambda: f.read(1024 * 1024), b''):
            h.update(block)
    return dict(path=str(p), bytes=p.stat().st_size, sha256=h.hexdigest().upper())


def same(expected):
    actual = pin(expected['path'])
    need(actual['sha256'] == expected['sha256'].upper(), 'Input hash mismatch: ' + expected['path'])
    if 'bytes' in expected:
        need(actual['bytes'] == expected['bytes'], 'Input size mismatch: ' + expected['path'])
    return actual


def load(path):
    def unique(pairs):
        d = {}
        for k, v in pairs:
            need(k not in d, 'Duplicate JSON key: ' + k)
            d[k] = v
        return d
    return json.loads(safe(path).read_text(encoding='utf-8-sig'), object_pairs_hook=unique)


def new_json(path, obj):
    p = safe(path)
    with p.open('x', encoding='utf-8', newline='\n') as f:
        json.dump(obj, f, ensure_ascii=False, indent=2, allow_nan=False)
        f.write('\n')


def new_dir(path):
    p = safe(path)
    p.mkdir(parents=True, exist_ok=False)
    return p


def copy_input(source, target):
    before = pin(source)
    with safe(source).open('rb') as src, safe(target).open('xb') as dst:
        shutil.copyfileobj(src, dst)
    need(pin(target)['sha256'] == before['sha256'], 'Input copy mismatch')
    same(before)
    return before


def preflight(manifest_path, output, workspace, execute=False, pwsh=None):
    """Copy and pin inputs, optionally run reviewed, pinned build scripts. No game launcher."""
    root = safe(workspace)
    out = safe(output)
    need(out.is_relative_to(root / 'work'), 'Preflight output must be a NEW directory under workspace/work')
    out = new_dir(out)
    result = dict(status='PREFLIGHT_FAILED', native_test_passed=False,
                  formal_review_complete=False, utc=utc(), inputs=[], builds=[])
    try:
        manifest_pin = copy_input(manifest_path, out / 'Manifest-Original.json')
        spec = load(out / 'Manifest-Original.json')
        need(spec.get('version') == 1 and isinstance(spec.get('inputs'), list) and spec['inputs'], 'Invalid manifest')
        need(isinstance(spec.get('builds', []), list), 'Builds must be a list')
        copies = new_dir(out / 'Inputs')
        seen = set()
        for i, expected in enumerate(spec['inputs']):
            actual = same(expected)
            key = os.path.normcase(actual['path'])
            need(key not in seen, 'Duplicate pinned input')
            seen.add(key)
            copied = copies / (str(i).zfill(3) + '-' + Path(actual['path']).name)
            copy_input(actual['path'], copied)
            result['inputs'].append(dict(**actual, copy=str(copied)))
        result['stage'] = spec.get('stage', 'unspecified')
        result['planned_builds'] = spec.get('builds', [])
        if execute:
            need(spec.get('allow_build') is True and spec.get('builds'), 'Build not allowed or not specified')
            exe = str(safe(pwsh)) if pwsh else shutil.which('pwsh')
            need(exe and Path(exe).is_file(), 'PowerShell 7 executable required')
            for i, build in enumerate(spec['builds']):
                script = safe(build['script'])
                need(script.is_relative_to(root) and script.suffix.lower() == '.ps1', 'Build script must be within workspace')
                need(os.path.normcase(str(script)) in seen, 'Build script must be pinned as an input')
                args = build.get('args', [])
                need(isinstance(args, list) and all(isinstance(x, str) and '\x00' not in x for x in args), 'Invalid build argument array')
                timeout = build.get('timeout_seconds', 120)
                need(isinstance(timeout, int) and 1 <= timeout <= 600, 'Invalid build timeout')
                for p in result['inputs']:
                    same(p)
                same(manifest_pin)
                log_path = out / ('Build-' + str(i).zfill(3) + '.log')
                with log_path.open('xb') as log:
                    process = subprocess.Popen([exe, '-NoProfile', '-NonInteractive', '-File', str(script), *args],
                                               cwd=root, stdout=log, stderr=subprocess.STDOUT)
                    try:
                        code = process.wait(timeout=timeout)
                    except subprocess.TimeoutExpired:
                        # Windows: terminate this process tree only; never global process-name kills.
                        if os.name == 'nt':
                            subprocess.run(['taskkill', '/PID', str(process.pid), '/T', '/F'], capture_output=True)
                        else:
                            process.kill()
                        process.wait(timeout=10)
                        raise ValueError('Pinned build timed out; partial log retained')
                result['builds'].append(dict(script=str(script), exit_code=code, log=pin(log_path)))
                need(code == 0, 'Pinned build failed; subsequent builds were not run')
                for p in result['inputs']:
                    same(p)
            result['status'] = 'INPUTS_AND_BUILD_VERIFIED_ONLY'
        else:
            result['status'] = 'INPUTS_VERIFIED_BUILD_NOT_REQUESTED'
        for p in result['inputs']:
            same(p)
        same(manifest_pin)
    except Exception as exc:
        result['status'] = 'PREFLIGHT_FAILED'
        result['error'] = str(exc)
    new_json(out / 'Result.json', result)
    with (out / 'Summary.md').open('x', encoding='utf-8') as f:
        f.write('# Preparation only\n\n' + result['status'] + '\n\n')
        f.write('Native test PASS: false. Formal review complete: false.\n\n')
        f.write('Pinned inputs: ' + str(len(result['inputs'])) + '; build commands run: ' + str(len(result['builds'])) + '\n')
        if 'error' in result:
            f.write('Error: ' + result['error'] + '\n')
        f.write('\nComplete pins, copies and build logs: Result.json / Inputs/.\n')
    return result


def xml_events(path, side, db):
    """Stream all XML events to disk, including whitespace, comments and processing instructions."""
    parser = expat.ParserCreate()
    parser.ordered_attributes = True
    frames = [dict(path='', counts={}, order=0, text=[], line=1, col=0)]
    n = 0

    def emit(key, data, line=None, col=None):
        nonlocal n
        n += 1
        db.execute('INSERT INTO events VALUES (?,?,?,?,?,?)',
                   (side, key, json.dumps(data, ensure_ascii=False, separators=(',', ':')),
                    line if line is not None else parser.CurrentLineNumber,
                    col if col is not None else parser.CurrentColumnNumber, n))

    def position(frame):
        frame['order'] += 1
        return frame['order']

    def flush():
        frame = frames[-1]
        if frame['text']:
            pos = position(frame)
            emit(frame['path'] + '/#text[' + str(pos) + ']', dict(text=''.join(frame['text']), position=pos), frame['line'], frame['col'])
            frame['text'] = []

    def start(tag, attrs):
        flush()
        parent = frames[-1]
        parent['counts'][tag] = parent['counts'].get(tag, 0) + 1
        path = parent['path'] + '/' + tag + '[' + str(parent['counts'][tag]) + ']'
        emit(path + '/@start', dict(tag=tag, attrs=attrs, position=position(parent)))
        frames.append(dict(path=path, counts={}, order=0, text=[], line=0, col=0))

    def end(tag):
        flush()
        emit(frames[-1]['path'] + '/@end', dict(tag=tag))
        frames.pop()

    def text(value):
        frame = frames[-1]
        if not frame['text']:
            frame['line'], frame['col'] = parser.CurrentLineNumber, parser.CurrentColumnNumber
        frame['text'].append(value)

    def misc(kind, value):
        flush()
        frame = frames[-1]
        pos = position(frame)
        emit(frame['path'] + '/#' + kind + '[' + str(pos) + ']', dict(value=value, position=pos))

    def no_dtd(*_):
        raise ValueError('DTD/entities are not accepted by the XML navigation aid')

    parser.StartElementHandler, parser.EndElementHandler = start, end
    parser.CharacterDataHandler = text
    parser.CommentHandler = lambda value: misc('comment', value)
    parser.ProcessingInstructionHandler = lambda target, data: misc('pi', [target, data])
    parser.XmlDeclHandler = lambda version, encoding, standalone: misc('declaration', [version, encoding, standalone])
    parser.StartDoctypeDeclHandler = no_dtd
    parser.EntityDeclHandler = no_dtd
    parser.ExternalEntityRefHandler = lambda *_: no_dtd()
    with safe(path).open('rb') as f:
        parser.ParseFile(f)
    flush()
    db.commit()
    return n


def xml_diff(before, after, output):
    out = new_dir(output)
    result = dict(status='XML_DIFF_FAILED', native_test_passed=False, formal_review_complete=False, utc=utc())
    db = None
    try:
        a = copy_input(before, out / 'Before.xml')
        b = copy_input(after, out / 'After.xml')
        result.update(before=a, after=b, byte_identical=a['sha256'] == b['sha256'] and a['bytes'] == b['bytes'])
        db = sqlite3.connect(out / 'Events.sqlite')
        db.execute('CREATE TABLE events (side INTEGER, path TEXT, data TEXT, line INTEGER, col INTEGER, ordinal INTEGER, PRIMARY KEY(side,path))')
        result['before_events'] = xml_events(out / 'Before.xml', 0, db)
        if result['byte_identical']:
            db.execute('INSERT INTO events SELECT 1,path,data,line,col,ordinal FROM events WHERE side=0')
            db.commit()
            result['after_events'] = result['before_events']
        else:
            result['after_events'] = xml_events(out / 'After.xml', 1, db)
        query = '''SELECT a.path,a.data,a.line,a.col,b.data,b.line,b.col FROM events a
                   LEFT JOIN events b ON b.side=1 AND a.path=b.path
                   WHERE a.side=0 AND (b.path IS NULL OR a.data<>b.data)
                   UNION ALL
                   SELECT b.path,NULL,NULL,NULL,b.data,b.line,b.col FROM events b
                   LEFT JOIN events a ON a.side=0 AND a.path=b.path
                   WHERE b.side=1 AND a.path IS NULL'''
        count, preview = 0, []
        with (out / 'Differences.jsonl').open('x', encoding='utf-8', newline='\n') as f:
            for path, old, old_line, old_col, new, new_line, new_col in db.execute(query):
                count += 1
                change = dict(path=path, kind='added' if old is None else 'removed' if new is None else 'changed',
                              before=None if old is None else dict(line=old_line, column=old_col, value=json.loads(old)),
                              after=None if new is None else dict(line=new_line, column=new_col, value=json.loads(new)))
                f.write(json.dumps(change, ensure_ascii=False, separators=(',', ':')) + '\n')
                if len(preview) < 12:
                    preview.append(dict(path=path, kind=change['kind'], before_line=old_line, after_line=new_line))
        same(a)
        same(b)
        result.update(differences=count, preview=preview, parsed_events_identical=count == 0,
                      status='BYTE_IDENTICAL_ONLY' if result['byte_identical'] else 'XML_DIFFERENCES_FOUND' if count else 'XML_EVENTS_EQUAL_BYTES_DIFFER')
        result['differences_file'] = pin(out / 'Differences.jsonl')
    except Exception as exc:
        result.update(status='XML_DIFF_FAILED', error=str(exc))
    finally:
        if db:
            db.close()
    new_json(out / 'Result.json', result)
    with (out / 'Summary.md').open('x', encoding='utf-8') as f:
        f.write('# XML navigation only\n\n' + result['status'] + '\n\n')
        f.write('Native test PASS: false. Formal review complete: false.\n\n')
        f.write('Differences: ' + str(result.get('differences', 'not established')) + '\n\n')
        for item in result.get('preview', []):
            f.write(json.dumps(item, ensure_ascii=False) + '\n')
        if result.get('differences', 0) > 12:
            f.write('\nPreview limited to 12 paths; ALL differences are in Differences.jsonl.\n')
        f.write('\nFull original copies: Before.xml / After.xml. XML event equality is not byte equality.\n')
        if 'error' in result:
            f.write('\nError: ' + result['error'] + '\n')
    return result


def usage_record(raw_path, output, label):
    raw_pin = pin(raw_path)
    raw = load(raw_path)
    if 'content' in raw:
        need(not raw.get('isError'), 'Usage tool reported an error')
        blocks = [x['text'] for x in raw['content'] if x.get('type') == 'text']
        need(len(blocks) == 1, 'Ambiguous usage response')
        raw = json.loads(blocks[0])
    buckets = raw.get('rateLimitsByLimitId')
    if not buckets:
        legacy = raw.get('rateLimits')
        buckets = {legacy.get('limitId') or 'legacy': legacy} if legacy else {}
    windows = []
    for key, bucket in buckets.items():
        if not bucket:
            continue
        for slot in ('primary', 'secondary'):
            w = bucket.get(slot)
            if not w:
                continue
            used, duration, reset = w.get('usedPercent'), w.get('windowDurationMins'), w.get('resetsAt')
            for value in (used, duration, reset):
                need(value is None or (isinstance(value, (int, float)) and not isinstance(value, bool)), 'Invalid usage number')
            need(used is None or 0 <= used <= 100, 'Invalid usage percent')
            windows.append(dict(limit_id=key, slot=slot, used_percent=used,
                                remaining_percent=None if used is None else 100 - used,
                                duration_minutes=duration, resets_at=reset))
    result = dict(status='ACCOUNT_SHARED_SNAPSHOT_ONLY', utc=utc(), label=label,
                  source=raw_pin, windows=windows, attribution='account_shared_not_exclusive_to_this_task',
                  exact_token_usage=None, exact_credit_cost=None)
    target = safe(output)
    target.mkdir(parents=True, exist_ok=True)
    new_json(target / (dt.datetime.now(dt.timezone.utc).strftime('%Y%m%dT%H%M%S') + '-' + uuid.uuid4().hex[:8] + '.json'), result)
    return result


def usage_compare(before, after, output):
    a, b = load(before), load(after)
    old = {(w['limit_id'], w['slot']): w for w in a['windows']}
    now = {(w['limit_id'], w['slot']): w for w in b['windows']}
    rows = []
    for key in sorted(old.keys() | now.keys()):
        first, last = old.get(key), now.get(key)
        reason, delta = None, None
        if first is None or last is None:
            reason = 'window_missing'
        elif any(first.get(k) is None or last.get(k) is None for k in ('used_percent', 'duration_minutes', 'resets_at')):
            reason = 'measurement_unavailable'
        elif first['resets_at'] != last['resets_at'] or first['duration_minutes'] != last['duration_minutes']:
            reason = 'reset_or_window_changed'
        elif last['used_percent'] < first['used_percent']:
            reason = 'decreased_reading_not_attributable'
        else:
            delta = last['used_percent'] - first['used_percent']
        rows.append(dict(limit_id=key[0], slot=key[1], observed_percentage_points=delta, incomparable_reason=reason))
    result = dict(status='ACCOUNT_SHARED_OBSERVATION_ONLY', before=pin(before), after=pin(after), windows=rows,
                  attribution='other_chats_and_rounding_may_affect_readings', exact_token_usage=None, exact_credit_cost=None)
    new_json(output, result)
    return result


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    commands = cli.add_subparsers(dest='command', required=True)
    p = commands.add_parser('preflight')
    p.add_argument('--manifest', required=True)
    p.add_argument('--output', required=True)
    p.add_argument('--workspace', required=True)
    p.add_argument('--execute-build', action='store_true')
    p.add_argument('--pwsh')
    p = commands.add_parser('xml-diff')
    p.add_argument('--before', required=True)
    p.add_argument('--after', required=True)
    p.add_argument('--output', required=True)
    p = commands.add_parser('usage-record')
    p.add_argument('--raw', required=True)
    p.add_argument('--output', required=True)
    p.add_argument('--label', required=True)
    p = commands.add_parser('usage-compare')
    p.add_argument('--before', required=True)
    p.add_argument('--after', required=True)
    p.add_argument('--output', required=True)
    args = cli.parse_args()
    if args.command == 'preflight':
        result = preflight(args.manifest, args.output, args.workspace, args.execute_build, args.pwsh)
    elif args.command == 'xml-diff':
        result = xml_diff(args.before, args.after, args.output)
    elif args.command == 'usage-record':
        result = usage_record(args.raw, args.output, args.label)
    else:
        result = usage_compare(args.before, args.after, args.output)
    print(json.dumps({k: v for k, v in result.items() if k in ('status', 'differences', 'windows', 'error')}, ensure_ascii=False))
    return 1 if result['status'].endswith('FAILED') else 0


if __name__ == '__main__':
    try:
        sys.exit(main())
    except (ValueError, OSError, KeyError, json.JSONDecodeError) as exc:
        print(str(exc), file=sys.stderr)
        sys.exit(1)
