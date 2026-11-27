# Project-CRPG — Technical Reference

> **What this is:** how the project is built: architecture, modules, data models, conventions, documentation and
> testing. It contains **no game rules**. Every rule and rule number is in [`Rulebook.md`](Rulebook.md), which is the
> supreme authority; this document comes second and never repeats it.
>
> **Companion documents:** [`Rulebook.md`](Rulebook.md) (the rules), [`CODEMAP.md`](CODEMAP.md) (index of code
> folders), the `README.md` of each code folder, `checklists/` (manual test lists), and
> [`v0.2_SPEC.md`](v0.2_SPEC.md) (the implementation plan in progress).
>
> **During v0.2** the code is being brought to the Rulebook step by step. Sections marked *(v0.2)* describe code that
> a later step replaces.

---

## 0. How to use this document

1. Rules come from the **Rulebook**. If the code disagrees with it, the code is wrong. If the Rulebook is unclear,
   ask; don't guess.
2. Before touching code, read [`CODEMAP.md`](CODEMAP.md), then the `README.md` of the folder you will work in (§9).
   **Open a `.cs` file only if you are going to change it or the README is insufficient.**
3. Code comments and READMEs cite rules as `Rulebook §N` and technical sections as `PROJECT_SPEC §N`.
4. A rule change is a Rulebook change; a structural change (new module, new data model, new convention) is a change
   here. Update only the affected lines.

---

## 1. Project

