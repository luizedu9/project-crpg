# Project-CRPG — Technical Reference

> **What this is:** how the project is built: architecture, modules, data models, the content pipeline, conventions,
> documentation, testing and tooling. It contains **no game rules**. Every rule and rule number is in
> [`Rulebook.md`](Rulebook.md), which is the supreme authority; this document comes second and never repeats it.
>
> **Companion documents:** [`Rulebook.md`](Rulebook.md) (the rules), [`CODEMAP.md`](CODEMAP.md) (index of code
> folders), and the `README.md` of each code folder.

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
  thing that needs code (§4.10).
- **Art can change, rules don't.** Visuals are swappable without touching game logic (§7).

---

## 2. Glossary

Technical terms only; game terms are defined in the Rulebook.

| Term | Meaning |
|---|---|
| **Cell** | One grid square. Position = `GridPos(X, Y)`, origin top-left, X right, Y down. |
| **Unit** | A runtime `Unit`: anything that takes turns in combat, and objects (walls, pillars) created by spells. |
| **Definition** | Immutable content data (`UnitDefinition`, `AbilityDefinition`, `ItemDefinition`, `SpellDefinition`, `ConditionDefinition`). |
| **Ability** | An `AbilityDefinition`: a weapon attack, an innate attack or a spell (§4.2). |
| **Delivery** | Whether an ability is `Melee` or `Ranged`; set in weapon content, derived for spells (§4.2). |
| **Pool** | A `ResourcePool` (Mana, Kinetic, Heat) on a unit. |
| **Command** | An `ICommand`: the only way to request a state change (§3.3). |
| **Battle event** | An immutable `IBattleEvent` describing what happened; drives all visuals. |
| **Reaction group** | A set of reaction offers raised by one trigger (§4.6). |
| **Terrain layer** | A `TerrainLayer`: the ground states or the area effects on the cells, with their round ends left. |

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
│  Dice · Grid · Units · Abilities · Items · Conditions · Terrain · │
│  Magic · Exploration · Battle · AI                               │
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
| `Units` | Unit definitions, attributes, runtime state, Stride steps | `UnitDefinition`, `Attributes`, `Unit`, `Faction`, `TurnResources`, `StrideSteps` |
| `Abilities` | Ability definitions, targeting, attack resolution, rule numbers | `AbilityDefinition`, `AttackResolver`, `RulesConfig` |
| `Items` | Items, equipment slots, a unit's inventory | `ItemDefinition`, `WeaponDefinition`, `AmmunitionDefinition`, `Inventory` |
| `Conditions` | Timed statuses and their effects | `ConditionDefinition`, `ConditionCatalog`, `ConditionRules` |
| `Terrain` | Ground states and area effects on cells, their layers and numbers | `TerrainLayer`, `GroundState`, `TerrainRules` |
| `Magic` | Pools, energy costs, spells and their execution, forced movement | `ResourcePool`, `MagicRules`, `EnergyCost`, `SpellDefinition`, `SpellExecutor` |
| `Exploration` | Out-of-combat helpers: vision cones, combat range | `VisionCone`, `CombatRange`, `ExplorationRules` |
| `Saving` | The save file, its safe storage and upgrades; an engine's state as plain data, restored leniently over a fresh engine; JSON (§4.11) | `SaveFile`, `SaveStore`, `SaveMigrations`, `BattleSnapshot` |
| `Battle` | Battle state, turn order, commands, validation, events (sub-folders `Commands`, `Events`, `Validation`) | `BattleEngine`, `ICommand`, `ValidationResult`, `IBattleEvent` |
| `AI` | Commands for AI units | `IAiBrain`, `BrainSelector`, the brains (§4.8) |

### 3.3 The Core public API (the contract)

`BattleEngine` (`src/Crpg.Core/Battle/README.md`) is the only entry point: `Start()`; pure **queries** for highlights,
previews and AI (`GetReachable`, `GetTargetingArea`, `PreviewAbility`, `PreviewArea`, `PreviewCost`, `PreviewMove`,
`GetWallCells`, `GetVisionCells`, `Odds`, `Validate`); and `Execute(ICommand)`. Commands and events are listed in
`Battle/Commands/README.md` and `Battle/Events/README.md`.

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
| `Menu/` | Main scene: start screen (Campaign / Select map / Exit game) and the map choice: the campaign parts, then `content/encounters/` | `MainMenu` |
| `Battle/` | Owns the `BattleEngine`; runs the turn flow; routes player intents and AI commands; feeds events to the presenter | `BattleController`, `TurnFlow`, `PlayerTurnController`, `ExplorationController`, `BattleSettings`, `RunOverrides`, `BattleLaunch` |
| `Presentation/Board/` | Terrain view, ground and area-effect overlays, cell↔pixel mapping, highlights, camera | `BoardView`, `GroundLayer`, `GridLayout`, `HighlightLayer`, `BoardCamera` |
| `Presentation/Units/` | One view per unit; visuals behind an interface; condition chips | `UnitView`, `IUnitVisual`, `ShapeUnitVisual`, `SpriteUnitVisual` |
| `Presentation/Events/` | Plays battle events in order, one presenter per event type | `EventPlayer`, `IEventPresenter<T>` |
| `Presentation/Feedback/` | Floating text, projectiles, VFX | `FeedbackLayer`, `ProjectileView`, `VfxLibrary` |
| `Input/` | Mouse / keyboard → player intents; targeting modes | `BattleInput`, `InputMode` |
| `UI/` | HUD: turn order, action bar, unit panel, log, tooltip, dice tray, inventory, loot, reaction prompt, end screen | `Hud`, `ActionBar`, `UnitPanel`, `CombatLog`, `TooltipText` |
| `Data/` | Godot Resources for content + mapping to Core (§4.10) | `UnitResource`, `ItemResource`, `AbilityResource`, `SpellResource`, `EncounterResource`, `ContentMapper` |

