# Project Specification — Project-CRPG (Godot 4 .NET)

> **Status:** draft v0.1 — the source of truth for building the new project.
>
> **For AI agents:** read §0 first. Do not read source code before reading the docs it points to.

---

## 0. How to use this document (agents read first)

1. This file defines **what** the game is (§1–§5) and **how** the code is organized (§6–§11).
2. Before touching code, read [`docs/CODEMAP.md`](CODEMAP.md), then the `README.md` of the folder you
   will work in (§9). **Open a `.cs` file only if you are going to change it or the README is insufficient.**
3. Rules in §3 are exact. If the code disagrees with §3, the code is wrong (or §3 must be updated first).
4. Work one milestone task at a time (§12). "Done" = builds, tests pass, folder READMEs updated (§11.4).

---

## 1. Vision

A **turn-based tactical CRPG** on a square grid, using **dice-based rules inspired by D&D 5e**.
The player controls a party of characters fighting enemies in small encounters.

- Weapons grant **abilities** (e.g. *Slash*, *Shoot*). Each ability deals a number of dice of damage.
- Every character has an **Armor Class** (natural armor) that attacks must beat to hit.
- On its turn each character has **one Move** and **one Action** (an Action uses an ability).
- Distances for movement and ability range use an **octagonal grid metric** (§3.3).
- Movement and ability ranges are **highlighted** on the board.
- v1 uses **simple placeholder visuals** (shapes drawn in Godot). The architecture must let us
  replace them with **sprites, animations and VFX later without changing game logic** (§7).

**Project name:** ProjectCRPG

### 1.1 Scope of v1 (first playable)

| In v1 | Out of v1 (later) |
|---|---|
| One encounter on one hand-made map | Campaign, world map, story, dialogue |
| Party of player characters vs. enemies | Inventory UI, loot, shops |
| Melee and ranged attack abilities | Spells, areas of effect, status effects |
| Initiative, Move + Action per turn | Bonus actions, reactions, opportunity attacks |
| Reachable-area and range highlighting | Fog of war |
| Simple enemy AI (melee / ranged) | Advanced AI (flanking, focus fire) |
| Win / lose / restart | Save / load, leveling, XP |

---

## 2. Glossary

| Term | Meaning |
|---|---|
| **Cell** | One grid square. Position = `GridPos(X, Y)`, origin top-left, X right, Y down. |
| **Unit** | Anything that takes turns in combat (hero or enemy). |
| **Faction** | `Player` or `Enemy` (later: `Neutral`). |
| **Ability** | Something a unit can do with its Action (attack, later heal, etc.). |
| **Weapon** | Equipment that grants one or more abilities. |
| **Dice expression** | `NdS+B`, e.g. `1d8+3`: roll N dice with S sides, add B. |
| **AC** | Armor Class. An attack hits if `d20 + attack bonus ≥ AC`. |
| **Move** | Per-turn resource: walk up to `Speed` movement points. |
| **Action** | Per-turn resource: use one ability. |
| **Octagonal distance** | Grid distance where diagonals alternate cost 1, 2, 1, 2… (§3.3). |
| **Battle event** | Immutable record describing something that happened (moved, rolled, damaged…). Used to drive visuals. |

---

## 3. Game rules (exact)

### 3.1 Dice

- Dice are written as `DiceExpression(Count, Sides, Bonus)`, parsed from strings like `"2d6+1"`.
- All randomness goes through `IDiceRoller`. Production uses a **seeded** RNG (so a battle can be replayed
  from a seed); tests use a fixed-sequence roller.
- `d20` is a single 20-sided die roll.

### 3.2 Unit stats

Every unit has:

| Stat | Type | Meaning |
|---|---|---|
| `MaxHp` | int | Hit points. At 0 HP the unit is defeated (§3.8). |
| `ArmorClass` | int | Natural armor. Target number for attacks. |
| `Speed` | int | Movement points per turn (in octagonal cost units = cells). |
| `InitiativeBonus` | int | Added to the initiative d20. |
| `Abilities` | list | From equipped weapons (+ innate abilities, see below). |

Do we use D&D ability scores (STR, DEX, CON, INT, WIS, CHA) with modifiers? **Proposal:** v1 does not use ability scores from D&D. Attack/damage bonuses are written directly on each ability, and initiative
uses `InitiativeBonus`. Ability scores can be added later as a stat block that *computes* these bonuses,
without changing the combat resolver.

`Speed`. **Proposal:** 6 unities