**ProjectCRPG** — a turn-based tactical CRPG. Godot 4.7 .NET (C# 12, .NET 8) with a separate pure-C# rules library
(`Crpg.Core`) and xUnit tests.

**Technical pillars**
- **Readable tactics.** Every number the rules use is computed by Core and can be shown before acting (§5).
- **One rules pipeline.** Weapons, spells, items and reactions share the same commands, validator, previews and event
  stream (§3.3).
- **Effects are data.** Content (`.tres`) defines units, items, abilities and spells; a new kind of effect is the only
  thing that needs code.
- **Art can change, rules don't.** Visuals are swappable without touching game logic (§7).

---

## 2. Glossary

Technical terms only; game terms are defined in the Rulebook.

| Term | Meaning |
|---|---|
| **Cell** | One grid square. Position = `GridPos(X, Y)`, origin top-left, X right, Y down. |
| **Unit** | A runtime `Unit`: anything that takes turns in combat. |
| **Definition** | Immutable content data (`UnitDefinition`, `AbilityDefinition`, `ItemDefinition`, `SpellDefinition`, `ConditionDefinition`). |
| **Ability** | An `AbilityDefinition`: a weapon attack, an innate attack or a spell (§4.2). |
| **Delivery** | Whether an ability is `Melee` or `Ranged`; set in content (§4.2). |
| **Pool** | A `ResourcePool` (Mana, Kinetic, Thermal) on a unit. |
| **Command** | An `ICommand`: the only way to request a state change (§3.3). |
| **Battle event** | An immutable `IBattleEvent` describing what happened; drives all visuals. |
| **Reaction group** | A set of reaction offers raised by one trigger (§4.6). |

---

## 3. Architecture

### 3.1 Layers and dependency rule

```
┌──────────────────────────────────────────────────────────────────┐
│ Godot project  (Crpg.Game)                                       │
│                                                                  │
│  Presentation ──► Battle (controller) ──► Data (Resources)       │
│       │               │                       │                  │
│       └───────────────┴──────────┬────────────┘                  │
│                                  ▼                               │
├──────────────────────────────────────────────────────────────────┤
│ Crpg.Core  (pure C# class library — NO Godot references)         │
│  Dice · Grid · Units · Abilities · Items · Conditions · Magic ·  │
│  Exploration · Battle · AI                                       │
└──────────────────────────────────────────────────────────────────┘
          ▲
          │ references
   Crpg.Core.Tests (xUnit)
```

1. **Core knows nothing about Godot.** No `using Godot;`, no `Vector2`, no `Node` — enforced by being a separate
   `.csproj` without the Godot SDK.
2. **Core is the only place that holds game state and rules.** Godot nodes hold *views* of the state.
3. **State changes only through commands** (`Validate` → `Execute`). Execution returns **battle events**.
4. **Visuals react to events.** They may take as long as they want; the controller waits for them.
5. **One source of truth per fact.** A unit's cell lives only in Core; a view's pixel position is derived from it via
   the single `GridLayout` mapper.

### 3.2 Core modules

| Module | Responsibility | Key types |
|---|---|---|
| `Dice` | Dice expressions and rolling | `DiceExpression`, `IDiceRoller`, `SeededDiceRoller`, `FixedDiceRoller` |
| `Grid` | Map, distance, paths, reachability, LOS, directions | `GridMap`, `Octagonal`, `Pathfinder`, `ReachableArea`, `LineOfSight`, `GridDirection` |
| `Units` | Unit definitions, attributes and runtime state | `UnitDefinition`, `Attributes`, `Unit`, `Faction`, `TurnResources` |
| `Abilities` | Ability definitions, targeting, attack resolution, rule numbers | `AbilityDefinition`, `AttackResolver`, `RulesConfig` |
| `Items` | Items, equipment slots, a unit's inventory | `ItemDefinition`, `WeaponDefinition`, `AmmunitionDefinition`, `Inventory` |
| `Conditions` | Timed statuses and their effects | `ConditionDefinition`, `ConditionCatalog`, `ConditionRules` |
| `Magic` | Pools, energy costs, spells and their execution | `ResourcePool`, `MagicRules`, `EnergyCost`, `SpellDefinition`, `SpellExecutor` |
| `Exploration` | Out-of-combat helpers: vision cones, combat range | `VisionCone`, `CombatRange`, `ExplorationRules` |
| `Battle` | Battle state, turn order, commands, validation, events | `BattleEngine`, `ICommand`, `ValidationResult`, `IBattleEvent` |
| `AI` | Commands for AI units | `IAiBrain`, `BrainSelector`, the brains (§4.8) |

### 3.3 The Core public API (the contract)

`BattleEngine` (`src/Crpg.Core/Battle/README.md`) is the only entry point: `Start()`; pure **queries** for highlights,
previews and AI (`GetReachable`, `GetTargetingArea`, `PreviewAbility`, `PreviewArea`, `PreviewCost`, `PreviewMove`,
`GetVisionCells`, `Validate`); and `Execute(ICommand)`. Commands and events are listed in `Battle/Commands/README.md`
and `Battle/Events/README.md`.

- `Execute` is **synchronous and instant**: invalid → `Rejected(reason)` with no state change, nothing spent, no dice
  rolled; valid → `Accepted` + an ordered list of immutable events with enough data to animate without querying state.
- **One validator** (`Battle/Validation`) decides legality for previews, AI and execution alike.
- Core has no timing, no `async`, no animation knowledge.
- `ValidationResult.Reason` is an enum; the UI translates it to text.
- Identity across layers is `UnitId` / `AbilityId` / item ids, never references to nodes.
- All rule numbers live in `RulesConfig` (with `Magic`, `Attributes`, `Conditions` and `Exploration` sections) or in
  content (§4.9).

### 3.4 Godot side

| Area | Responsibility | Key nodes / types |
|---|---|---|
| `Battle/` | Owns the `BattleEngine`; runs the turn flow; routes player intents and AI commands; feeds events to the presenter | `BattleController`, `TurnFlow`, `PlayerTurnController`, `ExplorationController`, `BattleSettings` |
| `Presentation/Board/` | Terrain view, cell↔pixel mapping, highlights, camera | `BoardView`, `GridLayout`, `HighlightLayer`, `BoardCamera` |
| `Presentation/Units/` | One view per unit; visuals behind an interface | `UnitView`, `IUnitVisual`, `ShapeUnitVisual`, `SpriteUnitVisual` |
| `Presentation/Events/` | Plays battle events in order, one presenter per event type | `EventPlayer`, `IEventPresenter<T>` |
| `Presentation/Feedback/` | Floating text, projectiles, VFX | `FeedbackLayer`, `ProjectileView`, `VfxLibrary` |
| `Input/` | Mouse / keyboard → player intents; targeting modes | `BattleInput`, `InputMode` |
| `UI/` | HUD: turn order, action bar, unit panel, log, tooltip, inventory, reaction prompt, end screen | `Hud`, `ActionBar`, `UnitPanel`, `CombatLog` |
| `Data/` | Godot Resources for content + mapping to Core | `UnitResource`, `ItemResource`, `AbilityResource`, `SpellResource`, `EncounterResource`, `ContentMapper` |

`content/settings/battle_settings.tres` picks the encounter, the seed (0 = random), the AI "thinking" delay,
`WorldTickSeconds`, `ShowCombatRange` and `PlayersAreAi`. Command-line overrides after `--` (`--encounter=…`,
`--players-ai`, `--seed=N`; `game/Battle/RunOverrides.cs`) change them for one run without editing the file.

### 3.5 Turn flow (controller state machine)

```
            ┌──────────────┐
   Start ──►│  Presenting  │◄─────────────────────────────┐
            └──────┬───────┘                              │
       events done │                                      │
                   ▼                                      │
         ┌───────────────────┐  player unit   ┌────────────────────┐
         │   NextDecision    ├───────────────►│ AwaitingPlayerInput│
         └───┬───────────┬───┘                └─────────┬──────────┘
   AI unit   │           │ battle ended          command│ (valid)
             ▼           ▼                              │
   ┌──────────────┐  ┌─────────┐                        │
   │ AiThinking   │  │  Ended  │                        │
   └──────┬───────┘  └─────────┘                        │
          │ command                                     │
          └───────────► engine.Execute ─► events ───────┘
```

- Exactly one `async Task RunAsync()` loop, started from `BattleController._Ready()` and wrapped in a try/catch that
  logs errors. **No `async void`** anywhere else.
- While `Presenting`, input is disabled; highlights are recomputed afterwards.
- AI "thinking" waits a short configurable delay for readability.
- A pending reaction (§4.6) pauses the flow until the reactors answer.

---

## 4. Rules implementation

How the Rulebook's systems are represented in code. Behaviour is whatever the Rulebook says.

### 4.1 Dice and randomness
- `DiceExpression(Count, Sides, Bonus)`, parsed from text like `"2d6+1"`.
- All randomness goes through `IDiceRoller`. The game uses a **seeded** roller, so a battle can be replayed from its
  seed; tests use `FixedDiceRoller` (a fixed sequence).

### 4.2 Abilities

| Field | Meaning |
|---|---|
| `Id`, `Name`, `Description` | Identity and UI text. |
| `Source` | `Weapon`, `Innate` or `Spell`. |
| `Delivery` | `Melee` or `Ranged`; set in content, not derived from distance. |
| `MinRange`, `MaxRange` | Octagonal distance from user to target. |
| `RequiresLineOfSight` | Whether the target must be visible. |
| `TargetRule` | `Enemy`, `Ally`, `Self`, `AnyUnit`, `OtherUnit`, `Cell`, `SelfOrAlly`. |
| `Damage`, `DamageType` | Dice only; bonuses come from attributes. |
| `Cost` | The turn resource it spends *(v0.2: action tokens from S2)*. |
| `VisualId` | Presentation key (animation / VFX). No gameplay effect. |
| `ConsumesWeapon` | Using it removes the granting weapon from the inventory. |
| `Spell` | Spell data for `Source = Spell` (§4.5). |
| `Ammunition` | Ammo type each use spends from the Ammunition slot. |

- Usable abilities = the right-hand weapon's abilities + innate abilities + known spells.
- Abilities belong to weapons and are generic: every holder of a bow uses the same ability.
- Setup rejects content that breaks a rule the code can check (e.g. a ranged ability below the ranged minimum range
  in `RulesConfig.RangedMinRange`).

### 4.3 Items and inventory
- Every item is an `ItemDefinition` (`Id`, `Name`, `Description`, `Category`, `Slots`, `Stackable`; the sprite lives in
  content) with category data: `WeaponDefinition` (`Abilities`, `TwoHanded`), `AmmunitionDefinition` (`AmmoType`,
  `BonusDamage`, `OnHit` effects), `ConsumableDefinition` (`Effects`, use cost).
- Each unit has an `Inventory`: a **bag** (stacks; stackable items merge) and **equipment** (slot → stack); equipped
  items are not in the bag.
- With no slot named, an item goes to the first free slot of its list, else its first slot (swap).
- Content: `UnitResource.Items` = `ItemStackResource` (item, quantity, `Equipped` → the item's first slot). Setup
  rejects unknown or duplicate items, quantity < 1, a non-stackable stack > 1, an item in a slot it doesn't fit, and
  anything in the left hand under a two-handed weapon.
- Validation reasons: `ItemNotCarried`, `AlreadyEquipped`, `WrongSlot`, `HandBlocked`, `SlotEmpty`, `NotUsable`,
  `NoEffect`, `NoAmmunition`.
- Weapon art belongs to the **weapon** and is drawn in the holder's hand — never baked into the character sprite.

### 4.4 Conditions
- Conditions are **data**: `ConditionDefinition(Id, Name, Description, DurationTurns, Effects)`, each effect a
  `ConditionEffect`. The rules never ask "is this unit Overheated?"; they ask `ConditionRules` for the combined effect.
  A new condition is new data; only a new *kind* of effect needs code.
- The catalog is `RulesConfig.Conditions` (`ConditionCatalog`).
- Runtime: `ActiveCondition` on the unit (turns left, source); expiry is handled at turn end (Rulebook §5.3).
- The HUD lists conditions with turns left and effect; gaining and losing one floats text and logs a line.

### 4.5 Magic

| Concept | In the project |
|---|---|
| Pools | `ResourcePool` values owned by each runtime `Unit`; every change emits `ResourceChanged(…, cause)` |
| Rule numbers | `RulesConfig.Magic` (`MagicRules`); spell numbers in spell content |
| Spells | `AbilityDefinition` with `Source = Spell` and a `SpellDefinition` (school, energy cost, effects, caster consequence, area, targeting extras) |
| Costs | `EnergyCost` subtypes (`ManaCost`, `ResourceAndManaCost`, `AllKineticAndManaCost`, `ThermalAndManaCost`, `WaterAndManaCost`), planned against the state with `EnergyCost.Plan(caster, state)` and paid all-or-nothing by the executor |
| Casting | `UseAbilityCommand`, validated by the single validator, executed by `SpellExecutor` |
| Effects | `SpellEffect` subtypes, one per kind of effect; reaction spells carry one `ReactionEffect` |
| Areas | `SpellArea` (`RadiusArea`, `ConeArea`, `LineArea`, `SquareArea`) |
| Forced movement | `PushResolver` (conditions scale it, oil stops it, Heavy doubles collisions), `SlideEffect`; `UnitPushed` events |
| Thermal overload | `ThermalShock`; conditions from the catalog |
| Lightning | `Lightning` (chains and lines through conductors) |
| Terrain | Two `Terrain/TerrainLayer`s on the battle state (ground states, area effects); `Battle/TerrainEffects` applies them; `Water` handles water spells; the derived `Map` flags rubble and oil for `Pathfinder` / `StrideSteps`; `GroundChanged` / `AreaEffectChanged` events |
| Objects | Units with a `BattleObject` (walls on the derived map; terrain left when destroyed) |
| Per-character data | `UnitDefinition.MaxMana`, `Spells` (content: `UnitResource`) |
| Content | `content/spells/*.tres` (`SpellResource` + effect resources) |

- Setup rejects spell content that breaks a school's cost rules.
- If the battle ends during a cast, the remaining effects are skipped.

### 4.6 Reactions
- At a trigger, the command stops with every reaction offered at that moment as one **group**
  (`BattleEngine.PendingReactions`). Only a `ReactCommand` from one of its reactors is accepted (`ReactionPending`
  otherwise). Taken reactions apply in order; declined ones are kept, and the command goes on.
- A `ReactionPolicy` given to the engine answers without stopping: the game answers for AI units (`ReactionBrain`) and
  asks the player for player units with a prompt — unless the player switched that reaction off in the action bar's
  reactions panel.
- Opportunity attacks: `Battle/OpportunityAttacks`; `PreviewMove(unit, cell)` lists the attacks a move would provoke
  (path warning, AI). Events: `UnitMoved` (the walk so far) → `OpportunityAttackMade` → the attack's events →
  `UnitMoved` (the rest).

### 4.7 Exploration engine
- An encounter is a **battle** (everyone fights from `Start()`) or an **exploration** encounter
  (`EncounterResource.Exploration` → `BattleSetup.Mode = Exploration`) that alternates `BattlePhase.Exploring` and
  `BattlePhase.InProgress`.
- **World ticks:** while exploring there are no turns (`ActiveUnit` null, `Resources` `None`, `Round` 0). The game
  sends a `WorldTickCommand(Leader, Destination)` every `BattleSettings.WorldTickSeconds`; each tick the party takes one
  step and the patrols act. A second world clock keeps outside units moving during a fight.
- **Followers (snake):** the other heroes follow in placement order, one step per tick, into the cell the unit ahead
  just left; out of line, a follower walks the shortest free path to it (budget `FollowerSearchCost`). Walking into a
  party member swaps them.
- **Detection check** at `Start()`, after every world tick and when a combat ends: the first exploring enemy
  (placement order) that sees a living hero is the spotter. `GetVisionCells(unit)` gives the cones.
- **Joining** is checked after every command and world tick; joiners roll initiative and get `CombatJoined`.
- **Patrols:** each patroller counts down a tick timer (`PatrolMinTicks`–`PatrolMaxTicks`), then rolls its patrol
  step; all walkers of a tick play together (`UnitsWalked`, `UnitTurned`). Dice come from the battle's roller, so a
  seeded run repeats only with the same timing.
- **Events:** `ExplorationStarted`, `CombatStarted(Spotter, Seen, Combatants)` → `InitiativeRolling` → `BattleStarted`
  → `RoundStarted(1)` → `TurnStarted`; at the end `TurnEnded` → `CombatEnded` → clean-up → (a victory: `FieldRest` and
  its heals and mana) → `ExplorationStarted`.
- **Drops:** a defeated unit's items become `Drop`s on its cell (`IReadOnlyBattleState.Drops`, `ItemsDropped`); while
  exploring a hero takes one with `CollectDropCommand` (from anywhere, free); consumables are free then too.
- **Game side:** `ExplorationController` — click-to-move with a path preview, Tab / portrait for the leader, I for the
  inventory, L for the loot window (`LootPanel`, opened by itself after a fight; drop markers: `DropLayer`); the camera follows the leader until the player pans. During a fight an **Exploring** strip lists the
  outside heroes; clicking one gives it the board. With `--players-ai`, `ExplorationBrain` leads the party toward the
  nearest enemy so headless runs reach combat. `ShowCombatRange` draws the fighters' combat range (`CombatRange.Cells`).
- **Map content:** placeholder village tiles (source 1 of `terrain_tileset.tres`). `ruined_village` is a 60×40 map.

### 4.8 AI
- The AI produces the **same commands** a player would (§3.3); it never edits state.
- **Brain choice** (`BrainSelector`): no ability at all → `IdleBrain`; otherwise by the starting weapon (ranged →
  `RangedBrain`, otherwise `MeleeBrain`); no weapon and no innate attack but offensive spells → `CasterBrain`.
- **Shared scorer** (`AiScoring`): weapon attacks and every scorable cast are valued by **expected value** with the
  real Hit and Graze chances (`BattleEngine.Odds`, the previews' numbers): damage in full on a Hit and half on a Graze,
  conditions only on a Hit, a bonus for a defeat. A cast sums its harm over every unit it reaches — an ally's harm counts
  1.5 times against it (allies in an area are rolled against, Rulebook §2.4), a benefit to an ally (healing,
  protection) counts once; the caster is never caught in its own area. It adds the board (igniting oil under units,
  laying oil, steam), lightning jumps and Drop's shockwave, a combo bonus for a condition its side can cash in (Charged
  and Wet for lightning, Heavy for Crush, Overheated / Frostbite / Levitated for their payoffs, oil for heat), and
  subtracts its cost to the caster (thermal, Mana, other resources). Options are compared **per action token**.
  Conditions are valued from their effects (`ConditionValue`). Spells needing real planning (walls and pillars, Ground
  Slide, Shroud, Eclipse, Refine, Condense, Fracture, Smoke Pot, Surge, two-target spells) are not used.
- **MeleeBrain:** casts when its best cast beats its best swing now (or walking up to swing); otherwise attacks in
  reach; otherwise walks the planned path to the best attack cell. Keeps its melee weapon when it can strike this turn,
  otherwise equips a carried ranged weapon and throws.
- **RangedBrain:** casts when its best cast beats its best shot per token; shoots when a target is in range with LOS,
  otherwise moves to the reachable cell with range + LOS that needs the least planned movement and is farthest from
  enemies. A bow with no ammunition loaded is not a ranged option; a shooter never punches.
- **CasterBrain:** takes the best cast; otherwise moves to the cheapest casting cell. `FlowTactics` handles water
  (walking to water, Draw Water setup).
- **Hazards:** planned paths (`AiContext.ReachableIgnoringBudget`) count each burning cell entered as 4 extra movement
  points and opportunity attacks as 6; walks are issued in legs so the engine's cheapest path keeps to the plan. Oil is
  already a path end, and a ranged unit never counts a steam cell as a firing cell.
- **ConsumableBrain:** uses a healing or mana item when nothing would be wasted, or in an emergency.
- **No casting with HP:** `AiContext.Validate` refuses a cast the unit could only pay with HP, `AiScoring` and
  `FlowTactics` skip such spells, and `ReactionBrain.Policy` declines such reactions (v0.2 decision).
- **ReactionBrain:** AI units take every reaction offered.
- `AiContext` caches the planned and walkable areas until the board changes; `AiTactics` holds shared helpers.

### 4.9 Configuration
- Rule numbers live in `RulesConfig` (`Magic`, `Attributes`, `Conditions`, `Exploration`) or in content
  (`content/units`, `weapons`, `ammunition`, `consumables`, `abilities`, `spells`, `encounters`). Code has no rule
  numbers of its own; the values are the Rulebook's.
- Spell numbers are fields of the spell resources (`CostMana`, `CostKinetic`, `CostThermal`, `CasterThermal`,
  `CostWater`, area shape and size, effect resources).

---

## 5. UX and presentation

All highlight and preview data comes from **Core queries** (§3.3), so visuals never disagree with rules.

| Mode | What is shown |
|---|---|
| **Idle (my turn)** | Active unit marked. Hovering a unit shows its tooltip (HP, Defense, thermal, conditions). |
| **Move** | Border around the reachable area. Hovering a cell shows the **real path** and its cost. |
| **Targeting** | Border around the cells in range; **valid targets** outlined; for a ranged ability that needs LOS, a line to the hovered target (red and cut at the first blocking cell when blocked). Hovering a target: outcome chances, damage range, cost to pay, or why it is not allowed. Area spells tint the cells they would hit and list who is caught. |
| **Enemy turn** | Input disabled. The active enemy is marked; its moves and attacks are animated. |

**Controls**
- Left click a cell → move. **Click** an action bar button → select an ability (no number-key shortcuts). Left click
  a target → use it. Clicking the selected button again, right click or `Esc` cancels.
- `Space` / **End Turn** → end the turn. `I` → inventory (own turn only; click a bag item to equip, double-click a
  consumable to use it, click a filled slot to unequip).
- Camera: `WASD` pan, mouse wheel zoom, middle-drag pan (edge pan available, off by default).

**Action bar:** the unit's status (weapon, turn resources, pools), then buttons grouped by weapon and by school (empty
groups hidden), then End Turn. Buttons show damage, range and the cost that would be paid now; disabled buttons
explain why on hover. A **reactions button** opens a panel of the unit's reactions as toggles (on: the prompt asks;
off: declined without asking).