`content/settings/battle_settings.tres` picks the encounter, the seed (0 = random), the AI "thinking" delay,
`WorldTickSeconds`, `ShowCombatRange` and `PlayersAreAi`. Command-line overrides after `--` (`--encounter=…`,
`--players-ai`, `--seed=N`; `game/Battle/RunOverrides.cs`) change them for one run without editing the file (§12).
The map picked on the main menu (`BattleLaunch`) replaces the settings' encounter; `--encounter=…` skips the menu the
first time and is played until a map is picked there. The HUD's gear menu (Save game and Load game in the campaign, §4.11; Main menu) and the end screen return to the menu.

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
- While exploring there are no turns: the `ExplorationController` sends world ticks instead (§4.7).

---

## 4. Rules implementation

How the Rulebook's systems are represented in code. Behaviour is whatever the Rulebook says.

### 4.1 Dice and randomness
- `DiceExpression(Count, Sides, Bonus)`, parsed from text like `"2d6+1"`.
- **Dice progression** (Rulebook §3.4) is applied where the dice come from, never at the roll: `Unit.KnownSpells`
  returns each spell through `AbilityDefinition.WithDiceSteps` (every `SpellEffect` / `ConditionEffect` with dice
  overrides `WithDiceSteps`; the dice in the spell's text step too, `DiceText`), so execution, previews, AI and tooltips
  all see the same dice. Later dice keep their maker's steps: `ActiveCondition.DiceSteps` (read through
  `Unit.SteppedConditionEffects`), each `TerrainLayer` entry's steps (recorded from `BattleState.SetActing`, the unit
  whose command runs), and the applier's steps for an overload.
- All randomness goes through `IDiceRoller`. The game uses a **seeded** roller, so a battle can be replayed from its
  seed; tests use `FixedDiceRoller` (a fixed sequence).

### 4.2 Abilities

| Field | Meaning |
|---|---|
| `Id`, `Name`, `Description` | Identity and UI text. |
| `Source` | `Weapon`, `Innate`, `Spell`, or `Aid` (Stabilize and Administer: not content — `RulesConfig` defines them and `Unit.Abilities` gives them to every hero). |
| `Delivery` | `Melee` or `Ranged`; set in weapon content; a spell's follows its range and area (`Magic/SpellDelivery`, Rulebook §4.6). |
| `MinRange`, `MaxRange` | Octagonal distance from user to target. |
| `RequiresLineOfSight` | Whether the target must be visible. |
| `TargetRule` | `Enemy`, `Ally`, `Self`, `AnyUnit`, `OtherUnit`, `Cell`, `SelfOrAlly`, `DownedAlly` (aid only). |
| `Damage`, `DamageType` | Dice only; bonuses come from attributes. |
| `Cost`, `Tokens` | `Tokens` (action tokens: the ability's own `Tokens`, 1–3) or `Reaction`. Content sets it as `CostTokens` on every ability, spell and consumable `.tres` (weapon attacks on the weapon's abilities, not the weapon). |
| `Attack` | The attack attribute (`Finesse`, `Intellect` or none). |
| `VisualId` | Presentation key (animation / VFX). No gameplay effect. |
| `ConsumesWeapon` | Using it removes the granting weapon from the inventory. |
| `Spell` | Spell data for `Source = Spell` (§4.5). |
| `Ammunition` | Ammo type each use spends from the Ammunition slot. |

- Usable abilities = the right-hand weapon's abilities + innate abilities + the unarmed Strike (only with no weapon)
  (`RulesConfig.UnarmedStrike`) + known spells.
- Abilities belong to weapons and are generic: every holder of a bow uses the same ability.
- Setup rejects content that breaks a rule the code can check (e.g. a ranged weapon ability below
  `RulesConfig.RangedMinRange`).
- **Standing vs present:** `Unit.IsAlive` means standing (HP above 0): only standing units act, react, and count for
  victory. `Unit.IsPresent` adds Downed heroes: present units keep their turn slot (`TurnOrder`) and are hit by attacks
  and areas. `Unit.IsOnBoard` adds Unconscious heroes: on-board units occupy their cell (`UnitAt`); the Unconscious are
  never targets. A Downed hero's turn is run by the engine (bleed, then end).

### 4.3 Items and inventory
- Every item is an `ItemDefinition` (`Id`, `Name`, `Description`, `Category`, `Slots`, `Stackable`; the sprite lives in
  content) with category data: `WeaponDefinition` (`Abilities`, `TwoHanded`), `AmmunitionDefinition` (`AmmoType`,
  `BonusDamage`, `OnHit` effects), `ConsumableDefinition` (`Effects`, use cost), `GearDefinition` (`Bonuses`).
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
- Runtime: `ActiveCondition` on the unit (turns left, whose turns count, source); expiry is handled at turn end
  (Rulebook §5.3).
- The HUD lists conditions with turns left and effect; gaining and losing one floats text, logs a line and updates the
  unit's chips.

### 4.5 Magic

