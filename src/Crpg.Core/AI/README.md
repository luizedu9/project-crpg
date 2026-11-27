# src/Crpg.Core/AI

**Purpose:** Chooses commands for AI-controlled units, including which carried weapon to hold (PROJECT_SPEC §4.8, Rulebook §8).
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Items`, `Crpg.Core.Magic`
**Used by:** `game/Battle`
**Rules:** No Godot types. Brains only return commands (the same ones a player issues, equips included); they never
mutate state. Brains are stateless — all they know comes from `AiContext`, so each call re-derives the same plan.

## Files

### `IAiBrain.cs` — interface `IAiBrain`
- `ICommand ChooseNext(AiContext context)` — next command for the active unit; called repeatedly during its turn,
  must eventually return `EndTurnCommand`; returned commands must be valid.

### `AiContext.cs` — class `AiContext`
Read-only window on a battle: state and queries, no `Execute`.
- `AiContext(BattleEngine engine)`
- `IReadOnlyBattleState State`, `Unit Self` (the active unit; throws when no turn is in progress)
- `ReachableArea Reachable()` — cells reachable with this turn's remaining movement.
- `ReachableArea ReachableIgnoringBudget()` — cheapest paths to every cell ever reachable (other units block).
- `int Provocations(IReadOnlyList<GridPos> path)` — opportunity attacks walking the path would provoke (Rulebook §6.2).
- `ValidationResult Validate(ICommand command)` — the engine's validation, but a spell the unit could only cast with HP is
  refused (`NotEnoughResources`): the AI never casts with HP (PROJECT_SPEC §4.8).
- `IReadOnlyList<GridPos> TargetCells(AbilityId ability)` — valid target cells now; `AreaCells(AbilityId, GridPos)` — the
  cells an area spell would hit (`BattleEngine.GetAreaCells`); `ChoosableCells(AbilityId, GridPos)` — the cells it may pick
  (`BattleEngine.GetChoosableCells`).

### `ConsumableBrain.cs` — class `ConsumableBrain(IAiBrain inner) : IAiBrain`
Wraps the melee, ranged and caster brains (`BrainSelector`): first uses a consumable from the bag when nothing would be
wasted — what the unit is missing (HP for a salve, mana for a shard) is at least the item's highest roll (Small
`1d4` → 4+ missing; the biggest such item). Emergency — the pool is at or below `EmergencyPercent` (20) % of its max: the
smallest item that covers what is missing, else the biggest (some may be wasted). Heals first, then mana. Asked again
after every use; each costs a token (Rulebook §8.4). Otherwise `Inner` decides. `IAiBrain Inner`; internal `Choose(context, self)`.

### `MeleeBrain.cs` — class `MeleeBrain : IAiBrain`
1. No token left → end turn.
2. A melee attack is valid now → attack (target: lowest HP, then nearest, then id).
3. The cheapest enemy-adjacent cell (by **path cost**) it could strike from — line of sight to the enemy, so not across a
   corner where both side cells block sight (wall, Cryo Barrier) — is reachable **this turn** → keep the melee weapon in hand
   (or equip the best carried one) and walk there.
4. Otherwise a carried ranged option (e.g. the javelin's Hurl) → `RangedOption` (equip, move if needed, attack).
5. Otherwise keep/equip the melee weapon and walk toward that cell as far as movement allows; nothing reachable → end turn.
   The unit's own cell counts as a goal (cost 0): already beside an enemy but unable to attack (e.g. a caster out of mana
   falling back here) → it stays and ends its turn.

### `RangedBrain.cs` — class `RangedBrain : IAiBrain`
0. A unit with affordable offensive spells (the Emberwarden) casts its best cast when it scores higher than its best shot
   (`CasterBrain.Score` vs `AttackScore`; ties shoot) or when it has no shot (no arrows, no ranged weapon, an enemy
   adjacent). Units without spells (Ash-Kin Skirmisher) skip this.
Built around the preferred **reusable** ranged weapon (falls back to `MeleeBrain` when it has none).
1. No token left → end turn. 2. A shot is valid now → shoot (again for 2 tokens). 3. Could shoot from here with the ranged weapon → equip it.
4. Enemy adjacent and a melee weapon is carried → strike, equipping it first (never the unarmed Strike: a shooter steps away instead). 5. Re-equip the ranged weapon, then move to the
   reachable firing cell (least movement, then farthest from enemies), else approach the cheapest one
   (`AiTactics.MoveToFire`); none → end turn.

### `CasterBrain.cs` — class `CasterBrain : IAiBrain` (PROJECT_SPEC §4.8)
For units that fight with spells. Uses known spells that target an enemy and have a damage or thermal effect, and
Thermal Transfer, and area spells with damage or thermal (Flashpoint, Endothermic Cone) or a slide (Gust, Tidal Wave) (`internal static OffensiveSpells(Unit)`, `AffordableSpells(state, Unit)` — costs planned with the state, so water counts; Thermal Bolt, Ice Grasp, Fling,
Detonate, Shatter, Thermal Transfer — not Push). Internal helpers shared with `RangedBrain`: `BestScoredCast(context,
self, spells)` (the best valid cast and its score), `ThermalScore(target, delta)`, `AttackScore(self, target, attack)`
`ElectricScore(context, self, target, spell)` is added to each single-target cast: +0.5 per point of average jump damage
for every enemy its Arc Discharge would jump to if each jump hit (`Lightning.ChainPath`, at most 3), +2 when it gives the target a condition it lacks (Spark's Charged).
(a weapon attack scored like a cast: dice damage with the ammunition's bonus, plus its on-hit heat). Thermal Transfer
scores its shift like a thermal effect, and its consequence is the inverse. Area casts (`AreaScore(self, units, spell)`):
every valid target cell whose area catches at least one enemy and **no ally** (the caster included), scored as the sum
over the enemies of +0.5 per point of average damage and their thermal scores, minus the caster's thermal cost and consequence (once per
cast), plus `FlowTactics.AreaScore`; only casts scoring above 0 count; an area cast wins only with a strictly higher
score than the best single-target cast; ties → the earlier cell. Flashpoint boils the wet cells of its area under enemies
(row, column, up to its limit; none otherwise).
`MoveToFire` uses only single-target spells.
1. No token left → end turn.
2. No affordable spell (cost, and loaded ammunition for Fling) → `FlowTactics.MoveToWater`, else `MeleeBrain`.
3. A cast is valid now → the best by `Score`: +10 overloads the target, +2 pushes its thermal further the way it leans,
   +0.5 per point of average damage, −8 if its consequence would overload the caster, else −0.5 per point of the
   caster's thermal away from 0 afterwards; ties → lowest HP, nearest, spell order. Thermal Bolt reaches 2–6 and Ice Grasp
   1, so it bolts at range and grasps up close.
4. Otherwise `AiTactics.MoveToFire` with the affordable single-target spells (the cheapest casting cell), else
   `FlowTactics.MoveToWater`; none → end turn.

Steam: `AiTactics.CanHitFrom` never counts a steam cell for a ranged ability (the unit would be Blind there), so a Blind
shooter or caster walks out of the cloud to fire; melee checks use `MapFor(Melee)`, which ignores steam.

### `FlowTactics.cs` — internal static class `FlowTactics` (PROJECT_SPEC §4.8, Rulebook §4.9)
- `AreaScore(context, self, cell, units, spell)` — added to an area cast's score: per enemy +2 for each condition it gives
  that the enemy lacks (Tidal Wave's Wet), and for a `SlideEffect` +2 when the enemy would slide into water (not yet Wet) and
  +0.5 per point of the average collision (+ Might when the slide adds it) when it would stop early.
- `MoveToWater(context, self)` — when a known water spell is refused only for `NotEnoughWater` (its mana is there): to the
  cheapest reachable cell with a wet cell within `WaterReach` (then nearest to an enemy, then by cell), else as far as it
  can toward the cheapest such cell; null otherwise.
- `DrawWaterUnderEnemy(context, self)` — with a token left (tried last, after any cast or move): Draw Water onto the nearest enemy that isn't Wet and
  stands on a valid (dry) cell, so it starts its turn soaked; null when none is valid.

### `RangedOption.cs` — internal static class `RangedOption`
- `ICommand? Choose(AiContext context, Unit self)` — best ranged attack using any carried weapon / innate ability:
  cheapest firing cell (current cell first), reusable before consumed, then damage; returns the next step (equip, move
  or attack) or null.

### `ReactionBrain.cs` — static class `ReactionBrain` (Rulebook §6.1, PROJECT_SPEC §4.8)
- `bool Decide(PendingReaction)` — AI units take every reaction offered (offers only come when they can matter).
- `ReactionPolicy Policy(Func<IReadOnlyBattleState> state, bool playersAreAi)` — for `BattleEngine`: AI units (enemies;
  players too when `playersAreAi`) answer with `Decide`, except a reaction spell they could only cast with HP (declined); player units are asked (null).

### `IdleBrain.cs` — class `IdleBrain : IAiBrain`
Ends the turn at once: never moves or attacks. For units with no ability at all (Training Constructs).

### `BrainSelector.cs` — static class `BrainSelector`
- `IAiBrain For(Unit unit)` — no ability at all (no weapon, innate ability or spell) → `IdleBrain`; otherwise the **starting** weapon's first ability (or first innate ability when unarmed) is a ranged
  attack → `RangedBrain`; neither, but offensive spells → `CasterBrain`; else `MeleeBrain`. Melee, ranged and caster brains come wrapped in `ConsumableBrain`. Fixed per unit: swapping weapons
  doesn't change the brain.

### `AiTactics.cs` — internal static class `AiTactics`
Shared helpers: `ProvocationPenalty` (6) and `PenalizedCost(context, area, cell)` — path cost + 6 per opportunity
attack on the way, used to pick destinations (`MeleeGoal`, `MoveToFire`, `RangedOption`), so the AI avoids walking out of
melee reach unless nothing else works; `Enemies`, `BestAttack(context, self, filter)`, `CanHitFrom`, `CanAttackFrom`, `DistanceToNearestEnemy`,
`AverageDamage`, `PreferredWeapon(self, kind)` (keep the weapon in hand if it fits, else best carried — reusable first),
`AbilitiesWith(self, weapon, kind)`, `IsUsableAttack` (a bow needs loaded arrows), `EquipIfNeeded` (validated),
`MoveToFire(context, self, abilities)` (cheapest reachable firing cell, farthest from enemies; else approach),
`MoveAlong(self, path)`, `ThenByCell`.

### `ExplorationBrain.cs` — static class `ExplorationBrain` (PROJECT_SPEC §4.7)
The AI party's walk when players are AI (demo / headless runs).
- `WorldTickCommand? ChooseNext(BattleEngine engine)` — the next world tick: the first living hero outside combat heads
  for the free reachable cell nearest the nearest living enemy — in a combat, the nearest enemy fighting (Rulebook §18
  Rulebook §18) — then cheapest, then row by row; no destination (it stands) when nothing gets closer; a patrol-only tick when
  every hero fights; null outside an exploration encounter's play.

## Notes
- Ash-Kin Marauder with Scimitar + Javelin: closes in with the scimitar when it can strike this turn; otherwise equips the javelin
  and throws it; once unarmed it re-equips the scimitar next turn.
- Every Stride, attack, cast, equip and item spends tokens (3 per turn) and moves spend points, so a turn always
  terminates. A brain asking for something it can't pay gets null from the helpers (`EquipIfNeeded`, `MoveAlong`)
  and falls through to the next option or ends the turn.