**Reaction prompt:** when a player unit may react, the battle pauses and a panel names the reactor, the trigger and
each option with its cost; one click resumes. The action bar is hidden meanwhile.

**HUD:** turn order (top), unit panel with stats, resource bars (thermal centred on zero) and conditions (top-left),
combat log (right), target tooltip (follows the mouse), end screen with restart.

**Feedback:** floating text for costs, resource changes, conditions gained and lost, reactions and pushes; a round-end
summary floats one net result per unit; thermal tints units blue (cold) or red (hot); Charged and Wet units show
rings; wet cells, steam and other terrain are tinted overlays; pushed units slide cell by cell.

All highlight colors live in a theme resource (`HighlightStyles.tres`), not in code.

---

## 6. Art & presentation

| Phase | Visuals | State |
|---|---|---|
| v1 | Colored shapes, tinted squares, labels, built-in UI theme | Kept as the fallback visual |
| v2 | Sprites with idle / walk / attack / hit / death, 8 facings; tile art via `TileMapLayer` | Placeholder sprite sheets for every unit; pipeline for real art ready |
| v3 | VFX per ability, sound, UI art | Projectiles and impact rings; bolt projectiles for spells |

**Rule:** going from one phase to the next touches only the `Presentation` folders and data resources — never Core,
never the battle controller's logic (§7).