| Concept | In the project |
|---|---|
| Pools | `ResourcePool` values owned by each runtime `Unit`; every change emits `ResourceChanged(…, cause)` |
| Rule numbers | `RulesConfig.Magic` (`MagicRules`); spell numbers in spell content |
| Spells | `AbilityDefinition` with `Source = Spell` and a `SpellDefinition` (school, energy cost, effects, area, targeting extras) |
| Costs | `EnergyCost` subtypes (Mana, Kinetic, Heat, Draw N Charged, Chemistry and Matter components), planned against the state with `EnergyCost.Plan(caster, state)` and paid all-or-nothing by the executor; casting with HP is part of the plan |
| Casting | `UseAbilityCommand`, validated by the single validator, executed by `SpellExecutor`; extra picks (Flashpoint's wet cells, Matter's cells and option, a second unit or a destination, the Charged units that pay) travel in the command |
| Effects | `SpellEffect` subtypes, one per kind of effect; reaction spells carry one `ReactionEffect`; an effect with dice overrides `WithDiceSteps` (§4.1) |
| Areas | `SpellArea` (`RadiusArea`, `ConeArea`, `LineArea`, `SquareArea`) |
| Forced movement | `PushResolver` (Pinned stops it, oil and ice lengthen it; a pull into its caster collides), slides and pulls; `UnitPushed` events. Destinations and paths the player picks (Juggernaut's charge, Dash Strike's dash) come from `SpellMoves`, shared by the validator, execution, targeting and the UI |
| Temperature | `Magic/Thermal/Temperature` (heating and chilling effects, overloads); its conditions from the catalog |
| Lightning | `Lightning` (chains and lines through conductors); `Capacitor` (stored charge: bonus dice on the next Electric damage); `SpellExecutor` grounds the Charged units hit and heats them after the last jump; `Electricity` keeps Electrify's fields and Ball Lightning's orbs on the battle state (saved) |
| Terrain | Two `Terrain/TerrainLayer`s on the battle state (ground states, area effects); `Battle/TerrainEffects` applies them; `Water` handles wet cells, steam and ice; the derived `Map` flags oil and the heavy ground of Cyclone for `Pathfinder` / `StrideSteps` (which double every step of a Slow unit); `GroundChanged` / `AreaEffectChanged` events |
| Objects | Units with a `BattleObject` (walls on the derived map; terrain left when destroyed) |
| Per-character data | `UnitDefinition.MaxMana`, `Spells` (content: `UnitResource`) |
| Content | `content/spells/*.tres` (`SpellResource` + effect resources) |

- Setup rejects spell content that breaks a school's cost rules.
- If the battle ends during a cast, the remaining effects are skipped.
- **Content choice until progression exists:** each hero knows its whole basic *and* advanced school (Vanguard:
  Kinetic + Gravity, Emberwarden: Thermal + Atmosphere, Arcwright: Electric + Waves, Alchemist: Chemistry + Matter;
  Matter comes later). This is
  unit data only (`content/units/*.tres`); Rulebook §9.1 describes learning.

### 4.6 Reactions
- At a trigger, the command stops with every reaction offered at that moment as one **group**
  (`BattleEngine.PendingReactions`); the prompt names its window (Rulebook §6.1, `UI/ReactionText`). Only a `ReactCommand` from one of its
  reactors is accepted (`ReactionPending` otherwise). Taken reactions apply in order; declined ones are kept, and the
  command goes on.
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
  just left; out of line, a follower walks the shortest free path to it (budget `FollowerSearchCost`, then the whole
  map for a hero more than half that budget away). Walking into a party member swaps them. `WorldTickCommand.Formation`
  `Box`: the party walks in line too; on a tick the leader stands, follower k steps toward box place k
  (`PartyFormation`) — round teammates when that is at most 2 points longer, else through them (waiting a beat), along the leader's trail while the
  place is more than 3 points away, one cell a tick — staying in line without a place. A sneaking party's rest ticks
  are sent as `Line`, so it forms only once the walk ends.
- **Unlinked:** `WorldTickCommand.Solo` lists `SoloWalk`s — each hero steps alone toward its own destination, the
  others stand; the game holds the link state, the formation and the walks (`ExplorationController`) and always walks
  the heroes outside a combat this way.
- **Stealth:** `SneakCommand` sets `Unit.IsSneaking` (event `SneakChanged`); `Combatants` / `Joiners` leave sneaking
  heroes out of the range spread; joining clears it. Half speed is the game's: it skips a sneaking walker's every
  other tick.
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
- **Game side:** `ExplorationController` — click-to-move with a path preview, Tab / portrait for the leader, the
  party panel's chain and formation buttons (`PartyPanel.SetPartyControls`, icons `PartyIcons`), C for stealth, I for the
  inventory, L for the loot window (`LootPanel`, opened by itself after a fight; drop markers: `DropLayer`); the camera
  centers on a hero only on a portrait click, Tab or a new map — never on a walk click. During a fight the party panel marks the outside heroes **Exploring**; clicking
  one gives it the board. With `--players-ai`, `ExplorationBrain` leads the party toward the nearest enemy so headless
  runs reach combat. `ShowCombatRange` draws the fighters' combat range (`CombatRange.Cells`).
