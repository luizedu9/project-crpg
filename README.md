# Project CRPG — a tactical RPG built by directing an AI agent

A turn-based tactical CRPG in **Godot 4.7 with C# / .NET 8**, built by directing an LLM
coding agent (Claude Code), in an engine I had never shipped anything with.

| | |
|---|---|
| **Code** | ~20k lines of rules engine (pure C#) · ~18k lines of Godot code · ~16k lines of tests |
| **Tests** | 810 xUnit tests: rules, full seeded battles, replay determinism, saved games, art palette, and the docs themselves |
| **Build** | Zero warnings, enforced |
| **Content** | 4 heroes, 7 enemy types plus Elites, 96 spells in 8 magic schools, a 3-part campaign ending in a boss fight |

---

## 1. Objective

This project tests one question: **can AI-assisted development ("vibe coding") produce a real, playable game with
architecture you'd accept in a professional codebase, in a technology I'm not proficient in?**

The bar was set deliberately high:

- **Not a toy.** A full tactical ruleset: d20 attacks with hits, grazes and criticals; reactions; forced movement and
  collisions; terrain that reacts (water, ice, oil, fire, steam, toxic clouds, darkness); eight magic schools;
  inventory, ammunition, loot and vendors; experience and levels; a campaign with saves; real-time exploration that
  turns into turn-based combat.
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
│   Terrain · Magic · Exploration · Battle · Saving · AI      │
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
src/Crpg.Core/        rules engine (26 folders, each with a README)
game/                 Godot side: Menu, Battle, Input, Presentation, UI, Data
content/              units, weapons, spells, encounters, maps (.tres / .tscn data only)
tests/Crpg.Core.Tests xUnit: rules, scenarios, full battles, saves, docs coverage, art palette
docs/                 Rulebook, SpellDesign, PROJECT_SPEC, CODEMAP
addons/crpg_tools/    editor tool that builds sprite animations from exported PNGs
tools/magic_sim/      Python Monte Carlo sketchpad for magic balance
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

**Controls**

| Key | Action |
|---|---|
| Left click | Move, attack, cast, talk to a vendor |
| Right click | A unit's full sheet; otherwise cancel (as Esc) |
| Space | End the turn |
| W A S D | Move the camera |
| Tab | Switch the leading hero while exploring |
| C | Sneak: the party moves slowly and sees the enemies' vision cones |
| I · L · T | Inventory · loot · trade |
| F5 · F9 | Quicksave · quickload |
| F2 | Cheat console (level, HP, pools, items, god mode…) |

Hovering shows odds, damage and costs before you commit.

**Developer commands** (from the repository root)
```bash
dotnet build                                                   # must report zero warnings
dotnet test tests/Crpg.Core.Tests/Crpg.Core.Tests.csproj       # 810 tests

# Headless AI-vs-AI battle (no window), e.g. to replay a seed:
<godot-console-exe> --headless --path . --quit-after 30000 -- --encounter=res://content/encounters/sandbox.tres --players-ai --seed=42
```

---

## 4. The game

You lead a party of four heroes, each built on a different branch of physics-based magic, along a forest road, through
a ruined village and down into a chapel crypt where a stone colossus waits. Every number the game uses is shown to you **before** you act: hit chance,
damage range, the cost in each resource, and whether a path will provoke an attack.

![Battle: inventory, movement path with an opportunity-attack warning, unit stats and the combat log](sample_images/image1.png)

![Dice tray: every attack and damage roll animates in the center, next to the full combat log](sample_images/image2.png)

![Unit tooltip, action bar grouped by school (Weapon · Kinetic · Gravity), a Stone Pillar raised from the ground](sample_images/image3.png)

### Features

**Combat**
- Turns with three action tokens (◆ ◆ ◆) and a reaction; initiative rolled once per fight.
- d20 attack rolls with **Critical / Hit / Graze / Miss**. A graze still deals half damage, so no turn is wasted.
- Reactions with prompts (deflect a projectile, absorb an impact, snap ice on an attacker) and opportunity attacks,
  with a warning on any path that would provoke one.
- Forced movement: shoves, slides and pulls, with collision damage against walls and other units.
- Damage types (Physical, Fire, Ice, Electric, Chemical, Luminous) with Resistance and Vulnerability.
- An octagonal grid: diagonals cost 1, 2, 1, 2… so distances feel round.
- **Downed, not dead.** A hero at 0 HP goes down and bleeds out; allies can stabilize them or give them a salve.

**Magic: 96 spells in eight schools, four pairs, each with its own resource**

Each hero starts in a basic school (15 spells) and grows into its advanced pair (9 spells).
- **Kinetic (15) → Gravity (9):** motion builds charge as you walk and strike; spend it to shove, dash, brace, lift, pull or
  bend time.
- **Thermal (15) → Atmosphere (9):** Heat builds up from cold spells and pays for fire; Scorched and Chilled targets overload.
  Water, steam, wind and storms reshape the ground.
- **Electric (15) → Waves (9):** friction charges enemies, lightning chains between them; light, darkness, silence and mirages.
- **Chemistry (15) → Matter (9):** three components (Catalyst, Solvent, Precipitate) for acid, oil, poison clouds, quicklime
  and healing; then fission, fusion and chain reactions.
- Spells cost Mana; casting without enough Mana burns HP instead (Corruption). Every spell has its own visual effect.

**A battlefield that reacts.** Oil ignites and fire spreads through it, water freezes or boils into steam, steam blocks
ranged shots, toxic clouds drift with the wind, darkness hides whoever is inside. Spells combine across schools.

**Progression.** Defeated enemies give XP; heroes rise through 12 levels, gaining HP, Mana, new spell tiers and bigger
spell dice at levels 4, 8 and 12. Elite enemies hit harder and are worth twice the XP.

**Campaign and saves.** Three connected maps played in order, or start at any part. Quicksave, three manual slots with
thumbnails and rotating autosaves when entering a map. Saves are written safely and upgraded across game versions, so
an update doesn't break an old save.

**Exploration.** A real-time map with patrolling enemies and vision cones. Get seen, or come within range, and combat
starts on the spot, with nearby groups joining in. Sneak to see the cones, split or chain the party, and walk into
ambushes by hidden enemies.

**Gear and economy.** Equipment slots, armor and shields that set Defense, worn gear with passive effects, two-handed
weapons, ammunition, thrown weapons, salves, draughts and Mana shards. Defeated enemies drop everything they carried.
Each hero has their own gold to buy from a travelling vendor.

**AI.** Enemies score their options by expected value: they weigh damage, kills, friendly fire and hazards, use
reactions and consumables, and pick between melee, ranged and spellcasting. AI heroes help Downed allies first, and the
whole party can be AI-driven for headless test battles.

**Interface.** Portrait turn order, an action bar grouped by school, resource bars, condition chips, a live combat log,
an animated dice tray, a unit sheet, inventory, loot and trade windows, a party panel, terrain tooltips, and a start
screen with campaign, load and map selection.

**Art.** Pixel art drawn to one palette (DB Aurora) across units, maps, UI and effects; a test fails on any off-palette
pixel. Heroes have 8-direction sprites, and the Emberwarden's look changes with her Heat. **All art is placeholder:**
the agent made it, and drawing good art is not where an LLM coding agent is strong. Visuals are data behind
`IUnitVisual` and the `content/` scenes, so final art can replace them without changing a rule.

### Content

| Heroes | Enemies | Encounters |
|---|---|---|
| Vanguard (Kinetic → Gravity) · Emberwarden (Thermal → Atmosphere) · Arcwright (Electric → Waves) · Alchemist (Chemistry → Matter) | Ash-Kin Marauder, Skirmisher and Pyromancer · Crag Hound · Volt-Caller · Tide-Shaper · Elite variants · **Stone Colossus** (boss, 100 HP, Kinetic + Gravity) | Campaign: Forest Road (with Wren the Traveller, a vendor) · Ruined Village · Chapel Crypt (boss) — then Sandbox · Training Ground |

Plus 7 weapons, 4 kinds of ammunition, 10 pieces of armor and worn gear, and 11 consumables.

---

---

## 5. Not done yet

- **Final art.** Every sprite, tile, icon and effect is a placeholder made by the agent; real art needs an artist.
- **Music and sound.** The game is silent: no soundtrack, no sound effects.
- **AI rework.** The current brains score one command at a time. The rework aims for enemies that plan their whole
  turn, work together as a group, and use the terrain and spell combinations the way a player does.
- **More rules.** Listed in [Rulebook §20](docs/Rulebook.md#20-not-yet-covered): choices when levelling up, skills and
  dialogue, deeper stealth and surprise, selling to vendors, elevation and destructible walls.

---

## 6. How it was built

1. **Rules first.** I wrote the design as a rulebook, the single authority. When code and rulebook disagree, the code
   is wrong.
2. **Small steps.** Each change was small and testable: grid → battle engine → board → player control → HUD → AI →
   content → magic → exploration → campaign, progression and saves. Each step ended green: zero warnings, all tests
   passing, docs in sync.
3. **Review.** Each change was reviewed and played by hand. Rule questions were settled in the rulebook, not in the
   code.

The commit history shows the whole progression, from an empty skeleton on day 1 to the current game.