- **Style:** top-down pixel art, 64 px cells; sprites may be taller than a cell. Textures use the Nearest filter.
- **Resolution:** 1920×1080 base, `canvas_items` stretch, UI built with containers / anchors.
- **Sprites:** up to **8 facings**; units face the way they step and attack; a missing direction uses its mirror,
  flipped. Character sheets are drawn empty-handed; the weapon in hand is the weapon's own sprite.
- **Art pipeline:** exported frames (facing right) go in `assets/art/<unit>/` with a `sprite.json`;
  **Project → Tools → CRPG: Build unit sprite frames** (`addons/crpg_tools`) builds `<unit>_frames.tres`, including the
  attack's impact frame and weapon hand positions per facing. The HP bar follows each sprite's height.

---

## 7. Designing for animation and art

**Logic finishes instantly; presentation takes time; the controller waits for presentation.**

1. `engine.Execute(cmd)` returns e.g. `[AbilityUsed, AttackRolled, DamageDealt, UnitDefeated]`.
2. `EventPlayer.PlayAsync(events)` runs each event's presenter **in order** and awaits it.
3. Presenters drive unit visuals **through an interface**:

   `IUnitVisual` (`game/Presentation/Units/README.md`): play move / slide / ability / hit / miss / death (each a `Task`
   the presenter awaits; abilities complete on the impact frame), and set facing, state, weapon sprite and thermal tint.

