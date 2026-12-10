"""Abstract combat model for the magic rules (docs/Rulebook.md §9–§17; design principles in §9.10).

One code path runs in two modes:
  ev=True   expectations (outcome weights, average dice, conditions as probabilities) - used by the planner;
  ev=False  sampled dice - used to play the fight.
Geometry is abstract: a scenario says how many enemies an area of each shape catches.
"""
import math, random

R_FIGHT = 5

DUR = dict(charged=2, wet=2, scorched=2, chilled=2, overheated=2, frostbite=2, corroded=2, poisoned=2, brittle=2, supercooled=2,
           slow=2, arrested=1, pinned=1, dazzled=1, blind=1, silenced=1, stunned=1,
           unstable=1, displaced=1)

# ---------------------------------------------------------------- dice
_OP = {}
def op(bonus, df):
    k = (bonus, df)
    r = _OP.get(k)
    if r is None:
        c = h = g = m = 0
        for d in range(1, 21):
            if d == 20: c += 1
            elif d == 1: m += 1
            else:
                t = d + bonus
                if t >= df: h += 1
                elif t >= df - 4: g += 1
                else: m += 1
        r = _OP[k] = (c / 20, h / 20, g / 20, m / 20)
    return r

AUTO = (0.0, 1.0, 0.0, 0.0)
def onhit(w): return w[0] + w[1]
def scale(w, p): return (w[0] * p, w[1] * p, w[2] * p, 1 - (w[0] + w[1] + w[2]) * p)

# ---------------------------------------------------------------- units
class En:
    __slots__ = ('nm', 'hp', 'mx', 'df', 'dpr', 'kind', 'res', 'c', 'd', 'on', 'od', 'i')
    def __init__(self, nm, hp, df, dpr, kind, res=None, i=0):
        self.nm, self.hp, self.mx, self.df, self.dpr, self.kind = nm, float(hp), hp, df, dpr, kind
        self.res = res or {}
        self.c, self.d, self.on, self.od, self.i = {}, {}, {}, {}, i
    def clone(self):
        n = En.__new__(En)
        n.nm, n.hp, n.mx, n.df, n.dpr, n.kind, n.res, n.i = self.nm, self.hp, self.mx, self.df, self.dpr, self.kind, self.res, self.i
        n.c, n.d, n.on, n.od = dict(self.c), dict(self.d), dict(self.on), dict(self.od)
        return n
    def p(self, k): return self.c.get(k, 0.0)

class Hero:
    __slots__ = ('nm', 'school', 'mig', 'fin', 'int', 'mana', 'mmax', 'shards', 'K', 'Kmax', 'H', 'Hmax', 'cat', 'sol', 'pre',
                 'engaged', 'c', 'd', 'react', 'fl', 'attacks', 'weapon', 'kpool', 'hpool', 'cpool', 'spells', 'stride_gain')
    def clone(self):
        n = Hero.__new__(Hero)
        for s in Hero.__slots__: setattr(n, s, getattr(self, s))
        n.c, n.d, n.fl = dict(self.c), dict(self.d), dict(self.fl)
        return n
    def p(self, k): return self.c.get(k, 0.0)

class Zone:
    __slots__ = ('kind', 'rl', 'mem', 'tick', 'new')
    def __init__(self, kind, rl, mem):
        self.kind, self.rl, self.mem, self.tick, self.new = kind, rl, mem, 0.0, True
    def clone(self):
        z = Zone(self.kind, self.rl, dict(self.mem)); z.tick, z.new = self.tick, self.new
        return z

class St:
    __slots__ = ('ev', 'rng', 'sc', 'en', 'h', 'zones', 'rnd', 'dealt', 'taken', 'healed', 'cluster', 'battery',
                 'party', 'ff', 'log')
    def clone(self):
        n = St.__new__(St)
        n.ev, n.rng, n.sc, n.rnd = self.ev, self.rng, self.sc, self.rnd
        n.en = [e.clone() for e in self.en]
        n.h = self.h.clone()
        n.zones = [z.clone() for z in self.zones]
        n.dealt, n.taken, n.healed, n.cluster, n.battery = self.dealt, self.taken, self.healed, self.cluster, self.battery
        n.party, n.ff, n.log = dict(self.party), self.ff, None
        return n

