# Project CRPG — a tactical RPG built by directing an AI agent

A turn-based tactical CRPG in **Godot 4.7 with C# / .NET 8**, built by directing an LLM
coding agent (Claude Code), in an engine I had never shipped anything with.

| | |
|---|---|
| **Code** | ~13.5k lines of rules engine (pure C#) · ~10.8k lines of Godot code · ~11.5k lines of tests |
| **Tests** | 705 xUnit tests: rules, full seeded battles, replay determinism, and the docs themselves |
| **Build** | Zero warnings, enforced |
| **Content** | 11 units, 4 heroes, 70+ spells in 8 magic schools, 8 encounters including a boss fight |

---

## 1. Objective

This project tests one question: **can AI-assisted development ("vibe coding") produce a real, playable game with
architecture you'd accept in a professional codebase, in a technology I'm not proficient in?**

The bar was set deliberately high:

- **Not a toy.** A full tactical ruleset: d20 attacks with hits, grazes and criticals; reactions; forced movement and
  collisions; terrain that reacts (water, oil, fire, steam, smoke, darkness); eight magic schools; inventory,
  ammunition and loot; real-time exploration that turns into turn-based combat.
- **Not throwaway code.** Clean layering, a rules engine tested without the engine, one source of truth per fact, and
  documentation that the test suite keeps honest.
- **Not my stack.** Godot's scene system, nodes, signals and resources were new to me. My job was to be the
  **designer, architect and reviewer**: write the rules, define the structure, set the guardrails, and judge the
  output. The agent wrote the code.

What it shows is less "an AI wrote a game" and more **how to set up an LLM so it keeps producing good code as the
project grows**, instead of degrading after the first few thousand lines.

---

## 2. Architecture

### Two layers, one direction

```
┌─────────────────────────────────────────────────────────────┐
│ Godot project (game/)                                       │
│   Menu · Battle controller · Input · Presentation · UI ·    │
│   Data (content resources → Core definitions)               │
└──────────────────────────────┬──────────────────────────────┘
                               │ depends on
┌──────────────────────────────▼──────────────────────────────┐
│ Crpg.Core (src/) — pure C#, NO Godot reference              │
│   Dice · Grid · Units · Abilities · Items · Conditions ·    │
│   Terrain · Magic · Exploration · Battle · AI               │
└──────────────────────────────▲──────────────────────────────┘
                               │ tested by
                    Crpg.Core.Tests (xUnit)
```

- **The rules know nothing about Godot.** `Crpg.Core` is a separate `.csproj` with no Godot SDK, so it can't
  accidentally depend on the engine. The whole game can be played, by AI against AI, inside a unit test.
- **State changes only through commands.** `Validate → Execute`. A rejected command changes nothing and rolls no dice.
  An accepted one returns an ordered list of immutable **events**.
- **One validator** decides what's legal, and previews, the AI and execution all go through it. What the tooltip
  promises is exactly what happens.
- **Visuals only react to events.** The presentation layer animates events at its own pace, so art and timing can
  change without touching a rule.
- **Content is data.** Units, weapons, spells and encounters are Godot `.tres` resources. A new enemy, map or boss
  needs no code. Only a new *kind* of effect does.
- **Deterministic.** Seeded dice: any battle can be replayed exactly with `--seed=N`.

```
src/Crpg.Core/        rules engine (14 folders, each with a README)
game/                 Godot side: Menu, Battle, Input, Presentation, UI, Data
content/              units, weapons, spells, encounters, maps (.tres / .tscn data only)
tests/Crpg.Core.Tests xUnit: rules, scenarios, full battles, docs coverage
docs/                 Rulebook, SpellDesign, PROJECT_SPEC, CODEMAP
addons/crpg_tools/    editor tool that builds sprite animations from exported PNGs
CLAUDE.md             the agent's entry point
```

### Designed so the agent doesn't waste tokens

An LLM's context window is its working memory. Reading the wrong 2,000 lines costs money and also pushes out the
information that matters, and then quality drops. The project is organized so the agent reads **as little as possible,
and always the right thing**:

| Technique | How it works |
|---|---|
| **One short entry point** | [`CLAUDE.md`](CLAUDE.md) (~40 lines) gives the reading order, the commands and the working rules. Nothing else is loaded by default. |
| **A map, not a search** | [`docs/CODEMAP.md`](docs/CODEMAP.md) lists every code folder with its purpose and main type. The agent goes straight to the right folder instead of grepping the repo. |
| **A README per folder** | Every folder documents each public type and member in one line, so the agent can **use** code without opening it. Source files are opened only to change them, and then by line range, not whole files. |
| **Docs that can't rot** | `DocsCoverageTests` **fail the build** if a folder lacks a README, a `.cs` file isn't listed in it, or a folder is missing from the CODEMAP. A broken `§` citation also fails. Docs stay trustworthy, so the agent can rely on them instead of re-reading code. |
| **One source of truth per kind of fact** | [`docs/Rulebook.md`](docs/Rulebook.md) owns the game rules (with a quick-reference table up front). [`docs/PROJECT_SPEC.md`](docs/PROJECT_SPEC.md) owns the technical design and never repeats a rule. Code cites sections (`Rulebook §16`) instead of copying text. Nothing is said twice, so nothing contradicts. |
| **Rules testable without the engine** | Because Core is pure C#, the agent checks its work with `dotnet test` in about a second, not by launching the game. Godot runs are headless, bounded (`--quit-after`) and limited to one per change. |
| **Clear human/agent split** | What only a person can judge (looks, feel, UI flow) is left to me to check by hand, instead of the agent burning time on screenshots. |
| **Guardrails against loops** | Written rules: one small, testable change per task; stop and report after two failed attempts; stop and explain after opening more than ~6 source files; ask with options when the rulebook is unclear. |
| **Persistent memory** | Lessons learned (e.g. "never open a game window in an agent task") are saved once and loaded in every later session, so mistakes aren't repeated. |

The result: a new session can add a spell, an enemy or a UI feature by reading a few hundred lines, and the project's
size doesn't change that.

---

## 3. How to run

**Requirements**
- [Godot 4.7 — .NET edition](https://godotengine.org/download) (the "mono" build; the standard build can't run C#)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

**Play**
1. Clone the repository.
2. Open Godot, choose **Import**, and select `project.godot`.
3. Click **Build** (hammer icon, top right), then **Run Project** (F5).
4. On the start screen, pick **Campaign**, or **Select map** to start at a campaign part (Part 1 - Forest Road, Part 2 -
   Ruined Village, Part 3 - Chapel Crypt) or to open the Sandbox or the Training Ground.

**Controls:** left click to move, attack or cast · right click / Esc to cancel · Space ends the turn · I opens the
inventory · L opens the loot · Tab switches hero while exploring · hovering shows odds, damage and costs before you
commit.

**Developer commands** (from the repository root)
```bash
dotnet build                                                   # must report zero warnings
dotnet test tests/Crpg.Core.Tests/Crpg.Core.Tests.csproj       # 705 tests

# Headless AI-vs-AI battle (no window), e.g. to replay a seed:
<godot-console-exe> --headless --path . --quit-after 30000 -- --encounter=res://content/encounters/sandbox.tres --players-ai --seed=42
```

---

## 4. The game

You lead a party of four heroes, each built on a different branch of physics-based magic, through ambushes, a flooded
ford, a ruined village and a boss arena. Every number the game uses is shown to you **before** you act: hit chance,
damage range, the cost in each resource, and whether a path will provoke an attack.

![Battle: inventory, movement path with an opportunity-attack warning, unit stats and the combat log](sample_images/image1.png)

![Dice tray: every attack and damage roll animates in the center, next to the full combat log](sample_images/image2.png)

![Unit tooltip, action bar grouped by school (Weapon · Kinetic · Gravity), a Stone Pillar raised from the ground](sample_images/image3.png)

### Features

**Combat**
- Turns with three action tokens and a reaction; initiative rolled once per fight.
- d20 attack rolls with **Critical / Hit / Graze / Miss**. A graze still deals half damage, so no turn is wasted.
- Reactions with prompts (deflect a projectile, absorb an impact, raise a shield) and opportunity attacks.
- Forced movement: shoves, slides and pulls, with collision damage against walls and other units.
- An octagonal grid: diagonals cost 1, 2, 1, 2… so distances feel round.

**Magic: eight schools, four pairs, each with its own resource**
- **Kinetic → Gravity:** motion builds charge as you move and strike; spend it to shove, accelerate, lift or pull.
- **Thermal → Flow:** heat and cold build up in the caster's body and overload when pushed too far; water and air
  shape the ground.
- **Electric → Light:** charge enemies, chain lightning between them, blind and hide.
- **Chemistry:** three components (Catalyst, Solvent, Precipitate) refilled by spells that feed on the other schools —
  acid, oil, poison clouds, quicklime, healing tinctures and salves.

**A battlefield that reacts.** Oil ignites, fire spreads through it, water turns to steam, steam blocks ranged shots,
smoke blocks sight. Spells combine across schools.

**Exploration.** A real-time map with patrolling enemies and vision cones. Get seen, or come within range, and combat
starts on the spot, with nearby groups joining in.

**Gear and economy.** Equipment slots, two-handed weapons, ammunition, thrown weapons, healing salves and mana shards.
Defeated enemies drop everything they carried.

**AI.** Enemies score their options by expected value: they weigh damage, kills, friendly fire and hazards, use
reactions and consumables, and pick between melee, ranged and spellcasting.

**Interface.** Portrait turn order, an action bar grouped by school, resource bars, condition chips, a live combat log,
an animated dice tray, an inventory window, terrain tooltips, and a start screen with map selection.

### Content

| Heroes | Enemies | Encounters |
|---|---|---|
| Vanguard (Kinetic + Gravity) · Emberwarden (Thermal + Flow) · Arcwright (Electric + Light) · Alchemist (Chemistry) | Ash-Kin Marauder, Skirmisher and Pyromancer · Crag Hound · Volt-Caller · Tide-Shaper · Elite variants · **Stone Colossus** (boss, 100 HP, Kinetic + Matter) | Campaign: Forest Road · Ruined Village · Chapel Crypt (boss) — then Sandbox · Training Ground |

Art is placeholder pixel art. The architecture keeps visuals swappable, so final art changes no rules.

---

## How it was built

1. **Rules first.** I wrote the design as a rulebook, the single authority. When code and rulebook disagree, the code
   is wrong.
2. **Milestones.** The work went in small, testable steps: grid → battle engine → board → player control → HUD → AI →
   content pipeline → magic → exploration. Each step ended green: zero warnings, all tests passing, docs in sync.
3. **Review.** Each change was reviewed and played by hand. Rule questions were settled in
   the rulebook, not in the code.

Milestones:

| # | Milestone | What it delivered |
|---|---|---|
| M0 | Skeleton | Godot project, Core library, tests, CODEMAP + READMEs, docs coverage. |
| M1 | Core grid | Map, octagonal distance, pathfinding, reachability, line of sight. |
| M2 | Core battle | Dice, units, abilities, `BattleEngine` (initiative, turns, move, attack, defeat, victory); headless battles. |
| M3 | Board view | Tile map, unit views, event player animating moves and attacks; AI vs AI on screen. |
| M4 | Player control | Input modes, move and range highlights, action bar, End Turn, previews. |
| M5 | HUD & feedback | Turn order, unit panel, combat log, floating numbers, projectiles, end screen + restart. |
| M6 | AI | Melee and ranged brains with scenario tests. |
| M7 | Content pipeline | Units, weapons, abilities and encounters as `.tres`; new enemies need no code. |
| M8 | Art pass prep | `SpriteUnitVisual`, placeholder sprites for every unit, visual swap by data. |
| M9 | Inventory & equipment | One weapon in hand, inventory panel, thrown weapons, weapon sprites, AI weapon choice. |
| M10 | Magic framework | Pools, spells as abilities with energy costs, thermal overload, generic conditions, resource bars, grouped action bar. |
| M11 | Attributes | Four attributes on every unit; dice-only abilities; melee / ranged delivery. |
| M12 | Inventory & ammunition | Equipment slots, two-handed weapons, ammunition, inventory window. |
| M13 | AI casting & spell costs | Caster brain; every spell costs mana; thermal consequences. |
| M16 | Consumables & HUD | Salves and shards, dice tray, action bar icons, portrait turn order. |
| M17 | Action economy | Reactions with opportunity attacks, path warning. |
| M18 | Kinetic spells & reaction choice | Reaction prompts; the Kinetic school. |
| M19 | Thermal spells | The Thermal school. |
| M20 | Areas of effect | Radius and cone areas, area previews, AI area casts. |
| M21 | Electric school | Charged condition and lightning. |
| M22 | Exploration | Real-time exploration, vision cones, joining combat, patrols. |
| v0.2 | Rulebook implementation | Code, content and docs brought to the Rulebook: Rulebook names; 3 action tokens and Stride; Critical / Hit / Graze / Miss; terrain layers and objects; all eight schools; the Stonewright; Reagents, Sling, unarmed Strike, loot and Field Rest; the §19 bestiary and Elites; the sandbox encounter; the expected-value AI; previews, terrain hover and condition chips. |

The commit history shows the whole progression, from an empty skeleton on day 1 to the current game.
