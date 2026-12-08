"""Every Magic v2 spell that has a combat effect the abstract model can see."""
from engine import *

class Spell:
    def __init__(self, name, school, tier, tok, mana=0, K=0, H=0, cat=0, sol=0, pre=0, draw=0, tch=False,
                 tgt='A', need=None, extra=None, run=None, react=False, dmg=True, family=None, drawarea=None):
        self.name, self.school, self.tier, self.tok = name, school, tier, tok
        self.mana, self.K, self.H, self.cat, self.sol, self.pre, self.draw, self.tch = mana, K, H, cat, sol, pre, draw, tch
        self.tgt, self.need, self.extra, self.run, self.react, self.dmg = tgt, need, extra, run, react, dmg
        self.family = family or name
        self.drawarea = drawarea

    def xunits(self, st, h, e=None):
        # Waves draws from units inside its own area (Magic v2 §5.8)
        if not self.drawarea: return None
        return [t for t in area(st, self.drawarea) if t is not e]

    def cost_mana(self, st, h):
        return self.mana(st, h) if callable(self.mana) else self.mana
    def cost_tok(self, st, h):
        return self.tok(st, h) if callable(self.tok) else self.tok

    def affordable(self, st, h):
        if h.mana < self.cost_mana(st, h): return False
        if h.K < self.K or h.H < self.H or h.cat < self.cat or h.sol < self.sol or h.pre < self.pre: return False
        if self.extra and not self.extra(st, h): return False
        return True

    def pay(self, st, h):
        h.mana -= self.cost_mana(st, h)
        h.K -= self.K; h.H -= self.H; h.cat -= self.cat; h.sol -= self.sol; h.pre -= self.pre

    def targets(self, st, h):
        if self.tgt == 'A':
            if self.draw and not can_draw(st, h, self.draw, extra=self.xunits(st, h)): return []
            return [None]
        pool = area(st, 'adj') if self.tgt == 'M' else alive(st)
        if self.tgt == 'M' and not h.engaged: return []
        thr = 0.3 if st.ev else 0.5
        if self.need:
            pool = [e for e in pool if e.p(self.need) >= thr]
            pool.sort(key=lambda e: (-e.p(self.need), e.hp))
        else:
            pool = sorted(pool, key=lambda e: -(e.dpr / max(e.hp, 1.0)))
        if self.tch:
            pool = [e for e in pool if e.p('charged') >= thr and can_draw(st, h, self.draw, exclude=e, extra=self.xunits(st, h, e))]
        elif self.draw and not can_draw(st, h, self.draw, extra=self.xunits(st, h)):
            return []
        return pool[:2]

    def cast(self, st, h, e):
        self.pay(st, h)
        if self.draw: do_draw(st, h, self.draw, exclude=e, extra=self.xunits(st, h, e))
        self.run(st, h, e)

SP = {}
def S(*a, **k):
    s = Spell(*a, **k); SP[s.name] = s; return s

# ================================================================ weapons and Stride
def _weapon(st, h, e):
    n, s, melee = h.weapon
    w = roll(st, h.fin, e, ranged=not melee)
    dice = [(n, s)]
    if h.fl.get('sw'): pass
    damage(st, e, w, dice, h.mig, 'phys')
    hit = onhit(w)
    if h.fl.get('sw'):
        damage(st, e, scale(AUTO, hit) if st.ev else (AUTO if hit >= .5 else (0, 0, 0, 1)), [(1, 4)], 0, 'fire')
        heat(st, e, hit)
    if h.fl.get('ft') and not melee:
        chill(st, e, hit); hgain(h, 'H', 2 * hit + 1 * w[2], h.Hmax); h.fl['ft'] = 0
    if h.fl.get('stc'):
        addc(st, e, 'charged', hit); h.fl['stc'] = 0
    if h.fl.get('ven'):
        addc(st, e, 'poisoned', hit); h.fl['ven'] = 0
    if h.fl.get('launch') and melee:
        damage(st, e, scale(AUTO, hit) if st.ev else (AUTO if hit >= .5 else (0, 0, 0, 1)), [(1, 6)], 0, 'phys'); h.fl['launch'] = 0
    if h.kpool:
        g = (4 * hit + 2 * w[2]) if melee else (2 * hit + 1 * w[2])
        hgain(h, 'K', g, h.Kmax)
    h.attacks += 1

WEAPON = Spell('Weapon', None, 0, lambda st, h: 2, tgt='E', run=_weapon)
def _wtargets(st, h):
    if h.weapon[2]:
        if not h.engaged: return []
        pool = area(st, 'adj')
    else:
        pool = alive(st)
    return sorted(pool, key=lambda e: -(e.dpr / max(e.hp, 1.0)))[:2]
WEAPON.targets = _wtargets

def _stride(st, h, e):
    h.fl['strides'] = h.fl.get('strides', 0) + 1
    h.engaged = True
    if h.kpool: hgain(h, 'K', h.stride_gain, h.Kmax)
STRIDE = Spell('Stride', None, 0, 1, run=_stride, dmg=False)
STRIDE.extra = lambda st, h: (not h.engaged) or (h.kpool and h.fl.get('strides', 0) < 2)

# ================================================================ Kinetic (tiers 1-5)
def coll_p(st, e):
    if e.p('pinned') >= 0.5: return 0.0
    return min(0.95, st.sc['p_coll'] + 0.25 * e.p('buoyant'))

def heavy_n(e, n):  # Heavy doubles collision dice
    return n * (1 + e.p('heavy'))