# ---------------------------------------------------------------- helpers
def gw(st, p):
    if st.ev: return p
    return 1.0 if st.rng.random() < p else 0.0

def dsum(st, n, s):
    if st.ev: return n * (s + 1) / 2
    n = int(round(n))
    return sum(st.rng.randint(1, s) for _ in range(n))

def roll(st, bonus, e, ranged=False, need=1.0):
    """Outcome weights (crit, hit, graze, miss), scaled by `need` (probability the prerequisite holds)."""
    pc = e.p('corroded')
    pl = e.p('levitated') if ranged else 0.0
    if st.ev:
        if pc == 0 and pl == 0:
            w = op(bonus, e.df)
        else:
            acc = [0.0, 0.0, 0.0, 0.0]
            for cc, wc in ((0, 1 - pc), (1, pc)):
                for ll, wl in ((0, 1 - pl), (1, pl)):
                    q = wc * wl
                    if q <= 0: continue
                    o = op(bonus + 2 * ll, e.df - 2 * cc)
                    for i in range(4): acc[i] += q * o[i]
            w = tuple(acc)
        return scale(w, need) if need < 1 else w
    if need < 0.5: return (0.0, 0.0, 0.0, 1.0)
    df = e.df - (2 if pc >= 0.5 else 0)
    b = bonus + (2 if pl >= 0.5 else 0)
    d = st.rng.randint(1, 20)
    if d == 20: return (1.0, 0.0, 0.0, 0.0)
    if d == 1: return (0.0, 0.0, 0.0, 1.0)
    t = d + b
    if t >= df: return (0.0, 1.0, 0.0, 0.0)
    if t >= df - 4: return (0.0, 0.0, 1.0, 0.0)
    return (0.0, 0.0, 0.0, 1.0)

def alive(st):
    return [e for e in st.en if e.hp > 0.5] if st.ev else [e for e in st.en if e.hp > 0]

def aw(st, e):
    if not st.ev: return 1.0 if e.hp > 0 else 0.0
    return min(1.0, max(0.0, e.hp) / 4.0)

CLUSTERED = ('r1', 'r2', 'adj', 'chain', 'cone3', 'near3')
def area(st, key):
    al = alive(st)
    k = st.sc[key] + (st.cluster if key in CLUSTERED else 0)
    return al[:max(0, min(len(al), k))]

def n_allies(st, key):
    x = st.sc.get(key, 0.0)
    if st.ev: return x
    n = int(x)
    return n + (1 if st.rng.random() < x - n else 0)

def apply_dmg(st, e, tot):
    if e.hp <= 0 or tot <= 0: return 0.0
    eff = min(e.hp, tot)
    e.hp -= tot
    st.dealt += eff
    return eff

def damage(st, e, w, dice, flat, dtype):
    """dice: list of (n, s). Crit doubles every die, Graze halves (round up, min 1)."""
    if e.hp <= 0: return 0.0
    r = e.res.get(dtype, 0)
    c, h, g, _ = w
    if st.ev:
        avg = sum(n * (s + 1) / 2 for n, s in dice)
        tot = 0.0
        if c: tot += c * max(0.0, 2 * avg + flat - r)
        if h: tot += h * max(0.0, avg + flat - r)
        if g: tot += g * max(0.0, max(1.0, (avg + flat) / 2) - r)
    else:
        if c >= 0.5: tot = max(0, sum(dsum(st, 2 * n, s) for n, s in dice) + flat - r)
        elif h >= 0.5: tot = max(0, sum(dsum(st, n, s) for n, s in dice) + flat - r)
        elif g >= 0.5: tot = max(0, max(1, math.ceil((sum(dsum(st, n, s) for n, s in dice) + flat) / 2)) - r)
        else: tot = 0
    return apply_dmg(st, e, tot)

def friendly(st, nal, bonus, dice, flat, half_graze=True):
    """Damage to allies caught by our own area (ally Defense 14)."""
    if nal <= 0: return
    w = op(bonus, 14)
    avg = sum(n * (s + 1) / 2 for n, s in dice)
    ev = w[0] * (2 * avg + flat) + w[1] * (avg + flat) + w[2] * max(1, (avg + flat) / 2)
    st.taken += ev * nal
    st.ff += ev * nal