- **Map content:** placeholder tiles in `assets/placeholder/maps/`. Each map scene has a `Terrain` layer (floors,
  walls, pits) and an optional `Props` layer over it (objects on transparent tiles from `props_atlas.png`, source 3), so
  one prop sits on any floor; a cell's walkable / blocks_sight combines both tiles (`ContentMapper.ToGridMap`).
  `ruined_village` is a 78×36 map ringed by forest (the broken chapel, its cemetery and churchyard behind a wall on its
  east side). `map_atlas.png` (source 2) rows 8–10 hold the forest road, chapel and cottage floors, rows 13–17 the 3×3
  fountain, the garden, wall breaches and two animated fire tiles — 4 frames each in columns 0–3, random start times —
  that the TileMapLayer plays by itself.
- **Campaign:** `game/Battle/Campaign` (static, in memory; saved to disk by §4.11) keeps each visited map's `BattleEngine` by encounter path and
  the travelling party. Travelling reloads the battle scene: a kept engine is resumed (no `Start()`), a new one is built
  with `BattleSetup.Campaign` and started, then `BattleEngine.Arrive(party, entry, facing)` swaps the map's hero units for
  the travelling ones (one `Unit` object per hero across maps) and places them. Views are spawned from that state (the
  fallen hidden, surviving objects with their visuals). Exits, entries and signs are game data
  (`EncounterResource.Exits` / `Entries` / `Signs`); Core knows only `Arrive`, `BattleSetup.Campaign` and
  `UnitPlacement.Hidden` (`Unit.IsHidden`, cleared on joining a combat). Campaign maps live in `content/campaign/`.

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
  and Wet for lightning, Slow for Drop, Overheated / Frostbite / Levitated for their payoffs, Scorched / Chilled for an overload, oil for heat), and
  subtracts its cost to the caster (Mana, Heat, other resources), adding the Heat a cold spell gives. Options are compared **per action token**; a cast
  needs a gain of at least 0.5 before its cost. Conditions are valued from their effects (`ConditionValue`). Spells
  needing real planning (Shroud, Condense, Surge, Orbit Lock, Wind, zone-only spells — Warp Field, Hush, Slipstream — and Transmute, Transpose, Fixation,
  Diffusion, Solidify) are not used.
- **MeleeBrain:** casts when its best cast beats its best swing now (or walking up to swing); otherwise attacks in
  reach; otherwise walks the planned path to the best attack cell. Keeps its melee weapon when it can strike this turn,
  otherwise equips a carried ranged weapon and throws.
- **RangedBrain:** casts when its best cast beats its best shot per token; shoots when a target is in range with LOS,
  otherwise moves to the reachable cell with range + LOS that needs the least planned movement and is farthest from
  enemies. A bow with no ammunition loaded is not a ranged option; a shooter never punches.
- **CasterBrain:** takes the best cast; otherwise moves to the cheapest casting cell; out of Mana it uses its weapon or
  the unarmed Strike.
- **Hazards:** planned paths (`AiContext.ReachableIgnoringBudget`, `Pathfinder` `extraCost`) count each burning cell
  entered as 4 extra movement points and opportunity attacks as 6; walks are issued in legs so the engine's cheapest
  path keeps to the plan. Oil is already a path end, and a ranged unit never counts a steam cell as a firing cell.
- **ConsumableBrain:** uses a healing or mana item when nothing would be wasted, or in an emergency.
- **AidBrain** (heroes only, around the consumable wrapper): helps a Downed ally first — Administer or Stabilize when
  beside it, else walks beside it keeping the tokens. Enemy brains attack Downed heroes only when no standing target
  is valid (`AiScoring.BestAttack`).
- **No casting with HP** (project decision: the AI doesn't weigh Corruption): `AiContext.Validate` refuses a cast the
  unit could only pay with HP, `AiScoring` skips such spells, and `ReactionBrain.Policy` declines such
  reactions.
- **ReactionBrain:** AI units take every other reaction offered.
- `AiContext` caches the planned and walkable areas until the board changes; `AiTactics` holds shared helpers.

### 4.9 Configuration
- Rule numbers live in `RulesConfig` (`Magic`, `Attributes`, `Conditions`, `Exploration`) or in content
  (`content/units`, `weapons`, `ammunition`, `consumables`, `gear`, `abilities`, `spells`, `encounters`). Code has
  no rule numbers of its own; the values are the Rulebook's.
- Spell numbers are fields of the spell resources (costs, `CostTokens`, range, area shape and size,
  effect resources).

### 4.10 Content pipeline

```
content/*.tres  ──(Godot loads)──►  game/Data Resources  ──ContentMapper──►  Core definitions
                                                                                │
   BattleSetup(map, placements, water, ground, mode) ◄──────────────────────────┘
        │  SetupValidator (throws on content errors)
        ▼
   BattleEngine
```

1. **Resources:** every content file is a `[GlobalClass]` Resource in `game/Data` (`UnitResource`, `WeaponResource`,
   `AmmunitionResource`, `ConsumableResource`, `GearResource`, `AbilityResource`, `SpellResource` with one
   `SpellEffectResource` subtype per effect kind, `EncounterResource` with `UnitSpawnResource`s). Resources hold data
   only.
2. **Mapping:** `ContentMapper` turns the encounter into `EncounterContent` (placements, water, ground, mode) and the
   board's `TileMapLayer` into a `GridMap` (tile custom data `walkable`, `blocks_sight`). Malformed data (bad dice, a
   missing field) throws with the resource path.
3. **Validation:** Core's `SetupValidator` rejects content that breaks a rule the code can check (start cells, ranges,
   duplicate ids, attributes, school costs, inventory rules) with an exception naming the unit or cell.