4. `ShapeUnitVisual` (circle + tweens) is the fallback; `SpriteUnitVisual` plays sprite animations. Swapping = change
   the visual scene a `UnitResource` points to. No other code changes.
5. Abilities carry a `VisualId` (`"slash"`, `"arrow"`…). `VfxLibrary` maps it to an effect scene; unknown ids fall
   back to a default effect.
6. A unit view is `UnitView` → visual (implements `IUnitVisual`) + `HealthBar`. The health bar and markers update from
   events, not from Core objects.
7. **Never** put timing (timers, tweens) in `Battle/` or Core. Never decide game outcomes in a presenter.
8. Map art: terrain is a `TileMapLayer` whose tile custom data has `walkable` and `blocks_sight`; `ContentMapper`
   converts it to a Core `GridMap`. Changing tile art never changes rules.

---

## 8. Project & folder structure

```
/                    Godot project root (project.godot, ProjectCRPG.sln, ProjectCRPG.csproj, Directory.Build.props)
├── CLAUDE.md        how an agent session starts (reading order, commands, rules)
├── docs/            Rulebook, PROJECT_SPEC (this file), CODEMAP, v0.2_SPEC, checklists/
├── src/Crpg.Core/   pure C# rules library — folders listed in CODEMAP
├── tests/Crpg.Core.Tests/   xUnit; mirrors Core folders; includes DocsCoverageTests
├── game/            Godot-side code + scenes, by feature — folders listed in CODEMAP
├── content/         data only: units/ weapons/ ammunition/ consumables/ abilities/ spells/ encounters/ maps/ visuals/ themes/ settings/
├── addons/crpg_tools/   editor tools (sprite frames builder)
└── assets/          art (placeholder sheets, weapon and item sprites, tiles)
```

