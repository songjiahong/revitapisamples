#!/usr/bin/env python3
"""
Revit API ledger: which types and members exist in which Revit API version.

Data source: the per-version namespace index published by revitapidocs.com (an UNOFFICIAL mirror of the Autodesk
API reference). Use this tool to find and compare API surface quickly; before a recipe states a fact, confirm it on
an official Autodesk page (see docs/source-policy.md).

Commands (Python 3 standard library only):
  fetch                        download the indexes into .cache/ (one request per version, 1 s apart)
  summary                      types/members per version and what changed between consecutive versions
  member Type.Member           in which versions does this member exist?   e.g.  ElementId.IntegerValue
  check PATH [--from V --to V] look for members that exist in version FROM but not in TO for the types a C# code
                               base mentions (each sub-folder of PATH containing .cs files is one project)

Blind spots (what this tool CANNOT see):
  - Method overloads: the index has one node per method name, so changed signatures are invisible.
  - Enumeration values (BuiltInCategory, StorageType, ...): enumerations have no member nodes in the index.
  - Inherited members: only members declared on a type are listed, so a member that moved to a base class looks removed.
  - Behaviour changes, [Obsolete] marks, and anything that is not an API-surface change.
  - `check` matches by name on tokens, not by compiling: it gives candidates and false positives.
"""
import argparse
import collections
import gzip
import json
import os
import re
import sys
import time
import urllib.error
import urllib.request

URL = "https://d24b2zsrnzhmgb.cloudfront.net/static/json/namespace_{v}_min.json"
VERSIONS = ['2015', '2016', '2017', '2017.1', '2018', '2018.2', '2019', '2020', '2021', '2022', '2023',
            '2024', '2025', '2025.3', '2026', '2027']
HERE = os.path.dirname(os.path.abspath(__file__))
CACHE = os.path.join(HERE, '.cache')
USER_AGENT = "api-ledger/1.0 (+https://github.com/songjiahong/revitapisamples)"

TYPE_TAGS = {'Class', 'Structure', 'Interface', 'Enumeration', 'Delegate'}
GROUPS = {'Properties': 'Property', 'Methods': 'Method', 'Events': 'Event', 'Fields': 'Field',
          'Operators': 'Operator', 'Conversions': 'Conversion'}
SUFFIXES = (' Namespace', ' Class', ' Structure', ' Interface', ' Enumeration', ' Delegate', ' Property',
            ' Method', ' Event', ' Field', ' Constructor', ' Operator', ' Conversion')


def cache_path(v):
    return os.path.join(CACHE, 'namespace_%s.json' % v)


def available_versions():
    return [v for v in VERSIONS if os.path.exists(cache_path(v)) and os.path.getsize(cache_path(v)) > 1000]


def strip(title):
    for suffix in SUFFIXES:
        if title.endswith(suffix):
            return title[:-len(suffix)]
    return title


def load(v):
    raw = open(cache_path(v), 'rb').read()
    try:
        raw = gzip.decompress(raw)
    except OSError:
        pass
    return json.loads(raw.decode('utf-8'))[0]


def index(v):
    """Return (types, members). types: {(namespace, type): tag}; members: {(namespace, type, kind, name)}."""
    types, members = {}, set()
    for ns in load(v).get('children') or []:
        ns_name = strip(ns['title'])
        for t in ns.get('children') or []:
            if t.get('tag') not in TYPE_TAGS:
                continue
            type_name = strip(t['title'])
            types[(ns_name, type_name)] = t['tag']
            for group in t.get('children') or []:
                tag = group.get('tag')
                if tag == 'Constructor':
                    for c in group.get('children') or []:
                        members.add((ns_name, type_name, 'Constructor', strip(c['title'])))
                elif tag in GROUPS:
                    for m in group.get('children') or []:
                        members.add((ns_name, type_name, GROUPS[tag], strip(m['title'])))
    return types, members


def cmd_fetch(_):
    os.makedirs(CACHE, exist_ok=True)
    for v in VERSIONS:
        if os.path.exists(cache_path(v)):
            print('cached ', v)
            continue
        request = urllib.request.Request(URL.format(v=v), headers={'User-Agent': USER_AGENT})
        try:
            with urllib.request.urlopen(request, timeout=60) as response:
                open(cache_path(v), 'wb').write(response.read())
            print('fetched', v)
        except urllib.error.HTTPError as e:
            print('skipped', v, '(HTTP %d)' % e.code)
        time.sleep(1)