Units can have **innate abilities** (no weapon, e.g. a wolf's *Bite*)? **Proposal:** yes —
`UnitDefinition.InnateAbilities` plus abilities from weapons.

How many weapons can a unit hold? A unit **carries** any number of weapons (its inventory) but holds **one in hand**;
only the equipped weapon's abilities (plus innate ones) are usable. See §3.12.

### 3.3 Grid and octagonal distance

- The map is a rectangle of cells. Each cell has terrain flags: `Walkable`, `BlocksSight`.
- **Step cost:** orthogonal step = 1. Diagonal steps **alternate 1, 2, 1, 2, …** (the first diagonal costs 1,
  the second 2, the third 1, …). This approximates real distance (D&D "5-10-5" rule).
- **Octagonal distance** between two cells (no obstacles):
  `dx = |x1-x2|, dy = |y1-y2|  →  distance = max(dx, dy) + floor(min(dx, dy) / 2)`
- **This one function is used for every range check** (movement preview, ability range, AI). There is no
  other distance metric in gameplay code.
- Adjacent cells (including diagonals) are distance 1, so **melee range 1 includes diagonals**.
- **Corner cutting:** a diagonal step is **not allowed** if either of the two orthogonal cells it passes
  between is not walkable. 
- **Diagonal parity during a turn:** the 1-2-1-2 counter continues across all movement of the same turn
  (movement can be splited) and resets at the start of the unit's turn.

Display unit for distances: cells.

Map size. **Proposal:** defined per map (no global constant); first map ~40×40.

### 3.4 Movement

- A unit's Move lets it walk along a path whose total step cost ≤ remaining movement points.
- Paths are found with Dijkstra/A* over the step costs above (tracking diagonal parity).
- **Blocking:** walls block. Other units' cells cannot be entered.
- units cannot pass **through** other units.
- A unit always ends on an empty walkable cell (never two units in one cell).
- The Move can be **split** (walk 2, attack, walk 4)? **Proposal:** yes — `Speed` is a pool of points
  spent across the turn; "one Move" means one pool per turn.

### 3.5 Abilities

An ability definition contains:

| Field | Meaning |
|---|---|
| `Id`, `Name`, `Description` | Identity and UI text. |
| `Kind` | `MeleeAttack`, `RangedAttack` (later: `Heal`, `Buff`, `Area`). |
| `MinRange`, `MaxRange` | Octagonal distance from user to target. Melee: 1..1. |
| `RequiresLineOfSight` | Ranged: true. Melee: true (an adjacent diagonal is hidden only between two sight-blocking corners — see §3.6). |
| `TargetRule` | `Enemy`, `Ally`, `Self`, `AnyUnit`, `Cell`. v1 attacks use `Enemy`. |
| `AttackBonus` | Added to the d20 attack roll. |
| `Damage` | Dice expression, e.g. `1d8+3`. |
| `DamageType` | `Slashing`, `Piercing`, `Bludgeoning` (later: elements). |
| `Cost` | `Action` (later: `BonusAction`). |
| `VisualId` | String key for presentation (animation/VFX lookup). Has no gameplay effect. |
| `ConsumesWeapon` | Using it removes the granting weapon from the inventory, hit or miss (e.g. a thrown lance). |

Ability limits: **Proposal:** unlimited in v1; add `UsesPerBattle` / `Cooldown` fields later.

Ranged attacks against an adjacent enemy: allowed normally

Damage types: do resistances/vulnerabilities exist? **Proposal:** field exists, no effect in v1.

### 3.6 Line of sight (LOS)

- LOS is checked from the center of the user's cell to the center of the target's cell.
- Cells with `BlocksSight` block LOS. **Units do not block LOS.**
- Algorithm: supercover line (all cells the segment touches) — symmetric (A sees B ⇔ B sees A).
- **Permissive corners:** where the line passes exactly through a cell corner, it is blocked only if **both** cells
  beside that corner block sight. One wall corner never blocks sight or attacks (D&D / roguelike convention);
  moving diagonally past a corner is still forbidden (§3.3).
- Cover (half / three-quarters, +AC)? **Proposal:** not in v1 (a later option: +AC when one corner cell blocks).

### 3.7 Attack resolution (D&D style)

Given attacker A, target T, ability X (validated as in §3.9):

1. Roll `d20`.
2. **Natural 1** → miss (no matter the bonus). **Natural 20** → hit and **critical**.
3. Otherwise **hit if `d20 + X.AttackBonus ≥ T.ArmorClass`**.
4. On hit: damage = roll `X.Damage` dice + bonus. On a **critical**, roll the dice **twice as many times**
   (the flat bonus is added once).
5. Damage is never below 0. minimum 1 damage on hit? **Proposal:** minimum 1.
6. Subtract from T's HP (floor 0).

Preview numbers shown in the UI (computed by Core, not UI):
- **Hit chance** = `clamp((21 - (AC - AttackBonus)) / 20, 0.05, 0.95)`
- **Damage range** = `[Count*1 + Bonus, Count*Sides + Bonus]`

A **miss** (rolled and failed) is a real event shown as "Miss". An **invalid** attempt (out of range,
no LOS, no Action left) is **rejected before any roll** and **costs nothing**.

### 3.8 Defeat

- At 0 HP a unit is **defeated**: removed from turn order, its cell becomes free, its view plays death.
- Downed / death saving throws for heroes (D&D)? **Proposal:** not in v1 — 0 HP = defeated.

### 3.9 Turn structure

```
Battle start → roll initiative for every unit (d20 + InitiativeBonus)
            → sort descending
Round loop:
  for each living unit in order:
    TurnStart: refresh resources (Move points = Speed, Action = 1, diagonal parity = 0)
    unit acts: Move and Action in any order, any number of moves while points remain
    TurnEnd: player presses "End Turn" (or AI finishes)
  next round
Battle end: when one faction has no living units → Victory / Defeat
```

- Initiative ties. **Proposal:** higher `InitiativeBonus` first, then Player faction first, then
  stable unit order.
- Re-roll initiative each round? **Proposal:** no, rolled once per battle (D&D).
- Auto-end the turn when Move and Action are both fully spent? **Proposal:** no, always a button press
- An action is legal only if: it's the unit's turn, the unit is alive, it has the resource, and the
  ability/move-specific checks pass. All checks live in **one validator** (§6.3) used by both UI previews
  and execution.

### 3.10 Party

- Party size. **Proposal:** up to 4 heroes in v1 (the first encounter can use 2).
- The player controls every hero on that hero's turn.
- Starting heroes and enemies (names, stats, weapons). **Proposal for first encounter:**

| Unit | Faction | HP | AC | Speed | Init | In hand | Also carried |
|---|---|---|---|---|---|---|---|
| Fighter | Player | 24 | 16 | 6 | +1 | Longsword | Lance |
| Archer | Player | 16 | 13 | 6 | +3 | Shortbow | Dagger |
| Goblin | Enemy | 12 | 12 | 6 | +2 | Scimitar | Lance |
| Goblin Archer | Enemy | 8 | 13 | 6 | +2 | Shortbow | — |

| Weapon | Abilities |
|---|---|
| Longsword | *Slash* (melee 1, +5, 1d8+3 slashing) |
| Lance | *Pierce* (melee 1, +5, 1d8+3 piercing) ; *Throw* (ranged 1–6, +5, 1d6+3 piercing, **consumes the lance**) |
| Shortbow | *Shoot* (ranged 2–8, +5, 1d6+3 piercing) |
| Dagger | *Stab* (melee 1, +5, 1d4+3 piercing) |
| Scimitar | *Slash* (melee 1, +4, 1d6+2 slashing) |

Abilities belong to weapons and are generic: every unit holding a Shortbow uses the same *Shoot*. Units never get
unit-specific copies of a weapon's ability (per-unit modifiers would come from a future stat block, §3.2).

### 3.11 Enemy AI (v1)

AI produces the **same commands** a player would (§6.3); it never edits state directly.

- **Melee brain:** if an enemy is in range → attack the one with lowest HP. Else move along the cheapest
  path to the best cell adjacent to the nearest enemy (by path cost, not pixels), then attack if possible.
- **Ranged brain:** if a target is in range with LOS → attack. Else move to the reachable cell that
  gives range + LOS, preferring (1) least movement spent, (2) farthest from enemies. If none → approach.
- Target choice tie-break: lowest HP, then nearest.
- Should ranged AI retreat after shooting? **Proposal:** no in v1.
- **Weapons (§3.12):** the melee brain keeps the melee weapon in hand when it can reach and strike this turn;
  otherwise it equips a carried ranged weapon (e.g. the lance) and throws/shoots, moving first if needed; when
  unarmed it re-equips its best melee weapon. The ranged brain fights with its reusable ranged weapon and switches
  to a carried melee weapon only against an adjacent enemy it cannot shoot. The brain is chosen by the starting weapon.

### 3.12 Inventory & equipment

- Each unit has an **inventory** of weapons and **one equipped weapon** (or none: unarmed). It starts with
  `UnitDefinition.StartingWeaponId` (default: the first weapon) in hand.
- Usable abilities = the equipped weapon's abilities + innate abilities. Abilities belong to weapons and are generic.
- `EquipWeaponCommand(unit, weaponId)` equips a carried weapon on the unit's own turn. Its cost is
  `RulesConfig.EquipActionCost` / `EquipMoveCost`, **free by default**. Rejections: `WeaponNotCarried`,
  `AlreadyEquipped`, or not enough resources for the cost.
- An ability with `ConsumesWeapon` removes its weapon when used (hit or miss): event order is `AbilityUsed`,
  `WeaponLost`, `AttackRolled`, … The unit is then **unarmed** until it equips another weapon.
- UI: `I` opens the inventory **only during the player's own input turn**; it lists every carried weapon with its
  sprite and abilities; clicking one equips it. Weapon art belongs to the weapon (`WeaponResource.Sprite`), shown in
  the holder's hand — never baked into the character sprite.
- Later: thrown weapons dropped on the ground for pickup; loot; equip costs other than actions/movement.

---

## 4. Highlighting & interaction (UX)

All highlight data comes from **Core queries** (§6.3) so visuals can never disagree with rules.

| Mode | What is shown |
|---|---|
| **Idle (my turn)** | Active unit marked. Hovering a unit shows its tooltip (HP, AC). |
| **Move mode** (default when Move points remain) | Tint on every reachable cell. Hovered reachable cell: the **real path** cell by cell + cost ("4 / 6"). Unreachable cells not tinted. |
| **Ability targeting** (ability selected) | Tint on every cell within the ability's range. Cells in range **without LOS** shown in a different (dim) style. **Valid targets** outlined. Hovering a valid target: hit chance % and damage range. |
| **Enemy turn** | Input disabled. Active enemy marked. Its movement and attacks are animated. |

Controls (v1):
- Left click cell → move. Number keys `1..9` or action bar → select ability. Left click target → use.
- Right click / `Esc` → cancel targeting (or close the inventory). `Space` / "End Turn" button → end turn.
- `I` → open/close the inventory (own turn only); click a weapon to equip it (§3.12).
- Camera: fixed or pan/zoom? **Proposal:** `Camera2D` with pan (WASD/edge/middle mouse) + zoom.

All highlight colors/styles live in a theme resource (`HighlightStyles.tres`), not in code.

---

## 5. Art & presentation roadmap

| Phase | Visuals |
|---|---|
| v1 | Colored shapes for units, tinted squares for highlights, `Label`s for numbers, built-in Godot UI theme. |
| v2 | Sprites + `AnimationPlayer`/`AnimatedSprite2D` per unit (idle, walk, attack, hit, death). Tile art via `TileMapLayer`. |
| v3 | VFX per ability (`VisualId` → effect scene), sound, UI art. |

Rule: **going from v1 to v3 must only touch the `Presentation` folders and data resources** — never Core,
never the battle controller's logic. §7 explains how.

Art pipeline: exported frames (e.g. PixelLab, facing right) go in `assets/art/<unit>/` with a `sprite.json`;
**Project → Tools → CRPG: Build unit sprite frames** (`addons/crpg_tools`) turns them into `<unit>_frames.tres`,
including the attack's impact frame. Textures use the Nearest filter; the HP bar follows each sprite's height.
Sprites support **8 facings** (east, south-east, … north-east); units face the way they step and attack, and a
missing direction falls back to its mirror, flipped. Weapon hand positions per facing come from `sprite.json`.

Art style (pixel art - top-down view)? Affects tile size. **Proposal:**
top-down, 64 px cells, sprites may be taller than one cell.

Target resolution. **Proposal:** 1920×1080 base, `canvas_items` stretch, UI built with anchors/containers
(no absolute pixel positions).

---

## 6. Architecture

### 6.1 Layers and dependency rule

```
┌─────────────────────────────────────────────────────────────┐
│ Godot project  (Crpg)                                       │
│                                                             │
│  Presentation ──► Battle (controller) ──► Data (Resources)  │
│       │               │                       │             │
│       └───────────────┴──────────┬────────────┘             │
│                                  ▼                          │
├─────────────────────────────────────────────────────────────┤
│ Crpg.Core  (pure C# class library — NO Godot references)    │
│  Dice · Grid · Units · Abilities · Battle · AI              │
└─────────────────────────────────────────────────────────────┘
          ▲
          │ references
   Crpg.Core.Tests (xUnit)
```

1. **Core knows nothing about Godot.** No `using Godot;`, no `Vector2`, no `Node`. Enforced by being a
   separate `.csproj` without the Godot SDK.
2. **Core is the only place that holds game state and rules.** Godot nodes hold *views* of the state.
3. **State changes only through commands** (`Validate` → `Execute`). Execution returns **battle events**.
4. **Visuals react to events.** They may take as long as they want (animations); the controller waits for
   them before continuing.
5. **One source of truth per fact.** A unit's cell is stored only in Core `BattleState`. A view's pixel
   position is a copy derived from it via the single `GridLayout` mapper.

### 6.2 Core modules

| Module | Responsibility | Key types |
|---|---|---|
| `Dice` | Dice expressions and rolling | `DiceExpression`, `IDiceRoller`, `SeededDiceRoller`, `FixedDiceRoller` (tests) |
| `Grid` | Map, distance, paths, reachability, LOS | `GridPos`, `GridMap`, `Octagonal`, `Pathfinder`, `ReachableArea`, `LineOfSight` |
| `Units` | Unit definitions and runtime state | `UnitId`, `UnitDefinition`, `Unit`, `Faction`, `TurnResources` |
| `Abilities` | Ability/weapon definitions, targeting, resolution | `AbilityDefinition`, `WeaponDefinition`, `TargetRule`, `AttackResolver`, `AbilityPreview` |
| `Battle` | Battle state, turn order, commands, validation, events | `BattleState`, `BattleEngine`, `TurnOrder`, `ICommand`, `ValidationResult`, `IBattleEvent` |
| `AI` | Choose commands for AI units | `IAiBrain`, `MeleeBrain`, `RangedBrain`, `AiContext` |

### 6.3 The Core public API (the contract)

```csharp
public sealed class BattleEngine
{
    BattleEngine(BattleSetup setup, IDiceRoller dice);

    IReadOnlyBattleState State { get; }              // read-only view for UI/AI

    // ---- Lifecycle ----
    IReadOnlyList<IBattleEvent> Start();             // rolls initiative, starts first turn

    // ---- Queries (pure, no side effects; used for highlights, previews, AI) ----
    ReachableArea GetReachable(UnitId unit);                         // cells + cost + path to each
    IReadOnlyList<GridPos> GetAbilityRangeCells(UnitId unit, AbilityId ability);
    AbilityPreview PreviewAbility(UnitId unit, AbilityId ability, GridPos target);
        // → IsValid, Reason, HasLineOfSight, HitChance, MinDamage, MaxDamage
    ValidationResult Validate(ICommand command);

    // ---- Commands (the only way to change state) ----
    CommandResult Execute(ICommand command);
        // invalid → Rejected(reason), no state change, no resource spent
        // valid   → Accepted + ordered list of IBattleEvent
}

// Commands
record MoveCommand(UnitId Unit, GridPos Destination) : ICommand;
record UseAbilityCommand(UnitId Unit, AbilityId Ability, GridPos Target) : ICommand;
record EquipWeaponCommand(UnitId Unit, string WeaponId) : ICommand;   // §3.12
record EndTurnCommand(UnitId Unit) : ICommand;

// Events (immutable, ordered, enough data to animate without querying state)
record BattleStarted(IReadOnlyList<UnitId> TurnOrder);
record RoundStarted(int Round);
record TurnStarted(UnitId Unit);
record UnitMoved(UnitId Unit, IReadOnlyList<GridPos> Path, int CostSpent);
record AbilityUsed(UnitId User, AbilityId Ability, GridPos Target, string VisualId);
record AttackRolled(UnitId Attacker, UnitId Target, int NaturalRoll, int Total, int TargetAc, bool Hit, bool Critical);
record DamageDealt(UnitId Target, int Amount, DamageType Type, int HpAfter);
record UnitDefeated(UnitId Unit);
record TurnEnded(UnitId Unit);
record BattleEnded(Faction Winner);
record WeaponEquipped(UnitId Unit, string WeaponId);   // §3.12
record WeaponLost(UnitId Unit, string WeaponId);       // §3.12, e.g. thrown lance
```

Notes:
- `Execute` is **synchronous and instant**. Core has no timing, no `async`, no animation knowledge.
- `ValidationResult.Reason` is an enum (`NotYourTurn`, `NoActionLeft`, `OutOfRange`, `NoLineOfSight`,
  `InvalidTarget`, `Unreachable`, `Occupied`, …) — UI translates it to text.
- Identity across layers is `UnitId` / `AbilityId`, never object references to nodes.

### 6.4 Godot side

| Area | Responsibility | Key nodes/types |
|---|---|---|
| `Battle/` | Owns the `BattleEngine`; runs the turn flow; routes player intents and AI commands; feeds events to the presenter | `BattleController` (Node), `TurnFlow` (state machine) |
| `Presentation/Board/` | Terrain view, cell↔pixel mapping, highlights | `BoardView`, `GridLayout`, `HighlightLayer` |
| `Presentation/Units/` | One view per unit; visuals behind an interface | `UnitView` (scene), `IUnitVisual`, `ShapeUnitVisual` (v1) |
| `Presentation/Events/` | Plays battle events in order, awaiting each | `EventPlayer`, `IEventPresenter<T>`, one presenter per event type |
| `Presentation/Feedback/` | Floating numbers, projectiles, VFX | `FloatingText`, `ProjectileView`, `VfxLibrary` |
| `Input/` | Mouse/keyboard → player intents; targeting modes | `BattleInput`, `InputMode` (`Idle`, `Move`, `Targeting`) |
| `UI/` | HUD scenes: turn order, action bar, unit panel, log, tooltip, end screen | `Hud`, `TurnOrderBar`, `ActionBar`, `CombatLog`, `TargetTooltip`, `EndScreen` |
| `Data/` | Godot Resources for content + mappers to Core definitions | `UnitResource`, `WeaponResource`, `AbilityResource`, `EncounterResource`, `ContentMapper` |

### 6.5 Turn flow (controller state machine)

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

- Exactly one `async Task RunAsync()` loop, started from `BattleController._Ready()` and wrapped in
  try/catch that logs errors. **No `async void`** anywhere else.
- While `Presenting`, input is disabled. Highlights are recomputed after presenting finishes.
- AI "thinking" may add a short configurable delay for readability (presentation concern, configured
  in a settings resource).

---

## 7. Designing for future animation and art

The rule that makes art swappable: **logic finishes instantly; presentation takes time; the controller
waits for presentation.**

1. `engine.Execute(cmd)` returns e.g. `[AbilityUsed, AttackRolled, DamageDealt, UnitDefeated]`.
2. `EventPlayer.PlayAsync(events)` runs each event's presenter **in order** and awaits it.
3. Presenters call **unit visuals through an interface**:

```csharp
public interface IUnitVisual
{
    Task PlayMoveAsync(IReadOnlyList<Vector2> worldPath);   // walk cell by cell
    Task PlayAbilityAsync(string visualId, Vector2 targetWorld);
    Task PlayHitAsync(bool critical);
    Task PlayMissAsync();
    Task PlayDeathAsync();
    void SetFacing(Vector2 direction);
    void SetState(UnitVisualState state);                   // Idle, Selected, ActiveTurn, Dimmed
}
```

4. **v1:** `ShapeUnitVisual` draws a colored circle and uses short `Tween`s.
   **v2:** `SpriteUnitVisual` uses `AnimationPlayer`; `PlayAbilityAsync` awaits the animation's "impact" marker.
   Swapping = change which visual scene the `UnitResource` points to. No other code changes.
5. Abilities carry a `VisualId` (e.g. `"slash"`, `"arrow"`). `VfxLibrary` maps it to an effect scene; unknown
   ids fall back to a default effect.
6. Unit scenes are composed: `UnitView (Node2D)` → `Visual` (implements `IUnitVisual`) + `SelectionMarker` +
   `HealthBar`. Health bar and markers read from events, not from Core objects directly.
7. **Never** put timing (`CreateTimer`, tweens) in `Battle/` or Core. Never decide game outcomes in a presenter.
8. Map art: terrain is a `TileMapLayer` whose tile **custom data** has `walkable` and `blocks_sight`.
   `ContentMapper` converts it to a Core `GridMap`. Changing tile art never changes rules.

---

## 8. Project & folder structure

```
/                                   Godot project root
├── project.godot
├── ProjectCRPG.sln
├── ProjectCRPG.csproj              Godot SDK project (RootNamespace Crpg.Game); excludes src/ and tests/ from its glob
├── Directory.Build.props           shared C# settings for all projects (§10)
├── docs/
│   ├── PROJECT_SPEC.md             this file
│   ├── CODEMAP.md                  index of every code folder (one line each + link)
│   └── checklists/                 manual Godot checklist per milestone (§11.3)
├── src/
│   └── Crpg.Core/                  pure C# class library (net8.0, Nullable enabled)
│       ├── Crpg.Core.csproj
│       ├── Dice/        README.md + *.cs
│       ├── Grid/        README.md + *.cs
│       ├── Units/       README.md + *.cs
│       ├── Abilities/   README.md + *.cs
│       ├── Battle/      README.md + *.cs   (Commands/, Events/, Validation/ subfolders)
│       └── AI/          README.md + *.cs
├── tests/
│   └── Crpg.Core.Tests/            xUnit; mirrors Core folders; includes DocsCoverageTests
├── game/                           Godot-side code + scenes, organized by feature
│   ├── Battle/          README.md  BattleController.cs, TurnFlow.cs, Battle.tscn
│   ├── Input/           README.md
│   ├── Presentation/
│   │   ├── Board/       README.md
│   │   ├── Units/       README.md  UnitView.tscn, ShapeUnitVisual.tscn …
│   │   ├── Events/      README.md
│   │   └── Feedback/    README.md
│   ├── UI/              README.md  Hud.tscn, ActionBar.tscn …
│   └── Data/            README.md  *Resource.cs, ContentMapper.cs
├── content/                        data only (no code)
│   ├── units/*.tres
│   ├── weapons/*.tres
│   ├── abilities/*.tres
│   ├── encounters/*.tres
│   ├── maps/*.tscn                 TileMapLayer maps
│   └── themes/                     UI theme, HighlightStyles.tres
└── assets/                         art, audio, fonts (empty in v1)
```

Godot version (Godot 4.7 .NET, net8.0) and the use of a separate Core class library referenced by the Godot project.

---

## 9. Folder documentation system (anti-"read everything" rule)

Goal: an agent can find and use any function **without opening source files**.

### 9.1 `docs/CODEMAP.md`

One table listing **every** code folder: path, one-line purpose, main entry type, link to its README.
It is the first thing an agent reads (after §0 of this spec).

### 9.2 One `README.md` per code folder

Every folder that contains `.cs` files has a `README.md` in this exact format:

````markdown
# <Folder path>

**Purpose:** one or two sentences.
**Depends on:** folders/namespaces this folder uses.
**Used by:** folders that use this one.
**Rules:** invariants specific to this folder (e.g. "no Godot types", "pure functions only").

## Files

### `Octagonal.cs` — static class `Octagonal`
Octagonal distance and step-cost rules (§3.3).
- `int Distance(GridPos a, GridPos b)` — obstacle-free octagonal distance.
- `int DiagonalStepCost(int diagonalsSoFar)` — 1 for even count, 2 for odd.
- `bool IsDiagonal(GridPos from, GridPos to)` — true when both X and Y change.

### `Pathfinder.cs` — class `Pathfinder`
Cheapest path on a `GridMap` with diagonal parity and corner-cutting rule.
- `Pathfinder(GridMap map)`
- `GridPath? FindPath(GridPos from, GridPos to, int maxCost, Func<GridPos,bool> isBlocked, int startParity = 0)`
  — null if unreachable within maxCost.
- `ReachableArea FindReachable(GridPos from, int maxCost, Func<GridPos,bool> isBlocked, int startParity = 0)`

## Notes
Gotchas, links to spec sections, known limitations.
````

Rules for README content:
- List **every public/internal type and every public member**, one line each: signature + what it does.
- No private members, no implementation details, no code copied from files.
- Link spec sections instead of re-explaining rules.
- Keep each README under ~150 lines; if larger, the folder should be split.

### 9.3 Agent reading protocol

1. Read `docs/CODEMAP.md`.
2. Read the README of the target folder (and of folders it depends on, if needed).
3. Open a `.cs` file **only** to modify it, or if the README is missing/contradicts the code
   (then fix the README in the same task).
4. Never re-read a file already read in the current task unless it was modified since.
5. Never read generated folders (`.godot/`, `bin/`, `obj/`), DLLs, NuGet packages or the Godot SDK.

### 9.4 Enforcement

`tests/Crpg.Core.Tests/DocsCoverageTests.cs` (runs with the normal test suite):
- Fails if any folder under `src/` or `game/` with `.cs` files has no `README.md`.
- Fails if a `.cs` file name is not mentioned in its folder's README.
- Fails if a folder is missing from `docs/CODEMAP.md`.

---

## 10. Coding conventions

**General**
- C# 12, .NET 8, `<Nullable>enable</Nullable>` and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`
  in **all** projects (not per file).
- File-scoped namespaces matching folders: `Crpg.Core.Grid`, `Crpg.Game.Presentation.Units`, …
- One top-level type per file; file name = type name.
- Immutable data → `record` / `readonly record struct`. Definitions (content) are immutable; only
  `BattleState` and its units are mutable, and only `BattleEngine` mutates them.
- No static mutable state, no service locators. Godot autoloads only if justified in `DECISIONS.md`.
- No magic numbers: rule numbers live in content data or a `RulesConfig`; visual numbers in resources.
- Fail loudly: no silent fallbacks like `cell ?? (0,0)`. Use exceptions for programmer errors and
  `ValidationResult` for player errors.
- Size limits: file ≤ 300 lines, method ≤ 40 lines. Exceeding means split.
- Comments explain **why**, never restate code. Public members get a one-line `///` summary.
- No dead code. Removing a system means deleting its files and README entries in the same change.

**Godot-specific**
- Godot 4 API only. Node classes are `public partial class` with file name = class name.
- UI and unit views are **scenes** (`.tscn`) edited in the Godot editor, with scripts attached.
  Code-only node trees only for tiny dynamic things (floating text, highlight quads).
- Use containers/anchors for UI — no hard-coded screen positions.
- Signals for UI → controller intents (`[Signal] public delegate void AbilitySelectedEventHandler(int index);`).
- `[Export]` references instead of `GetNode("path")` strings where possible.
- Only `GridLayout` converts between cells and pixels.

---

## 11. Testing and definition of done

### 11.1 Core unit tests (required)
- Every rule in §3 has at least one test, named after the rule, e.g.
  `Attack_Natural20_AlwaysHitsAndDoublesDice`, `Octagonal_ThreeDiagonals_Costs4`,
  `Move_CannotCutCornerBetweenWalls`, `RejectedAttack_DoesNotSpendAction`.
- Use `FixedDiceRoller` for deterministic results.

### 11.2 Scenario tests
- Full battles simulated headless with a seed: AI vs AI must end with a winner within N rounds,
  no exceptions, no two units in one cell, no negative resources.

### 11.3 Manual checklist (Godot)
- A short checklist per milestone in `docs/` (e.g. "hover a cell behind a wall: no path shown").

### 11.4 Definition of done (every task)
1. `dotnet build` succeeds with zero warnings.
2. `dotnet test` passes (includes docs coverage).
3. Folder READMEs and `CODEMAP.md` updated for any added/changed/removed public member.
4. No unrelated changes.

---

## 12. Milestones

| # | Milestone | Done when |
|---|---|---|
| M0 | Skeleton | Solution with Godot project, `Crpg.Core`, tests; CODEMAP + READMEs; DocsCoverageTests green; empty scene runs. |
| M1 | Core grid | `GridMap`, `Octagonal`, `Pathfinder`, `ReachableArea`, `LineOfSight` with tests for all §3.3/§3.4/§3.6 rules. |
| M2 | Core battle | Dice, units, abilities, `BattleEngine` (initiative, turns, move, attack, defeat, victory) fully tested; a headless test plays a whole battle. |
| M3 | Board view | Map from `TileMapLayer`, unit views (shapes), `EventPlayer` animating moves/attacks; battle plays AI vs AI on screen. |
| M4 | Player control | Input modes, move + range highlights (§4), action bar, end turn, previews (hit %, damage). |
| M5 | HUD & feedback | Turn order bar, unit panel, combat log, floating numbers, projectile, end screen + restart. |
| M6 | AI | Melee and ranged brains (§3.11) with scenario tests. |
| M7 | Content pipeline | Units/weapons/abilities/encounters as `.tres`; adding a new enemy requires no code. |
| M8 | Art pass prep | `SpriteUnitVisual` prototype with one animated unit proves the visual swap needs no logic changes. |
| M9 | Inventory & equipment | Inventory + one weapon in hand, free equip (cost in `RulesConfig`), I-key inventory panel, Lance with consumable Throw, weapon sprites separate from characters, AI weapon choice (§3.12). |

---

## 13. AI agent working rules

- One task = one small, testable change from the current milestone. Don't add features not asked for;
  list suggestions at the end instead.
- Follow the reading protocol (§9.3). Budget: if you've opened more than ~6 source files for one task, stop
  and say why.
- If a command fails twice, stop and report — don't loop.
- Limit command output (e.g. `dotnet build 2>&1 | Select-String "error|warn" | Select-Object -First 20`).
- Never edit `.godot/`, `*.uid`, generated files. `project.godot` and `.csproj` only when the task requires it.
- Commit only when asked.