4. **Adding content:** a new unit, weapon, spell or encounter is a new `.tres` built in the inspector from existing
   resource types (`game/Data/README.md` → "Adding a new enemy"). Only a new *kind* of effect needs a Core
   `SpellEffect`, its executor case and a matching `SpellEffectResource` (with dice: a `WithDiceSteps` override, §4.1).
5. **Visuals:** a unit's `VisualScene` and `Portrait`, an item's `Sprite` and an ability's `Icon` are content too; the
   visual libraries are in `content/visuals/` and `content/themes/`.

### 4.11 Saving

- **What:** only the campaign is saved (`game/Battle/Campaign`, §4.7), at any moment while exploring or on a hero's turn
  in a combat, with no reaction waiting — never on an enemy's turn or after the end.
- **Slots** (`game/Battle/SaveSlots`): the quicksave (F5 saves, F9 loads), three autosaves and three manual slots, as
  JSON in `user://saves/<slot>.json` (a custom user dir: `%APPDATA%/ProjectCRPG/saves/` on Windows; never rename
  `config/custom_user_dir_name`, or every save is lost) with a `<slot>.png` thumbnail of the screen. In a battle the
  HUD's gear menu has Save game and Load game (campaign only), each opening `game/UI/SaveLoadPanel`; the main menu's
  Load game shows the slots in its own load panel. Each row shows the thumbnail, map, party level, play time and the
  local save time. Loading in a battle reloads the scene.
- **Autosave:** on entering a map — the campaign's start and every travel, not a load — at the first moment a save is
  allowed there, to the next autosave slot (an empty one, else the oldest). Headless runs write none.
- **Safe writes** (`Core/Saving/SaveStore`): a save goes to `<slot>.json.tmp`, is flushed to disk, then replaces the
  slot in one step (`File.Replace`), the replaced save kept as `<slot>.json.bak`. A damaged or missing file is read from
  its backup, and the player is told.
- **Format** (`Core/Saving/SaveFile`): `{ format, gameVersion, meta, data }` — `SaveMeta` is the slot list's header (UTC
  time, play time, map, party level, heroes); `CampaignSave` is the campaign: the first and current map by id, the
  completion flag, and one `SavedMap` per visited map (its `BattleSnapshot` and switched-off reactions). The game
  version comes from Project Settings → Application → Config → Version ("dev" when empty) and is for bug reports only.
- **Old saves are upgraded, never refused** (`Core/Saving/Migrations`): reading parses the JSON, runs one step per older
  format on the raw JSON, then reads the records. Only a save from a newer game is refused. A new field with a default
  is no new format; a rename, a removed field or enum name, or a new meaning is: bump `SaveFile.CurrentFormat`, add the
  step, and keep a real save of the old format as a fixture first (`Saving/Migrations/README.md`). Tests hold the line:
  `SaveShape.txt` lists every saved field and enum name and fails on any change; every format has a fixture that loads;
  every older format has a step.
- **Stable ids:** content is named by id, maps by `EncounterResource.Id` (not by path: a map file may move), so ids are
  never changed once released. A rename adds a line to `content/settings/save_aliases.tres` (old → new, per kind: items,
  units, conditions, maps; `game/Data/SaveContent`).
- **Snapshot:** `BattleEngine.Capture()` writes what a map changes — units (cell, facing, HP, pools, turn resources,
  reaction, conditions, items, gold, stock, stealth, Downed state…), raised objects, ground and area effects, drops,
  initiative, active unit, combatants, the trail. The map, homes and definitions come from the setup.
  `BattleEngine.Restore(setup, snapshot, items, dice, reactions, aliases, warnings)` builds the engine from the same
  content and applies the snapshot; it is never started again. Items are found by id: the map's own, else
  `game/Data/ItemCatalog` (every item in `content/`).
- **Content changed since the save:** a restore never fails on it; each change is a warning, shown once in a notice when
  the map opens. An item or condition the game no longer has is dropped; a unit no longer on the map is left out; a unit
  the map's encounter gained stays out of a visited map (new units appear only on maps not visited yet); a unit or drop
  on a cell that is no longer walkable moves to the nearest free one; maxima follow today's rules (Mana from the level,
  Heat and components from the gear, Kinetic from the definition, HP capped at the maximum). A map the game no longer has
  is dropped, unless it is the current one, which fails the load.
- **Loading:** `Campaign.Load` keeps every map's saved state; a map is rebuilt from it the first time it is shown (the
  current map at once; others when the party travels there, where `Arrive` puts in the travelling heroes). A combat
  loaded mid-turn replays `BattleStarted`, `RoundStarted` and `TurnStarted` to the HUD only; units spawn with their
  condition badges. Dice are seeded anew: a loaded game doesn't repeat the same rolls.
- **Save check:** `--check-saves[=folder]` (`game/Battle/SaveCheck`, §12) loads every save in the folder (the player's
  by default) against today's content, prints each warning and fails on a save that can't load — run it on the fixtures
  before releasing a content update.

### 4.12 Debug cheats

- **What:** a debug and testing tool outside the Rulebook: F2 in a battle opens the cheat console
  (`game/UI/CheatConsole`); `help` lists the cheats (`game/Battle/CheatParser.Help`). Always on, in every build.
