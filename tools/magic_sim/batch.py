import sys, json, time
sys.path.insert(0, '.')
from multiprocessing import Pool
from sim import fight, SCENARIOS

LEVELS = [1, 2, 3, 5, 6, 7, 9, 11]
SCHOOLS = ['kin', 'therm', 'elec', 'chem']
N = 16

def job(args):
    scn, school, lvl, seed, mana, banned = args
    r = fight(scn, school, lvl, seed, mana=mana, banned=tuple(banned), idle=(lvl == 0))
    r['log'] = [f for _, f in r['log']]
    return dict(scn=scn, school=school, lvl=lvl, seed=seed, mana_budget=mana, banned=banned, **r)

if __name__ == '__main__':
    out = sys.argv[1]
    mode = sys.argv[2] if len(sys.argv) > 2 else 'main'
    jobs = []
    if mode == 'main':
        for scn in SCENARIOS:
            for seed in range(N):
                jobs.append((scn, 'kin', 0, 1000 + seed, None, []))
                for school in SCHOOLS:
                    for lvl in LEVELS:
                        for mana in ("full", "half"):
                            jobs.append((scn, school, lvl, 1000 + seed, mana, []))
    else:
        spec = json.load(open(mode))
        for school, lvl, banned in spec:
            for scn in SCENARIOS:
                for seed in range(N):
                    jobs.append((scn, school, lvl, 1000 + seed, None, banned))
    t = time.time()
    with Pool(15) as p:
        res = p.map(job, jobs, chunksize=4)
    json.dump(res, open(out, 'w'))
    print(len(res), 'fights', f'{time.time() - t:.0f}s')
