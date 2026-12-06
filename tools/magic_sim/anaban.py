import sys, json
from collections import defaultdict, Counter
main = json.load(open('main.json')); ban = json.load(open('ban.json'))
idle = defaultdict(list)
for r in main:
    if r['lvl'] == 0: idle[r['scn']].append(r['taken'])
t0 = {k: sum(v) / len(v) for k, v in idle.items()}
def net(r): return r['dealt'] + t0[r['scn']] - r['taken'] + r['healed']
def m(xs): return sum(xs) / len(xs)
base = defaultdict(list)
for r in main:
    if r['lvl'] and r['mana_budget'] in (None, 'full'): base[(r['school'], r['lvl'])].append(net(r))
grp = defaultdict(list)
for r in ban: grp[(r['school'], r['lvl'], tuple(r['banned']))].append(r)
print(f"{'school':6} {'lvl':>3} {'banned':34} {'net':>6} {'vs full':>8}   replaced by")
for (sch, lv, b), rs in grp.items():
    c = Counter()
    for r in rs: c.update(f for f in r['log'] if f not in ('Weapon', 'Stride', 'Mana Shard'))
    tot = sum(len(r['log']) for r in rs)
    rep = ', '.join(f"{k} {100*v/tot:.0f}%" for k, v in c.most_common(3))
    b0 = m(base[(sch, lv)]); bn = m([net(r) for r in rs])
    print(f"{sch:6} {lv:>3} {' + '.join(b):34} {bn:6.1f} {100*(bn-b0)/b0:+7.0f}%   {rep}")
if len(sys.argv) > 1:
    sens = json.load(open('sens.json'))
    print("\nDeeper planner (40 first-turn candidates, look-ahead weight 0.8) vs default, full Mana")
    g = defaultdict(list)
    for r in sens: g[(r['school'], r['lvl'])].append(r)
    for (sch, lv), rs in g.items():
        seeds = {(r['scn'], r['seed']) for r in rs}
        b = [net(r) for r in main if r['school'] == sch and r['lvl'] == lv and r['mana_budget'] in (None, 'full') and (r['scn'], r['seed']) in seeds]
        c = Counter()
        for r in rs: c.update(f for f in r['log'] if f not in ('Weapon', 'Stride', 'Mana Shard'))
        tot = sum(len(r['log']) for r in rs)
        print(f"  {sch:6} L{lv:<2} default {m(b):6.1f}  deeper {m([net(r) for r in rs]):6.1f}  | " +
              ', '.join(f"{k} {100*v/tot:.0f}%" for k, v in c.most_common(6)))
