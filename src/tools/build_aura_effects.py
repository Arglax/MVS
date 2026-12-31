import gzip
import json
import re
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent.parent
PIPE = ROOT / 'tools' / 'wiki_pipeline'
SOURCE = PIPE / 'data' / 'auradata.v2.json'
META = PIPE / 'data' / 'class-metadata.json'
LEGACY = PIPE / 'legacy_auras.json'
ALIASES = PIPE / 'aura_aliases.json'
OUT = ROOT / 'Skua.Flash.Ruffle' / 'web' / 'auradata.v2.json.gz'
def aura_key(name):
    n = str(name or '').replace('‘', "'").replace('’', "'")
    n = re.sub('^[IVXLC0-9]+\\s*-\\s*', '', n)
    n = re.sub('\\s*\\(reversed\\)\\s*', '', n, flags=re.I)
    n = re.sub('^the\\s+', '', n, flags=re.I)
    return re.sub('\\s+', ' ', n).strip().lower()
def class_key(name):
    n = str(name or '').lower().replace('‘', "'").replace('’', "'")
    return re.sub('\\s+', ' ', re.sub('\\([^)]*\\)', '', n)).strip()
def compact_key(name):
    return re.sub('[^a-z0-9]', '', class_key(name))
def base_class_name(name):
    n = re.sub('^pvp test\\s*[|:-]\\s*', '', class_key(name))
    return re.sub('\\s+(member\\s+(preview|test|trial)|tester|test|preview|mini pet coming soon)$', '', n).strip()
def informative(rec):
    return any((e.get('stat') and e.get('stat') != 'Marker' for e in (rec or {}).get('effects') or []))
def load(path, default):
    return json.loads(path.read_text(encoding='utf-8')) if path.exists() else default
def class_aliases(classes, meta, manual):
    known = {compact_key(c) for c in classes}
    out = {}
    for src, to in (manual or {}).items():
        if compact_key(to) in known:
            out[class_key(src)] = to
        else:
            print(f'warning: {ALIASES.name}: class alias {src!r} -> {to!r}: no such class in the scrape')
    for key, rec in meta.items():
        if key not in classes or not isinstance(rec, dict):
            continue
        for name in [rec.get('name')] + list(rec.get('sameSkillsAs') or []):
            if not name or compact_key(name) in known or class_key(name) in out:
                continue
            out[class_key(name)] = key
    return out
def consumable_auras(consumables, manual):
    out = {}
    for aura, item in (manual or {}).items():
        if item in consumables:
            out[aura] = item
        else:
            print(f'warning: {ALIASES.name}: {aura!r} -> {item!r}: no such consumable in the scrape')
    return out
def build():
    data = json.loads(SOURCE.read_text(encoding='utf-8'))
    if data.get('schema') != 2:
        raise SystemExit(f"{SOURCE}: expected schema 2, found {data.get('schema')!r}")
    for section in ('classes', 'enhancements', 'consumables', 'bosses'):
        if not isinstance(data.get(section), dict):
            raise SystemExit(f'{SOURCE}: missing section {section!r}')
    aliases = load(ALIASES, {})
    cons_alias = consumable_auras(data['consumables'], aliases.get('consumableAuras'))
    data['alias'] = {'classes': class_aliases(data['classes'], load(META, {}), aliases.get('classes')), 'consumables': cons_alias}
    v2_real = {}
    for cls, auras in data['classes'].items():
        known = v2_real.setdefault(compact_key(cls), set())
        known.update((aura_key(n) for n, r in auras.items() if informative(r)))
    for src, to in data['alias']['classes'].items():
        v2_real.setdefault(compact_key(src), set()).update(v2_real.get(compact_key(to), set()))
    legacy = load(LEGACY, {'fx': {}, 'auras': {}})
    fx = {}
    for cls, auras in legacy.get('fx', {}).items():
        have = v2_real.get(compact_key(cls)) or v2_real.get(compact_key(base_class_name(cls)), set())
        keep = {n: r for n, r in auras.items() if aura_key(n) not in have}
        if keep:
            fx[cls] = keep
    enh = {aura_key(n) for n, r in data['enhancements'].items() if informative(r)}
    by_aura = {aura_key(a): i for a, i in cons_alias.items()}
    for item in data['consumables']:
        by_aura.setdefault(aura_key(item), item)
        m = re.match('^scroll of\\s+(.+?)(?:\\s*\\(\\d+\\))?$', item, re.I)
        if m:
            by_aura.setdefault(aura_key(m.group(1)), item)
    procs = {}
    for name, recs in legacy.get('auras', {}).items():
        k = aura_key(name)
        if k in enh:
            continue
        item = by_aura.get(k)
        keep = [r for r in recs if not (item and informative(data['consumables'][item]) and (r.get('src') == item))]
        if keep:
            procs[name] = keep
    data['legacy'] = {'fx': fx, 'auras': procs}
    return data
def main():
    data = build()
    raw = json.dumps(data, ensure_ascii=False, separators=(',', ':')).encode('utf-8')
    packed = gzip.compress(raw, compresslevel=9, mtime=0)
    n_cls = sum((len(v) for v in data['classes'].values()))
    n_fx = sum((len(v) for v in data['legacy']['fx'].values()))
    n_procs = sum((len(v) for v in data['legacy']['auras'].values()))
    print(f"classes {len(data['classes'])} ({n_cls} auras), enhancements {len(data['enhancements'])}, consumables {len(data['consumables'])}, bosses {len(data['bosses'])}")
    print(f"alias: {len(data['alias']['classes'])} class names, {len(data['alias']['consumables'])} consumable auras; legacy: {n_fx} class lines in {len(data['legacy']['fx'])} classes, {n_procs} proc records ({', '.join(sorted(data['legacy']['auras']))})")
    print(f'json {len(raw)} bytes, gzip {len(packed)} bytes')
    if '--check' in sys.argv:
        return
    OUT.write_bytes(packed)
    print(f'wrote {OUT}')
if __name__ == '__main__':
    main()
