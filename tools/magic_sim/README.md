# tools/magic_sim — quick magic simulator (Python)

A fast Monte Carlo sketchpad for magic balance, written while designing Magic v2 (now Rulebook §9–§17). It is **not**
the game: it reimplements the spell rules in Python with abstract geometry, so use it to compare ideas before they go
into the Rulebook, not to prove final numbers. The real-engine simulator that should replace it for balance is planned in
`docs/TODO.md`.

## What it models

* **One hero alone** (one school pair) against 7 scenarios: skirmish, pack, wet pack, elite, casters, late, boss.
* **Geometry is abstract:** each scenario says how many enemies an area catches (radius 1/2/3, lines, cones, adjacency,
  chains), the chance of a collision, water, oil, and allies within 2 (Draw batteries). No grid, no movement value.
* **Enemies** deal a fixed expected damage per round, scaled by their conditions (Stunned, Frostbite, Pinned…), and
  cast no spells.
* **Planner:** every plan within 3 tokens, deduplicated; each scored by this round's damage dealt − taken + healed +
  kill bonus + lasting zones − a Mana price, with a two-turn lookahead (the top plans are evaluated one turn further).
* **Hero levels** 1–11: tiers by Rulebook §9.1, `+1` Mana and `+3` HP per level (Rulebook §3.4). Mana budget "full"
  (pool + the hero's shards) or "half" (a tight fight).
* **Metric:** net value = damage dealt + (damage an idle hero takes − damage taken) + healing.

## Files

| File | What it is |
| ----- | ----- |
| `engine.py` | Dice tables, units, zones, the battle state, damage, heating / chilling (Rulebook §9.6), Draw sources. |
| `spells.py` | Every spell of the eight schools, `known(school, level, banned)`, tier unlock levels. |
| `sim.py` | Heroes, scenarios, enemy phase, reactions, round end, planner, `fight(...)`. |
| `batch.py` | Runs the batch in parallel: `py batch.py main.json` (main sweep) or `py batch.py ban.json ban_spec.json`. |
| `analyze.py` | Report of a main sweep: `py analyze.py main.json > results/main_report.txt`. |
| `banspec.py` | Builds the ban test spec (each school's top 1 and top 2 spells): `py banspec.py main.json ban_spec.json`. |
| `anaban.py` | Report of the ban test (reads `main.json` and `ban.json`): `py anaban.py > results/ban_report.txt`. |
| `results/` | The reports of the last run (2026-12-04, the rules as merged into the Rulebook). |

Run from this folder, with `PYTHONIOENCODING=utf-8` on Windows. The main sweep is about 7,000 fights and takes about
10 minutes on 15 processes; the ban test about 4,000. Result `.json` files are ignored by git.

## Known limits

* Solo hero: no party combos (battery, Wet from Atmosphere feeding lightning, Frostbite for Shatter).
* No positioning: Push, Knockback, Dash Strike, Permute, walls, and Lubrication are undervalued.
* Enemies don't cast and only leave hazards by chance.
* The value of conditions comes from hand-picked multipliers.
* It is a second copy of the rules and can drift from the Rulebook: check a spell's numbers in `spells.py` against the
  Rulebook before trusting a result.