---

## 9. Folder documentation system

Goal: anyone (human or agent) can find and use any type **without opening source files**.

- `docs/CODEMAP.md` lists **every** code folder (path, purpose, main type, README link). Read it first.
- Every folder with `.cs` files has a `README.md`: **Purpose / Depends on / Used by / Rules**, then one entry per file
  with every public/internal type and member (signature + one line), then **Notes**. No private members, no copied
  code; cite Rulebook sections instead of re-explaining rules; keep it under ~150 lines.
- **Reading protocol:** CODEMAP → the target folder's README → open a `.cs` file only to change it or when the README is
  missing or wrong (then fix the README in the same task). Never read `.godot/`, `bin/`, `obj/`.
- **Enforcement:** `DocsCoverageTests` fails if a folder under `src/` or `game/` with `.cs` files has no README, a `.cs`
  file isn't mentioned in its README, or a folder is missing from CODEMAP. `DocsReferences` fails if a file mentions
  the deleted magic spec, or a `Rulebook §` / `PROJECT_SPEC §` citation names a section that doesn't exist.

---

## 10. Coding conventions

**General**
- C# 12, .NET 8, `<Nullable>enable</Nullable>` and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` in **all**
  projects.
- File-scoped namespaces matching folders: `Crpg.Core.Grid`, `Crpg.Game.Presentation.Units`, …
- One top-level type per file; file name = type name.
- Immutable data → `record` / `readonly record struct`. Definitions (content) are immutable; only the battle state and
  its units are mutable, and only `BattleEngine` mutates them.
