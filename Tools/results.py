"""Prints a short summary of a Unity test run: python results.py Logs/edit.xml Logs/edit.log"""
import re, sys, xml.etree.ElementTree as T
r = T.parse(sys.argv[1]).getroot(); print({k: r.get(k) for k in ('total', 'passed', 'failed', 'inconclusive', 'duration')})
for t in r.iter('test-case'):
    if t.get('result') != 'Passed':
        m = t.find('.//message'); s = t.find('.//stack-trace'); print('FAILED', t.get('fullname'), '|', (m.text or '').strip()[:500] if m is not None else '', '|', (s.text or '').strip()[:300] if s is not None else '')
if len(sys.argv) > 2:
    for l in open(sys.argv[2], encoding='utf8', errors='ignore'):
        if re.match(r'\[(Run|Jump|Perf|Pic|Build|Scene|Net|Body)\]', l) or 'error CS' in l: print(l.rstrip()[:400])