def addc(st, e, k, w):
    if w <= 0: return
    if st.ev:
        p = e.c.get(k, 0.0)
        e.c[k] = 1 - (1 - p) * (1 - w)
    else:
        if w < 0.5: return
        e.c[k] = 1.0
    if k != 'levitated':
        e.d[k] = max(e.d.get(k, 0), DUR[k])

def remc(st, e, k, w):
    p = e.c.get(k, 0.0)
    if not p or w <= 0: return
    if st.ev:
        np_ = p * (1 - w)
        if np_ < 1e-3: e.c.pop(k, None); e.d.pop(k, None)
        else: e.c[k] = np_
    elif w >= 0.5:
        e.c.pop(k, None); e.d.pop(k, None)

def hgain(h, attr, amt, cap):
    setattr(h, attr, min(cap, getattr(h, attr) + amt))

def heat(st, e, w):
    """A heating effect with weight w (Magic v2 §5.3)."""
    if w <= 0 or e.hp <= 0: return
    if not st.ev and w < 0.5: return
    s, ch = e.p('scorched'), e.p('chilled')
    none = max(0.0, 1 - s - ch)
    over = s * w
    if over > 0:
        damage(st, e, scale(AUTO, over) if st.ev else AUTO, [(1, 4)], 0, 'fire')
        addc(st, e, 'overheated', over)
    ns = s * (1 - w) + none * w if st.ev else (0.0 if (s >= 0.5 or ch >= 0.5) else 1.0)
    nc = ch * (1 - w) if st.ev else 0.0
    _setp(st, e, 'scorched', ns, ns > s)
    _setp(st, e, 'chilled', nc, False)
    remc(st, e, 'wet', w)

def _chill1(st, e, w):
    if w <= 0 or e.hp <= 0: return
    if not st.ev and w < 0.5: return
    s, ch = e.p('scorched'), e.p('chilled')
    none = max(0.0, 1 - s - ch)
    over = ch * w
    if over > 0:
        damage(st, e, scale(AUTO, over) if st.ev else AUTO, [(1, 4)], 0, 'ice')
        addc(st, e, 'frostbite', over)
    nc = ch * (1 - w) + none * w if st.ev else (0.0 if ch >= 0.5 else (1.0 if s < 0.5 else 0.0))
    ns = s * (1 - w) if st.ev else 0.0
    _setp(st, e, 'chilled', nc, nc > ch)
    _setp(st, e, 'scorched', ns, False)

def chill(st, e, w, times=1):
    pw = e.p('wet')
    _chill1(st, e, w)
    if pw > 0: _chill1(st, e, w * pw)
    if times == 2:
        _chill1(st, e, w)

def _setp(st, e, k, p, refresh):
    if p < 1e-3:
        e.c.pop(k, None); e.d.pop(k, None)
    else:
        e.c[k] = p
        if refresh or k not in e.d: e.d[k] = DUR[k]

def ground(st, e, w_hit):
    p = e.p('charged')
    g = w_hit * p
    if g <= 0: return
    if not st.ev and g < 0.5: return
    remc(st, e, 'charged', w_hit if st.ev else 1)
    heat(st, e, g if st.ev else 1)

def conductive(e):
    return 1 - (1 - e.p('charged')) * (1 - e.p('wet'))

# ---------------------------------------------------------------- Charged sources (Draw)
def draw_sources(st, h, exclude=None, extra=None):
    src = []
    if h.p('charged') > 0: src.append(('h', None, h.p('charged')))
    if st.battery > 0: src.append(('b', None, st.battery))
    units = area(st, 'near')
    if extra:
        ids = {id(e) for e in units}
        units = units + [e for e in extra if id(e) not in ids]
    for e in units:
        if e is not exclude and e.p('charged') > 0: src.append(('e', e, e.p('charged')))
    src.sort(key=lambda x: -x[2])
    return src

def can_draw(st, h, n, exclude=None, extra=None):
    src = draw_sources(st, h, exclude, extra)
    if len(src) < n: return False
    if st.ev: return sum(p for *_, p in src[:n]) >= 0.5 * n
    return all(p >= 0.5 for *_, p in src[:n])

def do_draw(st, h, n, exclude=None, extra=None):
    for kind, e, p in draw_sources(st, h, exclude, extra)[:n]:
        if kind == 'h': h.c.pop('charged', None); h.d.pop('charged', None)
        elif kind == 'b': st.battery = 0.0
        else: remc(st, e, 'charged', 1.0)