- No static mutable state, no service locators, no Godot autoloads unless justified in this document.
- No magic numbers: rule numbers live in content or `RulesConfig`; visual numbers in resources / exports.
- Fail loudly: no silent fallbacks. Exceptions for programmer and content errors; `ValidationResult` for player errors.
- Size limits: file ≤ 300 lines, method ≤ 40 lines. Exceeding means split.
- Comments explain **why**, never restate code. Public members get a one-line `///` summary.
- No dead code. Removing a system means deleting its files and README entries in the same change.

**Godot-specific**
- Godot 4 API only. Node and Resource classes are `public partial class` with file name = class name.
- UI and unit views are **scenes** (`.tscn`) with scripts attached. Code-only node trees only for tiny dynamic things
  (floating text, highlight quads, resource bars).
- Containers / anchors for UI — no hard-coded screen positions.
- Signals for UI → controller intents.
- `[Export]` references instead of `GetNode("path")` strings where possible.
- Only `GridLayout` converts between cells and pixels.

---

## 11. Testing and definition of done

### 11.1 Core unit tests
- Every Rulebook rule the code implements has at least one test, named after the rule, e.g.
  `Attack_Natural20_AlwaysCriticalAndDoublesDice`, `Octagonal_ThreeDiagonals_Costs4`, `Move_CannotCutCornerBetweenWalls`.