- **Engine:** a cheat is a `CheatCommand` (`Core/Battle/Commands`, its `CheatKind`) validated and executed like any
  command (`Core/Battle/Cheats`), so saving, the HUD and the log stay consistent: it records `CheatUsed`, then the
  ordinary events of what it changed (`UnitHealed`, `ResourceChanged` with cause `Cheat`, `LevelReached`,
  `UnitDefeated`, `UnitTeleported`…); deaths, turn and combat ends follow as after any command. Refused while a
  reaction waits or after the battle ends.
- **Who:** fixed when the console opens — the target is the unit under the mouse, else the acting hero (or the exploring
  leader); `tp` moves the acting hero / leader to the cell under the mouse; `tokens` is the acting unit's; `level` and
  `xp` are the whole party's (no target needed).
- **When:** on a hero's turn the cheat is that turn's command (`PlayerTurnController.Submit`); while exploring, the next
  world clock request (`ExplorationController.Submit`); never on an AI turn (the console says "Not now").
- **Options** (case-insensitive; `[n]` optional, `<n>` required; aliases in parentheses):

  | Cheat | What it does |
  |---|---|
  | `help` (`?`) | lists every cheat |
  | `clear` | empties the console |
  | `level <1-12>` (`lvl`) | sets the whole party's level, up or down (XP to the level's threshold; HP and Mana follow) |
  | `xp <n>` | gives every hero n XP; levels follow |
  | `hp [n]` (`heal`, `life`) | heals n HP, full without n; a Downed or Unconscious hero gets up |
  | `damage <n>` (`dmg`, `hurt`) | deals n plain damage (no roll, no Resistance) |
  | `kill` | takes the target to 0 HP (a hero goes Downed; a Downed hero falls Unconscious) |
  | `killall` | defeats every living enemy on the map (drops, XP; may end the combat or battle) |
  | `remove` (`bench`) | takes the target out of play for the rest of the map: 0 HP, not Downed or Unconscious, so off the board — no turns, not carried to the next map, no drops or XP (to test with fewer heroes) |
  | `mana [n]` | sets Mana, full without n |
  | `kinetic [n]`, `heat [n]` (`thermal`) | sets Kinetic / Heat, full without n (full Kinetic doesn't make it Charged) |
  | `catalyst [n]`, `solvent [n]`, `precipitate [n]` | sets a Chemistry component, full without n |
  | `magic` (`pools`) | fills every pool the target has |
  | `tokens [n]` (`ap`) | sets the acting hero's action tokens, the turn's count without n |
  | `reaction` | gives the reaction back |
  | `gold <n>` | adds n gold (negative takes; never below 0) |
  | `item <id> [qty]` (`give`) | puts qty (1) of an item in the bag |
  | `items [text]` | lists item ids and names (those containing text) |
  | `cond <id>` (`condition`) | gives a condition with its own duration |
  | `conds` (`conditions`) | lists condition ids and names |
  | `cleanse` | removes every condition |
  | `tp` (`teleport`) | moves the acting hero / leader to the free walkable cell under the mouse |
  | `full` (`restore`) | full HP (gets up), every pool full, tokens on its turn, reaction back, no conditions |
  | `god` (`godmode`) | toggles god mode on the target (`Unit.GodMode`, saved): its Strides, abilities, items and equipping spend no tokens; its spells (reactions too) take nothing from its pools or HP (`StateOps.PayCost`), though a Draw still spends the Charged it takes and still needs them, and no Charged from spent Kinetic; it may cast a spell any number of times a turn. Turning it on fills every pool (and the tokens, on its turn); the reaction, ammunition and consumables are still used |

  Refusals print the reason (e.g. `level` on an enemy, `tokens` off its turn, `tp` onto a unit, `hp` at full HP).

---

## 5. UX and presentation

All highlight and preview data comes from **Core queries** (§3.3), so visuals never disagree with rules.

| Mode | What is shown |
|---|---|
| **Idle (my turn)** | Active unit marked. Hovering a unit shows its name; right-clicking it (or its portrait) opens the unit sheet; hovering a cell shows its terrain. |
| **Move** | Border around the reachable area. Hovering a cell shows the **real path**, its cost and the Stride tokens it needs, and warns about opportunity attacks. |
| **Targeting** | Border around the cells in range; **valid targets** outlined; for a ranged ability that needs LOS, a line to the hovered target (red and cut at the first blocking cell when blocked). Hovering a target: Hit and Graze chances, damage range, cost to pay, the conditions a Hit gives, or why it is not allowed. Area spells tint their cells and list each unit reached with its odds (`PreviewArea`); wall and cell spells tint the cells they would fill; Fusion and Diffusion tint the cells their flash or spread reaches around the hovered unit (`GetReachCells`). |
| **Extra picks** | After the target, spells that need choices (wet cells, clouds, Matter's cells, a destination, a second unit, the Charged that pays, a named option) outline the valid cells (only those that keep a connected group connected: Solidify, Transpose); clicking picks or unpicks; a **Done** button beside the spells (disabled, with the reason, while the picks can't be cast) or clicking the target again casts; Escape goes back one step. |
| **Enemy turn** | Input disabled. The active enemy is marked; its moves and attacks are animated. |

**Controls**
- Left click a cell → move. **Click** an action bar button → select an ability (no number-key shortcuts). Left click
  a target → use it; a spell on oneself (target Self) casts on the click that selects it. Casting closes the school
  popup. Clicking the selected button again, right click (not on a unit) or `Esc` cancels.
- Right click a unit or a portrait → the **unit sheet** in the middle of the screen, one column: portrait,
  name in its faction's colour, Defense and reaction, level and XP; HP, Mana, Stride and pools; condition chips;
  attributes; resistances and vulnerabilities; the inventory's equipment slots (read-only); ability and spell icons.
  Every icon has its tooltip. ✕, `Esc` or a right click on empty ground closes it.
- `Space` / **End Turn** → end the turn. `I` → inventory (own turn or exploring; click a bag item to equip,
  double-click a consumable to use it, click a filled slot to unequip). `L` → loot window (exploring). `Tab` → next
  leader (exploring).
- Camera: `WASD` pan, mouse wheel zoom, middle-drag pan (edge pan available, off by default).

**Action bar:** the unit's status (weapon, token pips, Stride points, pools), then buttons grouped by weapon and by
school (empty groups hidden), then the bag and End Turn. Buttons show damage, range and the cost that would be paid now
(token pips, Mana, school resource, or HP when casting with HP); disabled buttons explain why on hover. A **reactions
button** opens a panel of the unit's reactions as toggles (on: the prompt asks; off: declined without asking).

**Reaction prompt:** when a player unit may react, the battle pauses and a panel names the window, the reactor, the
trigger and each option with its cost (one column per reactor); one click resumes. The action bar is hidden meanwhile.

**HUD:** the party on the left (a portrait per hero, its frame showing its state; the chain and formation buttons), the combat's turn order
with portraits (top center, combat only; right-clicking a portrait or card opens the unit sheet),
combat log (right), target tooltip (follows the mouse), dice tray (bottom, above the action bar), loot window, end screen with restart.

**Feedback:** floating text for costs, resource changes, Heat gains, conditions gained and lost, reactions and pushes;
temperature is shown by condition chips (Scorched, Chilled, Overheated, Frostbite); condition chips above the HP bar
(`ConditionBadges`); ground states and area effects are tinted overlays (`GroundLayer`); pushed units slide cell by
cell.

All highlight colors live in a theme resource (`HighlightStyles.tres`), not in code.

---

## 6. Art & presentation

| Phase | Visuals | State |
|---|---|---|
| v1 | Colored shapes, tinted squares, labels, built-in UI theme | Kept as the fallback visual |
| v2 | Sprites with idle / walk / attack / hit / death, 8 facings; tile art via `TileMapLayer` | Placeholder sprite sheets and portraits for every unit; placeholder icons for every ability; pipeline for real art ready |
| v3 | VFX per ability, sound, UI art | Projectiles and impact rings; bolt projectiles for spells; placeholder terrain overlays and condition chips |

**Rule:** going from one phase to the next touches only the `Presentation` folders and data resources — never Core,
never the battle controller's logic (§7).

- **Style:** top-down pixel art, 64 px cells; sprites may be taller than a cell. Textures use the Nearest filter.
  The look is clean, colourful and well lit.
- **Palette:** every colour comes from **DB Aurora** (DawnBringer, 256 colours), listed in
  `assets/palette/db_aurora.hex`: tiles, props, sprites, portraits, icons, and the colours set in code, themes and VFX
  scenes. In-between colours are allowed only where they come from rendering: alpha, fades, glows, blending, or
  `modulate` tints that darken (such as a dimmed unit).
- **Resolution:** 1920×1080 base, `canvas_items` stretch, UI built with containers / anchors.
- **Sprites:** up to **8 facings**; units face the way they step and attack; a missing direction uses its mirror,
  flipped. Character sheets are drawn empty-handed; the weapon is the weapon's own sprite, shown only while a weapon ability
  swings (`AbilityUsed.Source == Weapon`).
- **Art pipeline:** exported frames (facing right) go in `assets/art/<unit>/` with a `sprite.json`;
  **Project → Tools → CRPG: Build unit sprite frames** (`addons/crpg_tools`) builds `<unit>_frames.tres`, including the
  attack's impact frame and weapon hand positions per facing. The HP bar follows each sprite's height.
- **Heat looks:** a unit with the Heat pool may have three looks — Ice, Warm, Fire, by thirds of its max Heat
  (`HeatStage`). Its visual lists three `SpriteFrames` with the same animations (`SpriteUnitVisual.HeatFrames`) and its
  `UnitResource` three `HeatPortraits`. Each Heat `ResourceChanged` swaps the sprite (keeping the animation's place) and
  the HUD portraits; the battle starts in the look of the unit's current Heat.

---

## 7. Designing for animation and art

**Logic finishes instantly; presentation takes time; the controller waits for presentation.**

1. `engine.Execute(cmd)` returns e.g. `[AbilityUsed, AttackRolled, DamageDealt, UnitDefeated]`.
2. `EventPlayer.PlayAsync(events)` runs each event's presenter **in order** and awaits it; a run of consecutive `AttackRolled` (an area's one roll) plays together.
3. Presenters drive unit visuals **through an interface**:

   `IUnitVisual` (`game/Presentation/Units/README.md`): play move / slide / ability / hit / miss / death (each a `Task`
   the presenter awaits; abilities complete on the impact frame), and set facing, state and weapon sprite.

4. `ShapeUnitVisual` (circle + tweens) is the fallback; `SpriteUnitVisual` plays sprite animations. Swapping = change
   the visual scene a `UnitResource` points to. No other code changes.
5. Abilities carry a `VisualId` (`"slash"`, `"arrow"`…). `VfxLibrary` maps it to an effect scene; unknown ids fall
   back to a default effect. Each spell has its own scene in `content/vfx/` (a configured `SpellEffect`), which also
   names the caster's body motion (`AbilityMotion`: cast, raise, sweep); weapon and innate abilities use the swing.
6. A unit view is `UnitView` → visual (implements `IUnitVisual`) + `HealthBar` + condition chips. They update from
   events, not from Core objects.
7. **Never** put timing (timers, tweens) in `Battle/` or Core. Never decide game outcomes in a presenter.
8. Map art: terrain is a `TileMapLayer` whose tile custom data has `walkable` and `blocks_sight`; `ContentMapper`
   converts it to a Core `GridMap`. Changing tile art never changes rules.

---

## 8. Project & folder structure

```
/                    Godot project root (project.godot, ProjectCRPG.sln, ProjectCRPG.csproj, Directory.Build.props)
├── CLAUDE.md        how an agent session starts (reading order, commands, rules)
├── docs/            Rulebook, SpellDesign, PROJECT_SPEC (this file), CODEMAP
├── src/Crpg.Core/   pure C# rules library — folders listed in CODEMAP
├── tests/Crpg.Core.Tests/   xUnit; mirrors Core folders; includes the docs tests
├── game/            Godot-side code + scenes, by feature — folders listed in CODEMAP
├── content/         data only: units/ weapons/ ammunition/ consumables/ gear/ abilities/ spells/ encounters/ maps/
│                    visuals/ themes/ settings/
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
  file isn't mentioned in its README, or a folder is missing from CODEMAP. `DocsReferencesTests` fails if a file
  mentions the deleted magic spec, or a `Rulebook §` / `PROJECT_SPEC §` citation names a section that doesn't exist.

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
- Names are the Rulebook's (units, items, spells, conditions, terms) in types, members, content ids and UI text.

**Godot-specific**
- Godot 4 API only. Node and Resource classes are `public partial class` with file name = class name.
- UI and unit views are **scenes** (`.tscn`) with scripts attached. Code-only node trees only for tiny dynamic things
  (floating text, highlight quads, resource bars, chips).
- Containers / anchors for UI — no hard-coded screen positions.
- Signals for UI → controller intents.
- `[Export]` references instead of `GetNode("path")` strings where possible.
- Only `GridLayout` converts between cells and pixels.

---

## 11. Testing and definition of done

### 11.1 Core unit tests
- Every Rulebook rule the code implements has at least one test, named after the rule, e.g.
  `Attack_Natural20_AlwaysCriticalAndDoublesDice`, `Octagonal_ThreeDiagonals_Costs4`, `Move_CannotCutCornerBetweenWalls`.
- `FixedDiceRoller` makes every roll deterministic. Battles are built from text maps with `TestContent` helpers
  (`tests/Crpg.Core.Tests/README.md`).

### 11.2 Scenario tests
- Full battles simulated headless with seeds: AI vs AI ends with a winner, no exceptions, no two units in one cell, no
  negative resources, and the same seed replays the same battle.
- AI scenario tests check choices on small maps (who to attack, friendly fire, hazards).

### 11.3 Manual checks
- There is no checklist file. What only a person can check in Godot (looks, feel, input, UI flows) is named in
  the task's final reply.

### 11.4 Definition of done (every task)
1. `dotnet build` succeeds with zero warnings.
2. `dotnet test` passes (includes the docs tests).
3. Folder READMEs and `CODEMAP.md` updated for any added / changed / removed public member.
4. The Rulebook updated for any rule change; this document for any structural change.
5. No unrelated changes.

---

## 12. Tooling and commands

| Task | Command |
|---|---|
| Build (zero warnings) | `dotnet build` |
| Tests | `dotnet test tests/Crpg.Core.Tests/Crpg.Core.Tests.csproj` |
| Headless battle | `<Godot console exe> --headless --path . --quit-after 30000 -- --encounter=res://content/encounters/sandbox.tres --players-ai` |
| Save check | `<Godot console exe> --headless --path . --quit-after 60000 -- --check-saves=res://tests/Crpg.Core.Tests/Saving/Fixtures` (no folder = the player's saves; exit code 1 when a save can't load, §4.11) |
| Sprite frames | Godot editor: **Project → Tools → CRPG: Build unit sprite frames** (also a CLI entry, `addons/crpg_tools/README.md`) |

- **Run overrides** (`game/Battle/RunOverrides.cs`): `--encounter=res://…`, `--players-ai`, `--seed=N`, `--check-saves[=folder]` after `--`
  change `battle_settings.tres` for one run; the settings file is never edited for a test run.
- Headless runs print `Encounter: …, seed: N` and `Battle over in round R: <Faction> wins.`; `--quit-after` ends them
  if the battle doesn't. Agents never open the game window (no windowed runs, screenshots or movie captures).
- The Godot executable's path is in `CLAUDE.md`.

---

## 13. Development history

The milestone table is in the root [`README.md`](../README.md) ("How it was built"). Ideas not in the game yet
are listed in Rulebook §20.

---

## 14. AI agent working rules

- One task = one small, testable change. Don't add features not asked for; list suggestions at the end instead.
- Follow the reading protocol (§9). If you've opened more than ~6 source files for one task, stop and say why.
- If a command fails twice, stop and report — don't loop.
- Limit command output (e.g. `dotnet build 2>&1 | Select-String "error|warn" | Select-Object -First 20`).
- Never edit `.godot/`, `*.uid` or generated files. `project.godot` and `.csproj` only when the task requires it.
- Commit only when asked.