def _push(st, h, e):
    w = roll(st, h.fin, e)
    pc = gw(st, coll_p(st, e))
    damage(st, e, scale(w, pc), [(heavy_n(e, 2), 6)], h.mig, 'phys')
    addc(st, e, 'displaced', onhit(w))
S('Push', 'kin', 1, 2, mana=1, K=4, tgt='M', run=_push)

def _mstrike(st, h, e):
    k = h.K + 0  # already paid min 3 below; spend all
    h.K = 0
    w = roll(st, h.fin, e)
    damage(st, e, w, [(1, 8), (k // 3 if not st.ev else k / 3, 4)], h.mig, 'phys')
    if k >= 5: h.c['charged'] = 1.0; h.d['charged'] = 2
S('Momentum Strike', 'kin', 1, 2, mana=1, tgt='M', extra=lambda st, h: h.K >= 3, run=_mstrike)

S('Fling', 'kin', 2, 2, mana=1, K=2, tgt='E',
  run=lambda st, h, e: damage(st, e, roll(st, h.fin, e, True), [(1, 6)], h.mig, 'phys'))
S('Arrest', 'kin', 2, 1, mana=1, K=3, tgt='M', dmg=False,
  run=lambda st, h, e: addc(st, e, 'arrested', onhit(roll(st, h.fin, e))))
S('Deflect', 'kin', 2, 0, mana=1, K=2, react=True, dmg=False)

def _assist(v):
    def f(st, h, e):
        st.dealt += v; st.party['assist'] = st.party.get('assist', 0) + v
    return f
S('Accelerate', 'kin', 3, 1, mana=1, K=2, run=_assist(2.2), dmg=False)
S('Brace', 'kin', 3, 1, mana=1, run=lambda st, h, e: h.fl.__setitem__('brace', 1), dmg=False,
  extra=lambda st, h: h.engaged and not h.fl.get('brace'))

def _swing(st, h, e):
    w = roll(st, h.fin, e)
    slick = max(e.p('oil') if False else e.on.get('oil', 0), e.on.get('ice', 0))
    pc = gw(st, slick * coll_p(st, e))
    damage(st, e, scale(w, pc), [(heavy_n(e, 1), 6)], h.mig, 'phys')
S('Swing', 'kin', 3, 2, mana=1, K=3, tgt='M', run=_swing)

def _sweep(st, h, e):
    for t in area(st, 'adj'):
        damage(st, t, roll(st, h.fin, t), [(1, 8)], h.mig, 'phys')
S('Sweep', 'kin', 4, 3, mana=2, K=4, extra=lambda st, h: h.engaged, run=_sweep)

def _rico(st, h, e):
    w = roll(st, h.fin, e, True)
    damage(st, e, w, [(1, 6)], h.mig, 'phys')
    others = [t for t in area(st, 'r3') if t is not e]
    if others:
        t = others[0]
        damage(st, t, roll(st, h.fin, t, True, need=onhit(w)), [(1, 6)], h.mig, 'phys')
S('Ricochet', 'kin', 4, 2, mana=2, K=3, tgt='E', run=_rico)
S('Launch', 'kin', 4, 2, mana=2, K=4, run=_assist(2.1), dmg=False)

def _friction(h, spent):
    if spent >= 5: h.c['charged'] = 1.0; h.d['charged'] = 2

def _shockwave(st, h, e):
    for t in area(st, 'adj'):
        w = roll(st, h.fin, t)
        pc = gw(st, coll_p(st, t))
        damage(st, t, scale(w, pc), [(heavy_n(t, 2), 6)], h.mig, 'phys')
        addc(st, t, 'displaced', onhit(w))
    friendly(st, n_allies(st, 'ally_adj') * st.sc['p_coll'], h.fin, [(2, 6)], h.mig)
    _friction(h, 5)
S('Shockwave', 'kin', 5, 3, mana=2, K=5, extra=lambda st, h: h.engaged, run=_shockwave)

def _jugg(st, h, e):
    for t in area(st, 'line6'):
        w = roll(st, h.fin, t)
        damage(st, t, w, [(2, 6)], h.mig, 'phys')
        pc = gw(st, coll_p(st, t))
        damage(st, t, scale(w, pc), [(heavy_n(t, 1), 6)], h.mig, 'phys')
    h.engaged = True
    _friction(h, 6)
S('Juggernaut', 'kin', 5, 3, mana=3, K=6, run=_jugg)

def _overdrive(st, h, e):
    h.K = h.Kmax; h.c['charged'] = 1.0; h.d['charged'] = 2
S('Overdrive', 'kin', 5, 1, mana=3, run=_overdrive, dmg=False, extra=lambda st, h: h.K <= h.Kmax - 4)

# ================================================================ Gravity (A-I..A-III = 6..8)
def _weigh(st, h, e):
    for t in area(st, 'r1'):
        w = roll(st, h.fin, t, True)
        damage(st, t, w, [(2, 6)], h.mig, 'phys')
        addc(st, t, 'heavy', onhit(w)); remc(st, t, 'buoyant', onhit(w))
S('Weigh Down', 'grav', 6, 3, mana=2, K=4, run=_weigh)

def _lighten(st, h, e):
    mem = {}
    for t in area(st, 'r2'):
        addc(st, t, 'buoyant', 1.0); remc(st, t, 'heavy', 1.0); mem[t.i] = 1.0
    st.zones.append(Zone('lighten', 2, mem))
S('Lighten', 'grav', 6, 2, mana=1, K=3, run=_lighten, dmg=False)
S('Anchor', 'grav', 6, 0, mana=1, K=3, react=True, dmg=False)

def _gpull(st, h, e):
    for t in area(st, 'r2'):
        w = roll(st, h.fin, t, True)
        pc = gw(st, min(0.9, coll_p(st, t) + 0.15))
        damage(st, t, scale(w, pc), [(heavy_n(t, 2), 6)], h.mig, 'phys')
    st.cluster = min(2, st.cluster + 1)
S('Gravitic Pull', 'grav', 7, 3, mana=3, K=5, run=_gpull)

def _press(st, h, e):
    mem = {}
    for t in area(st, 'r2'):
        remc(st, t, 'levitated', 1.0); remc(st, t, 'buoyant', 1.0); mem[t.i] = 1.0
    st.zones.append(Zone('press', 2, mem))
S('Press', 'grav', 7, 2, mana=2, K=3, run=_press, dmg=False)

def _crush(st, h, e):
    for t in area(st, 'r1'):
        w = roll(st, h.fin, t, True)
        damage(st, t, w, [(3 + t.p('heavy'), 6)], h.mig, 'phys')
        pf = t.p('frostbite')
        if pf > 0:
            damage(st, t, scale(w, pf), [(1, 6)], 0, 'phys')
            remc(st, t, 'frostbite', onhit(w))
        addc(st, t, 'pinned', onhit(w))
S('Crush', 'grav', 7, 3, mana=4, K=5, run=_crush)

def _levitate(st, h, e):
    for t in area(st, 'r2'):
        if any(z.kind == 'press' and t.i in z.mem for z in st.zones): continue
        w = roll(st, h.fin, t, True)
        addc(st, t, 'levitated', onhit(w))
        if onhit(w) > 0: t.d['levitated'] = st.rnd + 1
S('Levitate', 'grav', 8, 2, mana=3, K=4, run=_levitate, dmg=False)

def _drop(st, h, e):
    landed = 0.0
    for t in alive(st):
        p = t.p('levitated')
        if p <= 0: continue
        damage(st, t, scale(AUTO, p) if st.ev else AUTO, [(3 + 2 * t.p('heavy'), 6)], h.mig, 'phys')
        remc(st, t, 'levitated', 1.0)
        landed += p
    if landed > 0:
        near = [t for t in area(st, 'r1') if t.p('levitated') < 0.5][:max(0, int(round(landed)))]
        for t in near:
            damage(st, t, roll(st, h.fin, t), [(1, 6)], h.mig, 'phys')
S('Drop', 'grav', 8, 2, mana=2, K=2, run=_drop,
  extra=lambda st, h: any(t.p('levitated') >= (0.3 if st.ev else 0.5) for t in alive(st)))

def _well(st, h, e):
    mem = {}
    for t in area(st, 'r3'):
        w = roll(st, h.fin, t, True)
        damage(st, t, w, [(2, 6)], h.mig, 'phys')
        mem[t.i] = 1.0
    friendly(st, n_allies(st, 'ally_r3'), h.fin, [(2, 6)], h.mig)
    st.zones.append(Zone('well', 2, mem))
    st.cluster = min(2, st.cluster + 1)
S('Gravity Well', 'grav', 8, 3, mana=4, K=7, run=_well)

# ================================================================ Thermal
def _icegrasp(st, h, e):
    w = roll(st, h.int, e)
    damage(st, e, w, [(1, 8)], h.mig, 'ice')
    chill(st, e, onhit(w))
    hgain(h, 'H', 3 * onhit(w) + w[2], h.Hmax)
S('Ice Grasp', 'therm', 1, 2, mana=1, tgt='M', run=_icegrasp)
S('Frost Tip', 'therm', 1, 1, mana=1, run=lambda st, h, e: h.fl.__setitem__('ft', 1), dmg=False,
  extra=lambda st, h: not h.weapon[2] and not h.fl.get('ft'))

def _firebolt(st, h, e):
    w = roll(st, h.int, e, True)
    damage(st, e, w, [(1, 8)], h.mig, 'fire')
    heat(st, e, onhit(w))
S('Fire Bolt', 'therm', 1, 2, mana=1, H=1, tgt='E', run=_firebolt)
S('Kindle', 'therm', 2, 2, mana=1, H=1, tgt='E', dmg=False,
  run=lambda st, h, e: heat(st, e, onhit(roll(st, h.int, e, True))))

def _siphon(st, h, e):
    po, ps = e.p('overheated'), e.p('scorched')
    remc(st, e, 'overheated', 1.0); remc(st, e, 'scorched', 1.0)
    hgain(h, 'H', 3 * po + 2 * ps * (1 - po), h.Hmax)
def _siph_t(st, h):
    thr = 0.3 if st.ev else 0.5
    return [e for e in alive(st) if max(e.p('overheated'), e.p('scorched')) >= thr][:1]
s = S('Siphon Heat', 'therm', 2, 1, mana=1, tgt='E', run=_siphon, dmg=False); s.targets = _siph_t
S('Cryo Snap', 'therm', 2, 0, mana=1, react=True, dmg=False)

def _shatter(st, h, e):
    w = roll(st, h.int, e, need=e.p('frostbite'))
    damage(st, e, w, [(3, 6)], h.mig, 'ice')
    remc(st, e, 'frostbite', onhit(w) / max(e.p('frostbite'), 1e-9) if st.ev else onhit(w))
    hgain(h, 'H', 2, h.Hmax)
S('Shatter', 'therm', 3, 2, mana=2, tgt='M', need='frostbite', run=_shatter)

def _detonate(st, h, e):
    w = roll(st, h.int, e, True, need=e.p('overheated'))
    damage(st, e, w, [(3, 6)], h.mig, 'fire')
    remc(st, e, 'overheated', onhit(w) / max(e.p('overheated'), 1e-9) if st.ev else onhit(w))
S('Detonate', 'therm', 3, 2, mana=2, H=2, tgt='E', need='overheated', run=_detonate)
S('Searing Weapon', 'therm', 3, 1, mana=1, H=2, run=lambda st, h, e: h.fl.__setitem__('sw', 1), dmg=False,
  extra=lambda st, h: not h.fl.get('sw') and h.attacks == 0)

def _cone(st, h, e):
    g = 0
    for t in area(st, 'cone3'):
        w = roll(st, h.int, t)
        damage(st, t, w, [(1, 6)], h.mig, 'ice')
        chill(st, t, onhit(w)); g += onhit(w) + w[2]   # a Graze gains the full Heat
    hgain(h, 'H', 2 + min(4, g), h.Hmax)
S('Endothermic Cone', 'therm', 4, 3, mana=3, run=_cone)

def _ignite(st, t, w):
    po = t.on.get('oil', 0) * w
    if po > 0:
        t.on['burning'] = max(t.on.get('burning', 0), po); t.od['burning'] = 2

def _flashpoint(st, h, e):
    boiled = 0
    for t in area(st, 'r2'):
        w = roll(st, h.int, t, True)
        damage(st, t, w, [(3, 6)], h.mig, 'fire')
        heat(st, t, onhit(w))
        _ignite(st, t, 1.0)
        if boiled < 2 and t.on.get('water', 0) > 0:
            t.on['steam'] = t.on['water']; t.od['steam'] = 2; boiled += 1
    friendly(st, n_allies(st, 'ally_r2'), h.int, [(3, 6)], h.mig)
S('Flashpoint', 'therm', 4, 3, mana=3, H=5, run=_flashpoint)

def _flameline(st, h, e):
    for t in area(st, 'line4'):
        damage(st, t, AUTO, [(1, 4)], 0, 'fire'); heat(st, t, 1.0)
        t.on['fline'] = 1.0; t.od['fline'] = 2      # one more burn at most (twice per unit)
S('Flame Line', 'therm', 4, 2, mana=2, H=3, run=_flameline)

def _inferno(st, h, e):
    for t in area(st, 'r1'):
        w = roll(st, h.int, t, True)
        damage(st, t, w, [(3, 6)], h.mig, 'fire')
        heat(st, t, onhit(w))
        t.on['burning'] = 1.0; t.od['burning'] = 2
    friendly(st, n_allies(st, 'ally_r1'), h.int, [(3, 6)], h.mig)
S('Inferno', 'therm', 5, 3, mana=4, H=6, run=_inferno)

def _azero(st, h, e):
    w = roll(st, h.int, e, True)
    damage(st, e, w, [(2, 8)], h.mig, 'ice')
    chill(st, e, onhit(w))
    hgain(h, 'H', 2 * (onhit(w) + w[2]), h.Hmax)   # a Graze gains the full Heat
S('Absolute Zero', 'therm', 5, 2, mana=4, tgt='E', run=_azero)

def _nova(st, h, e):
    g = 0
    for t in area(st, 'r2'):
        w = roll(st, h.int, t)
        damage(st, t, w, [(2, 6)], h.mig, 'ice')
        chill(st, t, onhit(w)); g += onhit(w) + w[2]
    friendly(st, n_allies(st, 'ally_r2'), h.int, [(2, 6)], h.mig)   # centred on the caster: allies close by
    hgain(h, 'H', 2 + min(4, g), h.Hmax)
S('Frost Nova', 'therm', 5, 3, mana=4, extra=lambda st, h: h.engaged, run=_nova)

# ================================================================ Atmosphere
def _condense(st, h, e):
    for t in area(st, 'r2'):
        t.on['water'] = 1.0
    hgain(h, 'H', 3, h.Hmax)
S('Condense', 'atmo', 6, 2, mana=2, run=_condense, dmg=False)

def _wetcell(t): return 1 - (1 - t.on.get('water', 0)) * (1 - t.on.get('ice', 0))
def _vaporize(st, h, e):
    for t in area(st, 'r2'):
        p = _wetcell(t)
        if p <= 0: continue
        w = roll(st, h.int, t, True, need=p)
        damage(st, t, w, [(2, 6)], h.mig, 'fire')
        heat(st, t, onhit(w))
        t.on['water'] = 0.0 if not st.sc['water'] else t.on.get('water', 0) * (1 - p)
        t.on['ice'] = 0.0
        t.on['steam'] = max(t.on.get('steam', 0), p); t.od['steam'] = 2
S('Vaporize', 'atmo', 6, 3, mana=2, H=2, run=_vaporize,
  extra=lambda st, h: sum(_wetcell(t) for t in area(st, 'r2')) >= (0.5 if st.ev else 1))
S('Slipstream', 'atmo', 6, 2, mana=2, H=2, run=lambda st, h, e: None, dmg=False, extra=lambda st, h: False)

def _rime(st, h, e):
    cells = 0.0
    for t in area(st, 'r2'):
        w = roll(st, h.int, t, True)
        chill(st, t, onhit(w))
        pw = t.on.get('water', 0)
        if pw > 0:
            t.on['ice'] = max(t.on.get('ice', 0), pw); t.od['ice'] = 2; cells += 3 * pw
    hgain(h, 'H', min(6, cells), h.Hmax)
S('Rime', 'atmo', 7, 3, mana=3, run=_rime)
S('Wind', 'atmo', 7, 2, mana=2, H=2, run=lambda st, h, e: None, dmg=False, extra=lambda st, h: False)
S('Quench', 'atmo', 7, 0, mana=1, react=True, dmg=False)

def _cyclone(st, h, e):
    # a whirlwind (Rulebook §13): pulled 1 toward the centre on a Hit (1d6 + Might), again each round end
    mem = {}
    for t in area(st, 'r2'):
        w = roll(st, h.int, t, True)
        damage(st, t, w, [(1, 6)], h.mig, 'phys')
        mem[t.i] = 1.0
    friendly(st, n_allies(st, 'ally_r2'), h.int, [(1, 6)], h.mig)
    st.zones.append(Zone('cyclone', 3, mem))
    st.cluster = min(2, st.cluster + 1)
S('Cyclone', 'atmo', 8, 3, mana=3, H=4, run=_cyclone)

def _heatwave(st, h, e):
    mem = {}
    for t in area(st, 'r3'):
        heat(st, t, onhit(roll(st, h.int, t, True)))
        t.on['water'] = 0.0; t.on['ice'] = 0.0; _ignite(st, t, 1.0); mem[t.i] = 1.0
    st.zones.append(Zone('heatwave', 3, mem))
S('Heat Wave', 'atmo', 8, 3, mana=3, H=4, run=_heatwave)

def _tempest(st, h, e):
    mem = {}
    for t in area(st, 'r3'):
        w = roll(st, h.int, t, True)
        damage(st, t, w, [(3, 6)], h.mig, 'phys')
        addc(st, t, 'wet', onhit(w)); addc(st, t, 'charged', onhit(w)); mem[t.i] = 1.0
    friendly(st, n_allies(st, 'ally_r3'), h.int, [(3, 6)], h.mig)
    st.zones.append(Zone('tempest', 3, mem))
S('Tempest', 'atmo', 8, 3, mana=4, H=5, run=_tempest)

# ================================================================ Electric
def _spark(st, h, e):
    w = roll(st, h.int, e, True)
    damage(st, e, w, [(1, 6)], h.mig, 'elec'); addc(st, e, 'charged', onhit(w))
S('Spark', 'elec', 1, 2, mana=1, tgt='E', run=_spark)
def _shock(st, h, e):
    w = roll(st, h.int, e)
    damage(st, e, w, [(1, 8)], h.mig, 'elec'); addc(st, e, 'charged', onhit(w))
S('Shock', 'elec', 1, 2, mana=1, tgt='M', run=_shock)
S('Static Charge', 'elec', 1, 1, mana=1, run=lambda st, h, e: h.fl.__setitem__('stc', 1), dmg=False,
  extra=lambda st, h: not h.fl.get('stc') and h.attacks == 0)

def _fork(st, h, e):
    for t in alive(st)[:min(2, st.sc['pair'])]:
        w = roll(st, h.int, t, True)
        damage(st, t, w, [(1, 6)], h.mig, 'elec'); addc(st, t, 'charged', onhit(w))
S('Forked Spark', 'elec', 2, 2, mana=2, run=_fork, extra=lambda st, h: len(alive(st)) >= 2 and st.sc['pair'] >= 2)
S('Arc Step', 'elec', 2, 1, mana=1, run=lambda st, h, e: None, dmg=False, extra=lambda st, h: False)
S('Jolt', 'elec', 2, 0, mana=1, react=True, dmg=False)

def _arc(st, h, e):
    w = roll(st, h.int, e, True)
    damage(st, e, w, [(2, 6)], h.mig, 'elec'); ground(st, e, onhit(w))
    cont = onhit(w)
    sup = h.fl.get('sup', 0) > 0
    pool = [t for t in area(st, 'chain') + area(st, 'r1') if t is not e]
    seen, cand = set(), []
    for t in pool:
        if t.i not in seen: seen.add(t.i); cand.append(t)
    cand.sort(key=lambda t: -conductive(t))
    first = True
    for t in cand[:3 + (1 if sup else 0)]:
        pcnd = conductive(t)
        if pcnd <= 0 or cont <= 0: break
        if not st.ev and pcnd < 0.5: break
        wj = roll(st, h.int, t, need=cont * pcnd if st.ev else 1.0)
        damage(st, t, wj, [(1, 6)] + ([(1, 6)] if sup and first else []), h.mig, 'elec')
        ground(st, t, onhit(wj))
        first = False
        if st.ev: cont = onhit(wj)
        else: cont = 1.0 if onhit(wj) >= 0.5 else 0.0
S('Arc Discharge', 'elec', 3, 3, mana=3, tgt='E', run=_arc)

def _tbolt(st, h, e):
    pc = e.p('charged')
    w = roll(st, h.int, e, True, need=pc)
    damage(st, e, w, [(3, 6)], h.mig, 'elec')
    ground(st, e, onhit(w) / max(pc, 1e-9) if st.ev else onhit(w))
S('Thunderbolt', 'elec', 3, 2, mana=2, tgt='E', need='charged', run=_tbolt)

def _electrify(st, h, e):
    mem = area(st, 'r1')
    if st.sc['water']:
        mem = list({t.i: t for t in mem + [t for t in alive(st) if t.on.get('water', 0) > 0.5]}.values())
    for t in mem:
        t.on['electrified'] = 1.0; t.od['electrified'] = 2
S('Electrify', 'elec', 3, 2, mana=2, run=_electrify)

def _conduit(st, h, e):
    al = sorted(alive(st), key=lambda t: -conductive(t))
    ends = al[:2]
    mids = [t for t in area(st, 'r2') if t not in ends][:max(0, st.sc['conduit'] - 2)]
    for t in ends + mids:
        need = conductive(t) if t in ends else 1.0
        w = roll(st, h.int, t, True, need=need if st.ev else 1.0)
        damage(st, t, w, [(1, 8)], h.mig, 'elec'); ground(st, t, onhit(w))
    friendly(st, n_allies(st, 'ally_line'), h.int, [(1, 8)], h.mig)
S('Conduit Line', 'elec', 4, 3, mana=2, run=_conduit,
  extra=lambda st, h: len(alive(st)) >= 2 and sum(sorted((conductive(t) for t in alive(st)), reverse=True)[:2]) >= (1.0 if st.ev else 2))

def _maura_apply(st, h):
    h.c['charged'] = 1.0; h.d['charged'] = 2
    for t in area(st, 'near'): addc(st, t, 'charged', 1.0)
def _maura(st, h, e):
    h.fl['maura'] = 2; _maura_apply(st, h)
S('Magnetic Aura', 'elec', 4, 2, mana=2, run=_maura, dmg=False, extra=lambda st, h: not h.fl.get('maura'))

def _ball(st, h, e):
    st.zones.append(Zone('ball', 2, {}))
S('Ball Lightning', 'elec', 4, 2, mana=3, run=_ball)

def _grid(st, h, e):
    for t in alive(st):
        p = conductive(t)
        if p <= 0: continue
        w = roll(st, h.int, t, True, need=p)
        damage(st, t, w, [(2, 6)], h.mig, 'elec'); ground(st, t, onhit(w))
S('Grid Collapse', 'elec', 5, 3, mana=4, run=_grid,
  extra=lambda st, h: sum(conductive(t) for t in alive(st)) >= (0.8 if st.ev else 1))
S('Superconductor', 'elec', 5, 2, mana=3, run=lambda st, h, e: h.fl.__setitem__('sup', 2), dmg=False,
  extra=lambda st, h: not h.fl.get('sup'))

def _paralyze(st, h, e):
    pc = e.p('charged')
    w = roll(st, h.int, e, True, need=pc)
    addc(st, e, 'stunned', onhit(w))
    ground(st, e, onhit(w) / max(pc, 1e-9) if st.ev else onhit(w))
S('Paralyze', 'elec', 5, 3, mana=3, draw=1, tch=True, tgt='E', need='charged', run=_paralyze, dmg=False)

# ================================================================ Waves
def _flare(st, h, e):
    pc = e.p('charged')
    for t in [e] + [t for t in area(st, 'r2') if t is not e]:
        addc(st, t, 'dazzled', onhit(roll(st, h.int, t, True, need=pc if st.ev else 1.0)))
    remc(st, e, 'charged', 1.0)
S('Flare', 'waves', 6, 2, mana=1, tch=True, tgt='E', need='charged', run=_flare, dmg=False)

def _selfcharge(h):
    h.c['charged'] = 1.0; h.d['charged'] = 2
def _bend(st, h, e):
    _selfcharge(h); st.party['veil'] = 1
S('Bend Light', 'waves', 6, 2, mana=2, run=_bend, dmg=False, extra=lambda st, h: not st.party.get('veil'))

def _pulse(st, h, e):
    for t in area(st, 'near3'):
        w = roll(st, h.int, t)
        damage(st, t, w, [(1, 6)], h.mig, 'phys')
    friendly(st, n_allies(st, 'ally_self'), h.int, [(1, 6)], h.mig)
S('Resonant Pulse', 'waves', 6, 3, mana=2, draw=1, run=_pulse, drawarea='near3')

def _beam(st, h, e):
    for t in area(st, 'line8'):
        w = roll(st, h.int, t, True)
        damage(st, t, w, [(2 + t.p('dazzled'), 6)], h.mig, 'lum')
        addc(st, t, 'dazzled', onhit(w)); heat(st, t, onhit(w))
    friendly(st, n_allies(st, 'ally_line'), h.int, [(2, 6)], h.mig)
S('Searing Beam', 'waves', 7, 3, mana=3, draw=1, run=_beam, drawarea='line8')

def _clap(st, h, e):
    for t in area(st, 'r2'):
        w = roll(st, h.int, t, True)
        damage(st, t, w, [(2, 6)], h.mig, 'phys'); addc(st, t, 'silenced', onhit(w))
    friendly(st, n_allies(st, 'ally_r2'), h.int, [(2, 6)], h.mig)
S('Thunderclap', 'waves', 7, 3, mana=3, draw=1, run=_clap, drawarea='r2')
S('Mirage', 'waves', 7, 0, mana=1, draw=1, react=True, dmg=False)

def _shroud(st, h, e):
    _selfcharge(h)
    st.zones.append(Zone('dark', 3, {t.i: 1.0 for t in st.en if t.kind != 'melee'}))
S('Shroud', 'waves', 8, 2, mana=4, run=_shroud, dmg=False,
  extra=lambda st, h: not any(z.kind == 'dark' for z in st.zones) and any(t.kind != 'melee' for t in alive(st)))

def _hush(st, h, e):
    _selfcharge(h)
    st.zones.append(Zone('hush', 3, {t.i: 1.0 for t in area(st, 'r3')}))
S('Hush', 'waves', 8, 3, mana=4, run=_hush, dmg=False,
  extra=lambda st, h: any(t.kind == 'caster' for t in area(st, 'r3')) and not any(z.kind == 'hush' for z in st.zones))

def _flash(st, h, e):
    pc = e.p('charged')
    for t in [e] + [t for t in area(st, 'r3') if t is not e]:
        w = roll(st, h.int, t, True, need=pc if st.ev else 1.0)
        damage(st, t, w, [(2, 6)], h.mig, 'lum'); addc(st, t, 'blind', onhit(w))
    remc(st, e, 'charged', 1.0)
    friendly(st, n_allies(st, 'ally_r3') * pc, h.int, [(2, 6)], h.mig)
S('Blinding Flash', 'waves', 8, 3, mana=4, draw=1, tch=True, tgt='E', need='charged', run=_flash, drawarea='r3')

# ================================================================ Chemistry
def _acid(st, h, e):
    w = roll(st, h.int, e, True)
    damage(st, e, w, [(1, 6)], h.mig, 'chem'); addc(st, e, 'corroded', onhit(w))
S('Acid Flask', 'chem', 1, 2, mana=1, cat=1, tgt='E', run=_acid)
S('Purge', 'chem', 1, 1, mana=1, sol=1, run=lambda st, h, e: None, dmg=False, extra=lambda st, h: False)

def _heal(st, amt):
    room = max(0.0, st.taken - st.healed)
    st.healed += min(room, amt)
def _tinct(st, h, e): _heal(st, dsum(st, 1, 4) + h.mig)
S('Tincture', 'chem', 1, 2, mana=2, pre=1, run=_tinct, dmg=False, extra=lambda st, h: st.taken - st.healed > 5)

def _oil(st, h, e):
    for t in area(st, 'r1')[:2]: t.on['oil'] = 1.0
S('Oil Slick', 'chem', 2, 2, mana=1, cat=1, run=_oil, dmg=False)
S('Venom Coating', 'chem', 2, 1, mana=1, sol=1, run=lambda st, h, e: h.fl.__setitem__('ven', 1), dmg=False,
  extra=lambda st, h: not h.fl.get('ven') and h.attacks == 0)
S('Mineral Crust', 'chem', 2, 1, mana=1, pre=1, run=lambda st, h, e: st.party.__setitem__('hard', 1), dmg=False,
  extra=lambda st, h: not st.party.get('hard'))

def _dissolve(st, h, e):
    pc = e.p('corroded')
    w = roll(st, h.int, e, need=pc)
    damage(st, e, w, [(3, 6)], h.mig, 'chem')
    remc(st, e, 'corroded', onhit(w) / max(pc, 1e-9) if st.ev else onhit(w))
S('Dissolve', 'chem', 3, 2, mana=2, tgt='M', need='corroded', run=_dissolve)

def _cryst_tok(st, h):
    near_ice = h.engaged and any(t.on.get('ice', 0) >= 0.5 for t in area(st, 'adj'))
    return 1 if (h.p('chilled') >= 0.5 or near_ice) else 3
S('Crystallize', 'chem', 3, _cryst_tok, run=lambda st, h, e: hgain(h, 'pre', 1, 3), dmg=False, extra=lambda st, h: h.pre < 3)
S('Reactive Salve', 'chem', 3, 0, mana=1, pre=1, react=True, dmg=False)

def _quick(st, h, e):
    for t in area(st, 'r1'):
        w = roll(st, h.int, t, True)
        damage(st, t, w, [(1, 6)], h.mig, 'chem')
        pw = t.p('wet')
        if pw > 0:
            damage(st, t, scale(w, pw), [(1, 6)], 0, 'fire'); heat(st, t, onhit(w) * pw)
        if not st.sc['water']: t.on['water'] = 0.0
        _ignite(st, t, 1.0)
    friendly(st, n_allies(st, 'ally_r1'), h.int, [(1, 6)], h.mig)
S('Quicklime', 'chem', 4, 3, mana=2, cat=1, run=_quick)

def _distill_ok(st, h):
    if not h.engaged or h.sol >= 3: return False
    return any(t.p('poisoned') >= 0.5 or t.on.get('water', 0) >= 0.5 for t in area(st, 'adj')) or \
        any(z.kind == 'toxic' for z in st.zones)
S('Distill', 'chem', 4, 2, mana=1, run=lambda st, h, e: hgain(h, 'sol', 1, 3), dmg=False, extra=_distill_ok)
def _refine_mana(st, h):
    hot = h.engaged and any(max(t.p('scorched'), t.p('overheated'), t.on.get('burning', 0)) >= 0.5 for t in area(st, 'adj'))
    return 1 if hot else 3
S('Refine', 'chem', 4, 1, mana=_refine_mana, run=lambda st, h, e: hgain(h, 'cat', 1, 3), dmg=False,
  extra=lambda st, h: h.cat < 3)

def _toxic(st, h, e):
    st.zones.append(Zone('toxic', 3, {t.i: 1.0 for t in area(st, 'r1')}))
S('Toxic Cloud', 'chem', 5, 2, mana=2, sol=2, run=_toxic)

def _chainr(st, h, e):
    mem = area(st, 'r2')
    pp = max([t.p('poisoned') for t in mem] + [0]); pk = max([t.p('corroded') for t in mem] + [0])
    for t in mem:
        w = roll(st, h.int, t, True)
        damage(st, t, w, [(1, 6)], h.mig, 'chem')
        addc(st, t, 'poisoned', onhit(w) * pp); addc(st, t, 'corroded', onhit(w) * pk)
S('Chain Reaction', 'chem', 5, 3, mana=3, cat=2, run=_chainr)
def _panacea(st, h, e):
    for _ in range(1 + int(round(st.sc.get('ally_self', 1)))): _heal(st, dsum(st, 1, 6) + h.mig)
S('Panacea', 'chem', 5, 3, mana=3, pre=2, run=_panacea, dmg=False, extra=lambda st, h: st.taken - st.healed > 8)

# ================================================================ Transmutation
def _field_under(st, key):
    return sum(t.on.get(key, 0) for t in area(st, 'r2'))
def _tm_ice(st, h, e):
    for t in area(st, 'r2'):
        pw = t.on.get('water', 0)
        if pw > 0: t.on['ice'] = pw; t.od['ice'] = 2
S('Transmute (ice)', 'trans', 6, 2, mana=2, run=_tm_ice, dmg=False, family='Transmute',
  extra=lambda st, h: _field_under(st, 'water') >= 0.5)
def _tm_oil(st, h, e):
    for t in area(st, 'r2'):
        pw = t.on.get('water', 0)
        if pw > 0: t.on['oil'] = pw; t.on['water'] = 0.0 if not st.sc['water'] else pw
S('Transmute (oil)', 'trans', 6, 2, mana=2, run=_tm_oil, dmg=False, family='Transmute',
  extra=lambda st, h: _field_under(st, 'water') >= 0.5)

def _has_field(st):
    return st.sc['water'] or st.sc['oil'] or any(t.on.get('oil', 0) + t.on.get('water', 0) >= 0.5 for t in st.en)
def _tp(kind):
    def f(st, h, e):
        for t in area(st, 'r2')[:3]: t.on[kind] = 1.0
    return f
S('Transpose (oil)', 'trans', 6, 2, mana=2, sol=1, run=_tp('oil'), dmg=False, family='Transpose', extra=lambda st, h: _has_field(st))
S('Transpose (water)', 'trans', 6, 2, mana=2, sol=1, run=_tp('water'), dmg=False, family='Transpose', extra=lambda st, h: _has_field(st))

def _chemstates(st, t):
    return 1 - (1 - t.p('corroded')) * (1 - t.p('unstable'))
def _fixation(st, h, e):
    removed = 0.0
    for t in area(st, 'r2'):
        p = _chemstates(st, t)
        if p > 0:
            w = roll(st, h.int, t, True, need=p)
            damage(st, t, w, [(2, 6)], h.mig, 'chem')
            remc(st, t, 'corroded', onhit(w) / max(p, 1e-9) if st.ev else onhit(w))
            remc(st, t, 'unstable', onhit(w) / max(p, 1e-9) if st.ev else onhit(w))
            removed += onhit(w)
        po = t.on.get('oil', 0)
        if po > 0: t.on['oil'] = 0.0; removed += po
    for z in list(st.zones):
        if z.kind == 'toxic': st.zones.remove(z); removed += 1
    hgain(h, 'pre', min(2, removed // 2 if not st.ev else removed / 2), 3)
S('Fixation', 'trans', 6, 3, mana=3, run=_fixation,
  extra=lambda st, h: sum(_chemstates(st, t) for t in area(st, 'r2')) >= (0.5 if st.ev else 1))
S('Exchange', 'trans', 7, 3, mana=3, sol=1, run=lambda st, h, e: None, dmg=False, extra=lambda st, h: False)

def _halflife(st, h, e):
    for t in area(st, 'r1'):
        addc(st, t, 'unstable', onhit(roll(st, h.int, t, True)))
S('Half-Life', 'trans', 7, 3, mana=3, cat=1, run=_halflife)
S('Equivalence', 'trans', 7, 0, mana=2, sol=1, react=True, dmg=False)

def _solidify(st, h, e):
    st.zones.append(Zone('wall', 2, {t.i: 1.0 for t in area(st, 'r2')[:3]}))
S('Solidify', 'trans', 8, 3, mana=4, pre=2, run=_solidify, dmg=False,
  extra=lambda st, h: (_has_field(st) or any(t.on.get('ice', 0) >= .5 for t in st.en)) and not any(z.kind == 'wall' for z in st.zones))
S('Permute', 'trans', 8, 2, mana=3, run=lambda st, h, e: None, dmg=False, extra=lambda st, h: False)

def _fission(st, h, e):
    tox = set()
    for z in st.zones:
        if z.kind == 'toxic': tox |= set(z.mem)
    for t in area(st, 'r3'):
        n = t.p('poisoned') + t.p('corroded') + t.p('unstable') + t.on.get('oil', 0) + (1 if t.i in tox else 0)
        w = roll(st, h.int, t, True)
        n = min(2.0, n)
        damage(st, t, w, [(2, 6), (n if st.ev else int(round(n)), 6)], h.mig, 'chem')
        for k in ('poisoned', 'corroded', 'unstable'): remc(st, t, k, 1.0)
        t.on['oil'] = 0.0
    st.zones = [z for z in st.zones if z.kind != 'toxic']
S('Fission', 'trans', 8, 3, mana=5, cat=1, sol=1, run=_fission)

def _shard(n):
    def run(st, h, e):
        s = list(h.shards); s.remove(n); h.shards = tuple(s)
        h.mana = min(h.mmax, h.mana + dsum(st, n, 4))
    return Spell(f'Shard {n}d4', None, 0, 1, run=run, dmg=False, family='Mana Shard',
                 extra=lambda st, h: n in h.shards and h.mana < h.mmax)
SHARDS = [_shard(1), _shard(2), _shard(3)]

SCHOOL_PAIR = {'kin': 'grav', 'therm': 'atmo', 'elec': 'waves', 'chem': 'trans'}
LEVEL_TIER = {1: 1, 2: 2, 3: 3, 5: 4, 6: 5, 7: 6, 9: 7, 11: 8}

def known(school, level, banned=()):
    tier = LEVEL_TIER[level]
    adv = SCHOOL_PAIR[school]
    return [s for s in SP.values()
            if s.name not in banned and s.family not in banned and
            ((s.school == school and s.tier <= tier) or (s.school == adv and s.tier <= tier))]
