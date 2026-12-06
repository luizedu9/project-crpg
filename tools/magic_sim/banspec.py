import sys, json
from collections import Counter
res = json.load(open(sys.argv[1]))
spec = []
for sch in ('kin', 'therm', 'elec', 'chem'):
    for lv in (3, 6, 9, 11):
        c = Counter()
        for r in res:
            if r['school'] == sch and r['lvl'] == lv and r['mana_budget'] in (None, 'full'):
                c.update(f for f in r['log'] if f not in ('Weapon', 'Stride', 'Mana Shard'))
        top = [f for f, _ in c.most_common(2)]
        spec.append((sch, lv, [top[0]]))
        if len(top) > 1: spec.append((sch, lv, top[:2]))
json.dump(spec, open(sys.argv[2], 'w'))
print(spec)
