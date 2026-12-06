import sys, json
from collections import defaultdict, Counter
sys.path.insert(0, '.')
from spells import SP, known
res = json.load(open(sys.argv[1]))
SCN = ['skirmish', 'pack', 'wet pack', 'elite', 'casters', 'late', 'boss']
LV = [1, 2, 3, 5, 6, 7, 9, 11]
SCH = {'kin': 'Kinetic→Gravity', 'therm': 'Thermal→Atmosphere', 'elec': 'Electric→Waves', 'chem': 'Chemistry→Transmutation'}
idle = defaultdict(list)
for r in res:
    if r['lvl'] == 0: idle[r['scn']].append(r['taken'])
taken0 = {k: sum(v) / len(v) for k, v in idle.items()}
agg = defaultdict(list)
for r in res:
    if r['lvl'] == 0: continue
    agg[(r['school'], r['lvl'], r['mana_budget'], r['scn'])].append(r)
def net(r): return r['dealt'] + taken0[r['scn']] - r['taken'] + r['healed']
def mean(xs): return sum(xs) / len(xs) if xs else 0.0

print("Baseline damage the party takes in 5 rounds if this hero does nothing:", {k: round(v) for k, v in taken0.items()})
for budget, label in (('full', 'FULL Mana pool + shards'), ('half', 'HALF Mana pool + shards')):
    print(f"\n### Net value per fight by level ({label}) = damage dealt + damage prevented + healing, mean of 16 fights")
    print(f"{'school':24} {'lvl':>3} " + ' '.join(f'{s:>8}' for s in SCN) + f" {'mean':>6} {'mana':>5} {'clear%':>6}")
    for sch in SCH:
        for lv in LV:
            vals = [mean([net(r) for r in agg[(sch, lv, budget, s)]]) for s in SCN]
            allr = [r for s in SCN for r in agg[(sch, lv, budget, s)]]
            cl = mean([1 if r['cleared'] else 0 for r in allr]) * 100
            mu = mean([r['mana'] for r in allr])
            print(f"{SCH[sch]:24} {lv:>3} " + ' '.join(f'{v:8.1f}' for v in vals) + f" {mean(vals):6.1f} {mu:5.1f} {cl:6.0f}")
        print()

print("\n### What the hero does (FULL Mana): share of all actions, all 7 encounters together")
for sch in SCH:
    print(f"\n{SCH[sch]}")
    for lv in LV:
        c = Counter()
        for s in SCN:
            for r in agg[(sch, lv, 'full', s)]: c.update(r['log'])
        tot = sum(c.values())
        spells = {k: v for k, v in c.items() if k not in ('Weapon', 'Stride', 'Mana Shard')}
        st = sum(spells.values())
        top = ', '.join(f"{k} {100*v/tot:.0f}%" for k, v in c.most_common(7))
        fam_known = sorted({s.family for s in known(sch, lv) if not s.react})
        used = [f for f in fam_known if spells.get(f, 0) / max(tot, 1) >= 0.02]
        print(f"  L{lv:<2} spells {100*st/tot:3.0f}% of actions | {len(used)}/{len(fam_known)} known spells used ≥2% | {top}")

print("\n### Most-cast spell per encounter (FULL Mana)")
for sch in SCH:
    for lv in (3, 6, 9, 11):
        row = []
        for s in SCN:
            c = Counter()
            for r in agg[(sch, lv, 'full', s)]: c.update(f for f in r['log'] if f not in ('Weapon', 'Stride', 'Mana Shard'))
            row.append(c.most_common(1)[0][0] if c else '-')
        print(f"  {SCH[sch]:24} L{lv:<2} " + ' | '.join(f"{s}: {t}" for s, t in zip(SCN, row)))

print("\n### Known spells cast in < 2% of actions at every level where known (FULL Mana)")
for sch in SCH:
    fam_all = sorted({s.family for s in known(sch, 11) if not s.react})
    dead = []
    for f in fam_all:
        mx = 0
        for lv in LV:
            if f not in {s.family for s in known(sch, lv)}: continue
            c = Counter(); 
            for s in SCN:
                for r in agg[(sch, lv, 'full', s)]: c.update(r['log'])
            mx = max(mx, c.get(f, 0) / max(sum(c.values()), 1))
        if mx < 0.02: dead.append(f"{f} ({100*mx:.1f}%)")
    print(f"  {SCH[sch]}: {', '.join(dead)}")
