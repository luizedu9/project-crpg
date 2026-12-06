"""Fight loop, enemy phase, planner, scenarios and heroes."""
import random
from engine import *
from spells import SP, WEAPON, STRIDE, SHARDS, known, Spell

# ---------------------------------------------------------------- heroes (Rulebook §19 stats; Stonewright stats for the Alchemist)
HEROES = {
    'kin':   dict(nm='Vanguard', mig=2, fin=3, int=2, mana=14, Kmax=10, Hmax=0, weapon=(1, 8, True), stride_gain=3),
    'therm': dict(nm='Emberwarden', mig=2, fin=2, int=3, mana=14, Kmax=0, Hmax=8, weapon=(1, 6, False), stride_gain=0),
    'elec':  dict(nm='Arcwright', mig=2, fin=1, int=4, mana=14, Kmax=0, Hmax=0, weapon=(1, 4, False), stride_gain=0),
    'chem':  dict(nm='Alchemist', mig=1, fin=1, int=3, mana=14, Kmax=0, Hmax=0, weapon=(1, 8, True), stride_gain=0),
}

def make_hero(school, spells, mana=None, level=1):
    d = HEROES[school]
    h = Hero.__new__(Hero)
    h.nm, h.school, h.mig, h.fin, h.int = d['nm'], school, d['mig'], d['fin'], d['int']
    h.mmax = d['mana'] + (level - 1)                       # Magic v2 §2.1: +1 maximum Mana per level
    h.mana = h.mmax if mana in (None, 'full') else (h.mmax // 2 if mana == 'half' else mana)
    h.shards = (1, 2, 3) if school == 'elec' else (1,)     # Rulebook §19 starting supplies
    h.K, h.Kmax, h.H, h.Hmax = 0.0, d['Kmax'], 0.0, d['Hmax']
    h.cat = h.sol = h.pre = (3 if school == 'chem' else 0)
    h.engaged = False
    h.c, h.d, h.fl = {}, {}, {}
    h.react, h.attacks, h.weapon = True, 0, d['weapon']
    h.kpool, h.hpool, h.cpool = school == 'kin', school == 'therm', school == 'chem'
    h.spells = frozenset(s.name for s in spells)
    h.stride_gain = d['stride_gain']
    return h

# ---------------------------------------------------------------- enemies (Rulebook §19; dpr = expected damage per round vs Def ~14)
MAR = ('Marauder', 12, 14, 6.0, 'melee')
SKI = ('Skirmisher', 8, 14, 6.0, 'ranged')
HOU = ('Crag Hound', 11, 14, 7.0, 'melee')
PYR = ('Pyromancer', 7, 12, 4.5, 'caster')
VOL = ('Volt-Caller', 7, 12, 4.5, 'caster')
TID = ('Tide-Shaper', 7, 12, 3.5, 'caster')
EMAR = ('Elite Marauder', 30, 15, 7.5, 'melee')
ECAS = ('Elite Pyromancer', 18, 13, 5.5, 'caster')
COL = ('Stone Colossus', 100, 15, 11.0, 'melee', {'phys': 3, 'chem': -3})

G_SPREAD = dict(r1=1, r2=2, r3=3, line4=1, line6=2, line8=2, cone3=1, adj=1, pair=2, chain=1, conduit=2, near=0, near3=1,
                p_coll=0.35, ally_r1=0.0, ally_r2=0.2, ally_r3=0.6, ally_line=0.3, ally_self=1.0, ally_adj=0.3)
G_PACK = dict(r1=3, r2=4, r3=5, line4=2, line6=3, line8=3, cone3=2, adj=2, pair=2, chain=3, conduit=3, near=1, near3=2,
              p_coll=0.6, ally_r1=0.3, ally_r2=0.6, ally_r3=1.0, ally_line=0.5, ally_self=1.0, ally_adj=0.5)
G_MID = dict(r1=2, r2=3, r3=4, line4=2, line6=2, line8=3, cone3=2, adj=1, pair=2, chain=2, conduit=3, near=0, near3=2,
             p_coll=0.45, ally_r1=0.1, ally_r2=0.3, ally_r3=0.6, ally_line=0.4, ally_self=1.0, ally_adj=0.3)
G_BOSS = dict(r1=1, r2=1, r3=1, line4=1, line6=1, line8=1, cone3=1, adj=1, pair=1, chain=0, conduit=2, near=0, near3=1,
              p_coll=0.3, ally_r1=0.3, ally_r2=0.6, ally_r3=1.0, ally_line=0.3, ally_self=1.0, ally_adj=0.5)

def scen(en, geo, water=False, oil=False, battery=0.0):
    d = dict(geo); d.update(en=en, water=water, oil=oil, battery=battery); return d

SCENARIOS = {
    'skirmish': scen([MAR, MAR, SKI, PYR], G_SPREAD),
    'pack':     scen([MAR, HOU, MAR, HOU, MAR], G_PACK),
    'wet pack': scen([MAR, HOU, MAR, HOU, MAR], G_PACK, water=True),
    'elite':    scen([EMAR, SKI, PYR], G_SPREAD),
    'casters':  scen([ECAS, PYR, VOL, TID], G_MID),
    'late':     scen([EMAR, HOU, SKI, EMAR, HOU, SKI], G_MID),
    'boss':     scen([COL], G_BOSS),
}

def make_state(sc, school, spells, seed, mana=None, ev=False, level=1):
    st = St.__new__(St)
    st.ev, st.rng, st.sc = ev, random.Random(seed), sc
    st.en = []
    for i, t in enumerate(sc['en']):
        e = En(t[0], t[1], t[2], t[3], t[4], t[5] if len(t) > 5 else None, i)
        if sc['water']: e.on['water'] = 1.0
        if sc['oil'] and i < 2: e.on['oil'] = 1.0
        st.en.append(e)
    st.h = make_hero(school, spells, mana, level)
    st.zones, st.rnd = [], 1
    st.dealt = st.taken = st.healed = st.ff = 0.0
    st.cluster, st.battery, st.party, st.log = 0, 0.0, {}, None
    return st

# ---------------------------------------------------------------- turn structure
def hero_turn_start(st):
    h = st.h
    h.react, h.attacks = True, 0
    h.fl['ft'] = h.fl['sw'] = h.fl['strides'] = 0
    h.fl['brace'] = 0
    st.battery = gw(st, st.sc['battery'])
    if h.fl.get('maura'):
        from spells import _maura_apply
        _maura_apply(st, h)

def hero_turn_end(st):
    h = st.h
    for k in list(h.d):
        h.d[k] -= 1
        if h.d[k] <= 0: h.d.pop(k); h.c.pop(k, None)
    h.fl['stc'] = h.fl['ven'] = 0
    for k in ('sup', 'maura'):
        if h.fl.get(k): h.fl[k] -= 1
    for e in st.en:
        if e.p('levitated') and e.d.get('levitated', 99) <= st.rnd:
            e.c.pop('levitated', None); e.d.pop('levitated', None)

LEAVE = {'melee': 0.15, 'ranged': 0.35, 'caster': 0.35}

def zmem(st, kind, e):
    m = 0.0
    for z in st.zones:
        if z.kind == kind: m = max(m, z.mem.get(e.i, 0.0))
    return m

def mult_parts(st, e):
    """Returns (multiplier without zones, list of (zone, factor, membership))."""
    k = e.kind
    m = 1.0
    def f(p, factor):
        nonlocal m
        if p > 0: m *= 1 - p * (1 - factor)
    f(e.p('stunned'), 0.6)
    f(e.p('dazzled'), 0.8)
    if k != 'melee':
        f(e.p('blind'), 0.25)
        f(1.0 if st.party.get('veil') else 0.0, 0.6)
    if k == 'caster':
        f(e.p('silenced'), 0.15); f(e.p('overheated'), 0.6)
    else:
        f(e.p('frostbite'), 0.6)
    if k == 'melee':
        f(e.p('arrested'), 0.85); f(e.p('pinned'), 0.75); f(e.p('levitated'), 0.1)
        f(e.p('heavy'), 0.9); f(e.p('displaced'), 0.7); f(e.on.get('oil', 0) * 0.5, 0.85)
    f(1.0 if st.party.get('hard') else 0.0, 0.9)
    zs = []
    for z in st.zones:
        mem = z.mem.get(e.i, 0.0)
        if mem <= 0: continue
        if z.kind == 'press' and k == 'melee': zs.append((z, 0.85, mem))
        elif z.kind == 'wall' and k == 'melee': zs.append((z, 0.5, mem))
        elif z.kind == 'dark' and k != 'melee': zs.append((z, 0.6, mem))
    return m, zs

def enemy_phase(st):
    h, sc = st.h, st.sc
    adj_ids = {t.i for t in area(st, 'adj')} if h.engaged else set()
    near_ids = {t.i for t in area(st, 'near')}
    for e in st.en:
        if aw(st, e) <= 0: continue
        # ---- start of turn
        pp = e.p('poisoned')
        if pp > 0: damage(st, e, scale(AUTO, pp) if st.ev else AUTO, [(1, 4)], 0, 'chem')
        for z in st.zones:
            mem = z.mem.get(e.i, 0.0)
            if mem <= 0: continue
            before = st.dealt
            if z.kind == 'toxic': addc(st, e, 'poisoned', mem)
            elif z.kind == 'heatwave': heat(st, e, mem)
            elif z.kind == 'hush': addc(st, e, 'silenced', mem)
            z.tick += st.dealt - before
        for terr, fn in (('burning', 'b'), ('fline', 'f'), ('electrified', 'e')):
            p = e.on.get(terr, 0)
            if p <= 0: continue
            if not st.ev and p < 0.5: continue
            w = scale(AUTO, p) if st.ev else AUTO
            if fn in ('b', 'f'):
                damage(st, e, w, [(1, 4)], 0, 'fire'); heat(st, e, p)
                if fn == 'f': e.on['fline'] = 0.0
            else:
                damage(st, e, w, [(1, 6)], 0, 'elec'); addc(st, e, 'charged', p)
                e.on['electrified'] = 0.0      # at most once per unit from the same Electrify
        if e.on.get('water', 0) > 0: addc(st, e, 'wet', e.on['water'])
        if e.on.get('ice', 0) > 0: chill(st, e, e.on['ice'])
        if e.on.get('steam', 0) > 0: addc(st, e, 'blind', e.on['steam'])
        a = aw(st, e)
        if a <= 0: continue
        # ---- act
        m, zs = mult_parts(st, e)
        mz = m
        for z, fac, mem in zs:
            z.tick += e.dpr * a * mz * mem * (1 - fac)
            mz *= 1 - mem * (1 - fac)
        dmg = e.dpr * a * mz
        if h.fl.get('brace') and e.kind == 'melee' and e.i in adj_ids:
            ab = min(dmg, 2.5)
            dmg -= ab
            hgain(h, 'K', ab, h.Kmax)
        dmg = reactions(st, h, e, dmg, adj_ids, near_ids)
        st.taken += dmg
        # ---- end of turn
        pu = e.p('unstable')
        if pu > 0:
            w = scale(AUTO, pu) if st.ev else AUTO
            damage(st, e, w, [(3, 6)], h.mig, 'chem')
            grp = area(st, 'r1')
            if e in grp:
                for t in grp:
                    if t is not e: damage(st, t, w, [(1, 6)], 0, 'chem')
                st.taken += 3.5 * pu * st.sc['ally_r1']
            e.c.pop('unstable', None); e.d.pop('unstable', None)
        for k in list(e.d):
            if k == 'levitated': continue
            e.d[k] -= 1
            if e.d[k] <= 0: e.d.pop(k); e.c.pop(k, None)
        # ---- moving out of zones and terrain
        pl = LEAVE[e.kind]
        if e.i in adj_ids: pl = 0.05
        for z in st.zones:
            if e.i in z.mem and z.kind not in ('dark',):
                if st.ev: z.mem[e.i] *= (1 - pl)
                elif st.rng.random() < pl: z.mem.pop(e.i)
        for terr in ('burning', 'fline', 'electrified', 'oil', 'ice', 'steam', 'water'):
            if terr == 'water' and sc['water']: continue
            if e.on.get(terr, 0) > 0:
                if st.ev: e.on[terr] *= (1 - pl)
                elif st.rng.random() < pl: e.on[terr] = 0.0
    for k in ('veil', 'hard'):
        if st.party.get(k): st.party[k] -= 1

def reactions(st, h, e, dmg, adj_ids, near_ids):
    if not h.react or dmg <= 0.5: return dmg
    sp, k = h.spells, e.kind
    def use(mana, **res):
        h.mana -= mana
        for a, v in res.items(): setattr(h, a, getattr(h, a) - v)
        h.react = False
    if 'Deflect' in sp and k == 'ranged' and h.K >= 2 and h.mana >= 1:
        use(1, K=2); return dmg - min(dmg, 2.2)
    if 'Cryo Snap' in sp and k == 'melee' and e.i in adj_ids and h.mana >= 1:
        use(1); chill(st, e, 1.0); hgain(h, 'H', 2, h.Hmax); return dmg
    if 'Jolt' in sp and k == 'melee' and (e.i in near_ids or e.i in adj_ids) and h.mana >= 1 and can_draw(st, h, 1):
        do_draw(st, h, 1); use(1)
        damage(st, e, AUTO, [(1, 4)], h.mig, 'elec'); ground(st, e, 1.0)
        return dmg - min(dmg, 3.5)
    if 'Mirage' in sp and h.mana >= 1 and dmg > 2 and can_draw(st, h, 1):
        do_draw(st, h, 1); use(1); return dmg - min(dmg, 1.8)
    if 'Equivalence' in sp and k == 'caster' and h.sol >= 1 and h.mana >= 2:
        use(2, sol=1); damage(st, e, AUTO, [], 1.7, 'chem'); return dmg - min(dmg, 1.7)
    if 'Quench' in sp and e.nm.endswith('Pyromancer') and h.mana >= 1:
        use(1); hgain(h, 'H', 1, h.Hmax); return dmg - min(dmg, 0.8)
    if 'Reactive Salve' in sp and dmg >= 3 and h.pre >= 1 and h.mana >= 1:
        use(1, pre=1); st.healed += min(dmg, dsum(st, 1, 4) + h.mig); return dmg
    return dmg

def round_end(st):
    h = st.h
    for z in st.zones:
        before = st.dealt
        if z.kind == 'tempest':
            for t in alive(st):
                mem = z.mem.get(t.i, 0.0)
                if mem <= 0 or (not st.ev and mem < 0.5): continue
                damage(st, t, scale(AUTO, mem) if st.ev else AUTO, [(1, 6)], 0, 'phys')
                addc(st, t, 'wet', mem); addc(st, t, 'charged', mem)
            st.taken += 3.5 * st.sc['ally_r3'] * 0.5
        elif z.kind == 'downpour':
            for t in alive(st):
                mem = z.mem.get(t.i, 0.0)
                if mem > 0: addc(st, t, 'wet', mem); t.on['water'] = max(t.on.get('water', 0), mem)
        elif z.kind == 'ball':
            cand = sorted(area(st, 'r3'), key=lambda t: -conductive(t))
            if cand and conductive(cand[0]) > 0 and (st.ev or conductive(cand[0]) >= 0.5):
                t = cand[0]
                w = roll(st, h.int, t, True, need=conductive(t) if st.ev else 1.0)
                damage(st, t, w, [(1, 8)], h.mig, 'elec'); ground(st, t, onhit(w))
        z.tick += st.dealt - before
        z.rl -= 1
    st.zones = [z for z in st.zones if z.rl > 0]
    for e in st.en:
        for terr in list(e.od):
            e.od[terr] -= 1
            if e.od[terr] <= 0:
                e.od.pop(terr)
                if terr == 'ice' and e.on.get('ice', 0) > 0: e.on['water'] = max(e.on.get('water', 0), e.on['ice'])
                e.on[terr] = 0.0

# ---------------------------------------------------------------- planner
GAMMA = 0.5

def legal_actions(st, spells, tokens):
    h = st.h
    out = []
    for sp in [STRIDE, WEAPON] + SHARDS + spells:
        if sp.react: continue
        t = sp.cost_tok(st, h)
        if t > tokens or t == 0: continue
        if not sp.affordable(st, h): continue
        if sp is STRIDE:
            out.append((sp, None, t)); continue
        for e in sp.targets(st, h):
            out.append((sp, e.i if e is not None else None, t))
    return out

def run_action(st, sp, ei):
    e = st.en[ei] if ei is not None else None
    sp.cast(st, st.h, e)

def sig(st):
    h = st.h
    parts = [round(h.K, 1), round(h.H, 1), round(h.mana, 2), h.shards, h.cat, h.sol, h.pre, h.engaged, round(st.dealt, 2), round(st.healed, 2),
             tuple(sorted(h.fl.items())), tuple(sorted((k, round(v, 2)) for k, v in h.c.items())), len(st.zones),
             tuple(z.kind for z in st.zones), st.cluster, tuple(sorted(st.party.items())), round(st.taken, 2)]
    for e in st.en:
        parts.append((round(e.hp, 1), tuple(sorted((k, round(v, 2)) for k, v in e.c.items())),
                      tuple(sorted((k, round(v, 2)) for k, v in e.on.items() if v))))
    return tuple(parts)

def dedupe(out):
    seen, res = set(), []
    for seq, s in out:
        k = sig(s)
        if k in seen: continue
        seen.add(k); res.append((seq, s))
    return res

def enum_plans(st, spells, tokens, seq, out):
    out.append((seq, st))
    if tokens <= 0: return
    prev = seq[-1][0] if seq else None
    for sp, ei, t in legal_actions(st, spells, tokens):
        # one-token utilities commute: keep one ordering of a run of them
        if prev is not None and t == 1 and not sp.dmg and prev.cost_tok(st, st.h) == 1 and not prev.dmg                 and sp.name < prev.name and sp is not STRIDE and prev is not STRIDE:
            continue
        s2 = st.clone()
        run_action(s2, sp, ei)
        enum_plans(s2, spells, tokens - t, seq + [(sp, ei)], out)

def mana_price(h, rounds_left):
    need = 3.0 * rounds_left
    return 0.3 + 1.2 * max(0.0, 1 - (h.mana + 2.5 * sum(h.shards)) / need)

def next_ev(s, spells, mu):
    s = s.clone()
    hero_turn_start(s)
    best = 0.0
    h = s.h
    for sp in spells + [WEAPON]:
        if sp.react or not sp.dmg: continue
        if sp is not WEAPON and sp.cost_tok(s, h) < 2: continue
        if not sp.affordable(s, h): continue
        for e in sp.targets(s, h):
            s4 = s.clone()
            m0, d0 = s4.h.mana, s4.dealt
            run_action(s4, sp, e.i if e is not None else None)
            best = max(best, s4.dealt - d0 - mu * (m0 - s4.h.mana))
    return best

def pending(st, rounds_left):
    """Damage still to come from conditions and terrain already placed (beyond this round)."""
    if rounds_left <= 1: return 0.0
    v = 0.0
    for e in st.en:
        a = aw(st, e)
        if a <= 0: continue
        v += 2.5 * e.p('poisoned') * min(e.d.get('poisoned', 0), rounds_left - 1)
        v += 2.5 * e.on.get('burning', 0) * min(e.od.get('burning', 0), rounds_left - 1)
        v += 2.5 * e.on.get('fline', 0)
        v += 3.5 * e.on.get('electrified', 0) * min(e.od.get('electrified', 0), rounds_left - 1)
    return 0.6 * v

def evaluate1(st0, s2, rounds_left, mu):
    """Value of a turn without the look-ahead: this round's damage, damage taken, kills, zones, pending damage."""
    s3 = s2.clone()
    hero_turn_end(s3)
    for z in s3.zones: z.tick = 0.0
    enemy_phase(s3)
    round_end(s3)
    dealt = s3.dealt - st0.dealt
    taken = s3.taken - st0.taken
    healed = s3.healed - st0.healed
    mana = st0.h.mana - s2.h.mana
    kill = 0.0
    for e0, e3 in zip(st0.en, s3.en):
        kill += e0.dpr * max(0.0, aw(st0, e0) - aw(s3, e3))
    kill *= max(0, rounds_left - 1) * 0.5
    zf = 0.0
    for z in s3.zones:
        if z.new: zf += z.tick * min(z.rl, rounds_left - 1) * 0.6
    for z in s3.zones: z.new = False
    return dealt - taken + healed + kill + zf + pending(s3, rounds_left) - mu * mana, s3

def evaluate(st0, s2, spells, rounds_left, mu):
    v, s3 = evaluate1(st0, s2, rounds_left, mu)
    nx = next_ev(s3, spells, mu) if rounds_left > 1 else 0.0
    return v + GAMMA * nx

TOPK, G2 = 14, 0.8

def _families(seq):
    return tuple(sorted({sp.family for sp, _ in seq}))

def plan(st, spells, deep=True):
    se = st.clone(); se.ev = True
    rounds_left = R_FIGHT - st.rnd + 1
    mu = mana_price(st.h, rounds_left)
    out = []
    enum_plans(se, spells, 3, [], out)
    out = dedupe(out)
    scored = []
    for seq, s2 in out:
        v1, s3 = evaluate1(se, s2, rounds_left, mu)
        nx = next_ev(s3, spells, mu) if rounds_left > 1 else 0.0
        scored.append((v1 + GAMMA * nx, v1, s3, seq))
    scored.sort(key=lambda x: -x[0])
    if not deep or rounds_left <= 1:
        return scored[0][3] if scored else []
    keep, seen = [], set()
    for item in scored:
        f = _families(item[3])
        if len(keep) < TOPK or f not in seen:
            keep.append(item); seen.add(f)
        if len(keep) >= 3 * TOPK: break
    best, bseq = -1e18, []
    for _, v1, s3, seq in keep:
        sb = s3.clone(); sb.rnd = st.rnd + 1
        hero_turn_start(sb)
        out2 = []
        enum_plans(sb, spells, 3, [], out2)
        out2 = dedupe(out2)
        mu2 = mana_price(sb.h, rounds_left - 1)
        sc2 = sorted((evaluate1(sb, s2b, rounds_left - 1, mu2) for _, s2b in out2), key=lambda x: -x[0])[:4]
        b2 = max(v + (GAMMA * next_ev(s4, spells, mu2) if rounds_left > 2 else 0.0) for v, s4 in sc2)
        tot = v1 + G2 * b2
        if tot > best + 1e-9: best, bseq = tot, seq
    return bseq

# ---------------------------------------------------------------- fights
def fight(scname, school, level, seed, mana=None, banned=(), idle=False, deep=True):
    sc = SCENARIOS[scname]
    spells = [] if idle else known(school, level, banned)
    st = make_state(sc, school, spells, seed, mana, level=max(level, 1))
    log = []
    cleared = None
    mana0 = st.h.mana
    for rnd in range(1, R_FIGHT + 1):
        st.rnd = rnd
        hero_turn_start(st)
        seq = [] if idle else plan(st, spells, deep)
        for sp, ei in seq:
            if sp.cost_tok(st, st.h) > 3: continue
            # re-check legality in the sampled state (a payoff may have lost its setup)
            if not sp.affordable(st, st.h): continue
            tg = sp.targets(st, st.h)
            if not tg: continue
            if ei is not None and st.en[ei] not in tg:
                ei = tg[0].i if tg[0] is not None else None
            run_action(st, sp, ei)
            log.append((rnd, sp.family))
        for z in st.zones: z.new = False
        hero_turn_end(st)
        enemy_phase(st)
        round_end(st)
        if not alive(st):
            cleared = rnd; break
    return dict(dealt=st.dealt, taken=st.taken, healed=st.healed, ff=st.ff, mana=mana0 - st.h.mana,
                cleared=cleared, log=log, assist=st.party.get('assist', 0.0))