def cmd_summary(_):
    versions = available_versions()
    data = {v: index(v) for v in versions}
    print('version   types  members')
    for v in versions:
        print('%-8s %6d %8d' % (v, len(data[v][0]), len(data[v][1])))
    print('\nchange from the previous version available (types +/-, members +/-)')
    for a, b in zip(versions, versions[1:]):
        ta, ma = data[a]
        tb, mb = data[b]
        print('%7s -> %-7s types +%-4d -%-4d  members +%-5d -%-5d' % (
            a, b, len(set(tb) - set(ta)), len(set(ta) - set(tb)), len(mb - ma), len(ma - mb)))
    print('\nNote: a version missing from the cache or from the site (e.g. 2021) widens the next step.')


def cmd_member(args):
    type_name, _, member = args.name.partition('.')
    if not member:
        sys.exit('use Type.Member, e.g. ElementId.IntegerValue')
    versions = available_versions()
    rows = collections.OrderedDict()
    for v in versions:
        _, members = index(v)
        hits = sorted((ns, kind) for ns, t, kind, n in members if t == type_name and n == member)
        rows[v] = hits
    print('%s.%s' % (type_name, member))
    for v, hits in rows.items():
        print('  %-7s %s' % (v, ', '.join('%s (%s)' % (ns, kind) for ns, kind in hits) if hits else '-'))


def cmd_check(args):
    versions = available_versions()
    for v in (args.from_version, args.to_version):
        if v not in versions:
            sys.exit('version %s is not in the cache (have: %s)' % (v, ', '.join(versions)))
    types_a, members_a = index(args.from_version)
    types_b, members_b = index(args.to_version)
    by_simple = collections.defaultdict(list)
    for ns, t in types_a:
        by_simple[t].append((ns, t))
    names_b = collections.defaultdict(set)
    for ns, t, kind, n in members_b:
        names_b[n].add(t)

    root = os.path.abspath(args.path)
    projects = [root] if any(f.endswith('.cs') for f in os.listdir(root)) else \
        [os.path.join(root, d) for d in sorted(os.listdir(root)) if os.path.isdir(os.path.join(root, d))]
    for project in projects:
        source = ''
        for folder, dirs, files in os.walk(project):
            dirs[:] = [d for d in dirs if d not in ('obj', 'bin', '.git')]
            for name in files:
                if name.endswith('.cs') and 'AssemblyInfo' not in name:
                    source += open(os.path.join(folder, name), encoding='utf-8-sig', errors='ignore').read() + '\n'
        if not source:
            continue
        tokens = set(re.findall(r'\b[A-Za-z_]\w*\b', source))
        used = sorted({(ns, t) for t in tokens for (ns, t) in by_simple.get(t, []) if ns.startswith('Autodesk.Revit')})
        print('\n== %s   (%s -> %s)' % (os.path.basename(project), args.from_version, args.to_version))
        gone = [(ns, t) for ns, t in used if (ns, t) not in types_b]
        print('  types no longer present under the same namespace:', ', '.join(t for _, t in gone) or '-')
        found = False
        for ns, t in used:
            if (ns, t) not in types_b:
                continue
            old = {(k, n) for (n2, t2, k, n) in members_a if (n2, t2) == (ns, t)}
            new = {(k, n) for (n2, t2, k, n) in members_b if (n2, t2) == (ns, t)}
            for kind, name in sorted(old - new):
                if name in tokens:
                    elsewhere = names_b.get(name)
                    print('  %s.%s (%s) is gone from the type; %s' % (
                        t, name, kind, 'also gone from every type' if not elsewhere
                        else 'a member with that name exists on: ' + ', '.join(sorted(elsewhere)[:4])))
                    found = True
        if not found:
            print('  no removed members of the mentioned types found by name')
    print('\nCandidates only. Read the blind spots at the top of this file before trusting a clean result.')


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest='command', required=True)
    sub.add_parser('fetch').set_defaults(func=cmd_fetch)
    sub.add_parser('summary').set_defaults(func=cmd_summary)
    p = sub.add_parser('member')
    p.add_argument('name')
    p.set_defaults(func=cmd_member)
    p = sub.add_parser('check')
    p.add_argument('path')
    p.add_argument('--from', dest='from_version', default='2018.2')
    p.add_argument('--to', dest='to_version', default='2027')
    p.set_defaults(func=cmd_check)
    args = parser.parse_args()
    args.func(args)


if __name__ == '__main__':
    main()