- `FixedDiceRoller` makes every roll deterministic.

### 11.2 Scenario tests
- Full battles simulated headless with seeds: AI vs AI ends with a winner, no exceptions, no two units in one cell, no
  negative resources, and the same seed replays the same battle.

### 11.3 Manual checklists
- One checklist per milestone in `docs/checklists/` for what only a person can check in Godot (looks, feel, input).

### 11.4 Definition of done (every task)
1. `dotnet build` succeeds with zero warnings.
2. `dotnet test` passes (includes docs coverage).
3. Folder READMEs and `CODEMAP.md` updated for any added / changed / removed public member.
4. The Rulebook updated for any rule change; this document for any structural change.
5. No unrelated changes.

---

## 12. Development history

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
| M17 | Action economy | Bonus action, reactions with opportunity attacks, path warning. |
| M18 | Kinetic spells & reaction choice | Reaction prompts; the Kinetic school. |
| M19 | Thermal spells | The Thermal school. |
| M20 | Areas of effect | Radius and cone areas, area previews, AI area casts. |
| M21 | Electric school | Charged condition and lightning. |
| M22 | Exploration | Real-time exploration, vision cones, joining combat, patrols. |
| v0.2 | Rulebook implementation | In progress — see [`v0.2_SPEC.md`](v0.2_SPEC.md). |

Ideas not in the game yet are listed in Rulebook §20.

---

## 13. AI agent working rules

- One task = one small, testable change. Don't add features not asked for; list suggestions at the end instead.
- Follow the reading protocol (§9). If you've opened more than ~6 source files for one task, stop and say why.
- If a command fails twice, stop and report — don't loop.
- Limit command output (e.g. `dotnet build 2>&1 | Select-String "error|warn" | Select-Object -First 20`).
- Never edit `.godot/`, `*.uid` or generated files. `project.godot` and `.csproj` only when the task requires it.
- Commit only when asked.
