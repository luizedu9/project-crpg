# Exploration (out of combat) — rules (M22)

The party walks a large map freely until an enemy **sees** it; then the enemies near the spotter fight it in normal
turn-based combat (spec §3.9) on the same map. When they are beaten, the game goes back to exploration. Rules here are
exact; the code follows them (`Crpg.Core.Exploration`, `Battle/ExplorationSteps`, `Battle/CommandExecutor`).

## 1. Rules

### 1.1 Modes
- An encounter is either a **battle** (everyone fights from `Start()`) or an **exploration** encounter
  (`EncounterResource.Exploration = true` → `BattleSetup.Mode = Exploration`). Existing encounters are battles.
- An exploration encounter alternates **Exploring** (`BattlePhase.Exploring`) and **Combat** (`BattlePhase.InProgress`).
- `Start()` → `ExplorationStarted`, then the detection check of §1.3 (a party placed in plain sight fights at once).
  Every enemy starts **unaware**: no reaction until it joins a combat.

### 1.2 Exploring
- Only player units act. No turns, no initiative, no rounds: `ActiveUnit` is null, `Resources` are `None`, `Round` is 0.
- **Leader + followers.** The game picks the leader (Tab or a click on its portrait; default: the first living player
  unit). `ExploreMoveCommand(Leader, Destination)`: the leader walks the cheapest path (§3.4 step costs, corner cutting)
  with **no movement limit**. Only units outside the party block it; walking into a party member swaps the two.
  The destination must be free and reachable (`Unreachable` otherwise).
- **Followers walk the leader's cells.** The other living player units follow in placement order, in lockstep with
  the leader, one step per tick, as a snake: when the unit ahead moved, a follower steps into **the exact cell that unit
  just left**, so the line only ever touches the cells the leader touched. A follower out of line (that cell isn't one
  legal step away, e.g. after a combat) walks the shortest free path toward it instead (budget `FollowerSearchCost` 40).
  When the unit ahead stood still, a follower walks to its **slot on the leader's trail** (follower i: i cells behind
  the leader along the cells it walked this order), or closes up to the unit ahead when the trail is shorter than that.
  A follower whose next cell is taken waits. After the leader stops, followers keep going for up to
  `FollowerCatchUpTicks` (30) ticks, until nobody moves. Each walker faces its last step.
- **Nothing is gained or spent.** Steps give no kinetic. Moves, abilities, consumables, End Turn and reactions are
  rejected (`NotInCombat`). **Equip / unequip are free** for any living party member. The action bar is hidden; the
  inventory opens with I.
- Exploring enemies stand still (no patrols yet).

### 1.3 Vision and detection
- Every unit has a **facing** (8 directions; `UnitSpawnResource.Facing`, default East). It changes to the direction of
  its last walking step (combat moves and exploration ticks).
- Vision (`RulesConfig.Exploration`): `VisionRange` 8 (octagonal), `VisionAngle` 90°.
- Enemy E **sees** cell C when `Octagonal.Distance(E, C) ≤ range`, the angle between E's facing and E→C (cell centers)
  is ≤ angle / 2, and E has line of sight to C (§3.6; steam and Ice Walls block it). E's own cell is never seen.
- **Detection check:** at `Start()`, after every exploration tick, and when a combat ends. The first exploring enemy in
  placement order that sees a living player unit is the **spotter**; a walk stops on that tick.
- `BattleEngine.GetVisionCells(unit)` lists the cells an enemy sees (cells that block sight left out). The game draws
  them for every enemy outside combat, during exploration and combat alike.

### 1.4 Combat
- **Combatants:** every living player unit + the spotter + every enemy outside combat within `JoinRadius` (10,
  octagonal, no LOS needed) of the spotter.
- Events: `CombatStarted(Spotter, Seen, Combatants)` → initiative rolls (§3.9, combatants only, no surprise) →
  `BattleStarted` → `RoundStarted(1)` → `TurnStarted`. Combatants get their reaction.
- **Bystanders** (enemies left out) stay on the map as obstacles. They have no reaction (no opportunity attacks, no
  reaction spells) and AI brains ignore them as targets, but they can be hit.
- **Joining:** at each round start, a bystander that sees a living player unit or lost HP since it was left out joins:
  it rolls initiative and acts last (rolled order), with its reaction — `CombatJoined(Units, TurnOrder)`. The same check
  runs when the last enemy combatant falls, before the combat can end.

### 1.5 Combat end
- After every command: no enemy combatant standing and nobody joining, while enemies remain on the map →
  `TurnEnded` (the active unit) → `CombatEnded` → clean-up → `ExplorationStarted` → the detection check.
- Clean-up: Ice Walls melt away (`ObjectMelted`, `UnitDefeated`; no water), steam clears (`SteamChanged`), per-turn
  resources go to `None`, **kinetic and thermal go to 0** (`ResourceChanged`, Decay), **conditions end**
  (`ConditionRemoved`); player units keep their reaction, enemies lose theirs. HP, inventory, mana and water stay; dead
  party members stay dead.
- The last enemy on the map falling, or the last party member, ends the encounter as in a battle (`BattleEnded`).

## 2. Game side
- `ExplorationController` (click-to-move with a path preview, Tab / portrait click for the leader, I for the inventory);
  the turn-order bar shows the party while exploring (leader gold); the camera follows the leader until the player pans.
- `PartyMoved` plays every party member's walk at once; `CombatStarted` / `CombatJoined` float "!" over the enemies.
- With `--players-ai`, `ExplorationBrain` leads the party toward the nearest enemy, so headless runs reach combat.
- Content: placeholder village tiles (source 1 of `terrain_tileset.tres`): grass, dirt road, burnt floor (walkable),
  rubble (not walkable, doesn't block sight), ruined wall (blocks both). `content/maps/ruined_village.tscn` (60×40) and
  `content/encounters/ruined_village.tres`: the party (fighter, archer, mage) on the west road outside the village;
  four goblin groups (gate, plaza, north-east yard, south-east ruins), each more than 10 cells from the others. A
  fountain at the central crossroads — a 2×2 statue (ruined wall) in a ring of 12 water cells (the encounter's `Water`)
  — feeds Flow spells and turns fire into steam.

## 3. Not yet
Starting a fight yourself (attacking an unaware enemy from exploration), patrols, sneaking, using consumables while
exploring, loot.
