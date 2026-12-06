# src/Crpg.Core/AI

**Purpose:** Chooses commands for AI-controlled units, including which carried weapon to hold (PROJECT_SPEC §4.8, Rulebook §8).
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Items`, `Crpg.Core.Magic`, `Crpg.Core.Conditions`, `Crpg.Core.Terrain`
**Used by:** `game/Battle`
**Rules:** No Godot types. Brains only return commands (the same ones a player issues, equips included); they never
mutate state. Brains are stateless — all they know comes from `AiContext`, so each call re-derives the same plan.
Scoring reads effects and conditions as data (never spell or condition ids); its weights are AI tuning, not rules.

## Files

### `IAiBrain.cs` — interface `IAiBrain`
- `ICommand ChooseNext(AiContext context)` — next command for the active unit; called repeatedly during its turn,
  must eventually return `EndTurnCommand`; returned commands must be valid.

### `AiContext.cs` — class `AiContext`
Read-only window on a battle: state and queries, no `Execute`.
- `AiContext(BattleEngine engine)`
- `IReadOnlyBattleState State`, `Unit Self` (the active unit; throws when no turn is in progress)
- `ReachableArea Reachable()` — cells reachable with this turn's remaining movement.
- `ReachableArea ReachableIgnoringBudget()` — the **planned** paths to every cell ever reachable (other units block):
  each burning cell entered costs `AiTactics.BurningPenalty` more (Rulebook §4.9; not for a unit that ignores ground
  states), so its costs are movement points plus that. `GridPath? WalkPath(GridPos)` — the path a `MoveCommand` would
  walk now. Both are cached until the board changes (active unit, its resources and conditions, unit cells, ground).
- `int Provocations(IReadOnlyList<GridPos> path)` — opportunity attacks walking the path would provoke (Rulebook §6.2).
- `ValidationResult Validate(ICommand command)` — the engine's validation, but a spell the unit could only cast with HP is
  refused (`NotEnoughResources`): the AI never casts with HP (PROJECT_SPEC §4.8).
- `IReadOnlyList<GridPos> TargetCells(AbilityId ability)` — valid target cells now; `AreaCells(AbilityId, GridPos)` — the
  cells an area spell would hit (`BattleEngine.GetAreaCells`); `ChoosableCells(AbilityId, GridPos)` — the cells it may pick
  (`BattleEngine.GetChoosableCells`).
- `(double Hit, double Graze) Odds(AbilityDefinition, Unit target, bool inArea)` — the chances the previews show
  (`BattleEngine.Odds`; (1, 0) without a roll: objects, willing targets; Rulebook §2.2, §2.4).
  `double PreviewAverageDamage(AbilityDefinition, GridPos)` — the previewed average damage (Momentum Strike).

### `AiScoring.cs` — internal static class `AiScoring` (+ `readonly record struct Scored(ICommand Command, double Value, int Tokens)`, `PerToken`)
The shared expected-value scorer (PROJECT_SPEC §4.8). Every option is compared **per action token** (Rulebook §5.2).
Scale: 1 point of average damage = 0.5 (`DamageWeight`).
- `ScorableSpells(self)` — known spells except reactions, two-target spells (Conduit Line), zone-only spells (Lighten, Press, Downpour: `SpellExecutor.ZoneOnly`) and spells with an
  effect that needs real planning: Shroud, Distill, Condense, Wind, Surge, the Kinetic movers Swing, Launch, Juggernaut, plus Haste, and Transmutation's
  Transmute, Transpose, Fixation, Exchange, Solidify, Permute (not yet scored, docs/TODO.md). `AffordableSpells(state, self)` — those payable now without HP (Fling: shot loaded).
- `BestCast(context, self, spells)` — over every spell and valid target cell: **gain** (`CastGain`) of at least 0.5,
  ranked by gain − `CasterCost` per token; ties → lowest-HP unit on the cell, nearest, cell, spell order; the first that
  validates. Flashpoint boils the wet cells of its area under enemies (up to its limit).
- `CastGain(context, self, spell, cell, exploits)` — the sum over the units reached (the target, or the area's units;
  objects ignored) of their harm, an ally's harm counting **1.5 times against** (a benefit to an ally once; Rulebook
  §2.4: allies in an area are rolled against); null when an area would catch its own caster (unless it spares it, Resonant Pulse).
  Plus the board: heat on oil ignites the connected slick under each unit (+2.5), Oil Slick under units (a slip, +1, and
  +1 combo when its side can heat); plus Arc Discharge's jumps (`Lightning.ChainPath`,
  each jump's odds, times the first Hit) and Drop's shockwave.
- A unit's **harm**: damage — the dice (Crush's boost on Heavy), + Might, the shot's bonus; Momentum Strike's preview;
  Sweep's blow (the caster's melee weapon dice + its damage bonus; an `EnemiesOnly` area counts only enemies);
  Gravity Well (units not on the center); Drop; Quicklime's extra Fire on a Wet unit — expected as Hit × full + Graze ×
  half, +4 when it would defeat it; heating and chilling effects × the **Hit** chance (`HeatingHarm` / `ChillingHarm`,
  Rulebook §9.6: a new mark +1 and +1 combo when its side can mark it again; an overload its 1d4, Overheated /
  Frostbite and the spent mark's value; the opposite mark ended −1; heating also loses Wet's value and adds
  Activation's 1d6 on a unit in a chemical state; Wet doubles a chill); Flame Line's burn at once; Siphon Heat's ended
  Overheated / Scorched / fire (a benefit);
  shoves, pulls and slides (`SlidePath`, each unit away from / toward the caster, Heavy / Buoyant scaled,
  Pinned none): the collision (+ Might, Heavy doubles the dice) when it would stop early — a pull only short of the
  caster — and Wet when it would cross water; conditions (`ConditionValue`) × the **Hit** chance only (a Graze applies
  none), +1 combo when the caster's side can exploit it (`Exploits`), a quarter when refreshing a harmful one, nothing
  when refreshing a beneficial one; a removed condition (× Hit); healing (−, up to the missing HP, ×1.5 at half HP or
  less); a lost reaction (+0.5).
- `CasterCost` — 0.2 per Mana, 0.25 per Heat, 0.1 per Kinetic, water or stone cell, 0.5 per component or spent
  Charged (`ComponentWeight`); a spell that refills a component of the caster's is worth `RefillValue` (2); a Toxic
  Cloud counts as Poisoned on the units in it × `CloudOdds` (0.5); Chain Reaction values the conditions it spreads. `CastGain` adds the Heat the cast gives (`HeatGainValue`: 0.25 a point with the Hit / Graze odds, up to the
  spell's cap and the caster's room; only to a caster with a spell that pays Heat).
- `Exploits(context, self)` — the conditions its side (itself and living allies) can cash in: target conditions (Detonate,
  Shatter, Drop, Flare, Blinding Flash), conductors and the conditions that conduct (Charged, Wet), boost conditions (Crush:
  Heavy), an area's required condition (Conflagration: Scorched); Scorched and a marker (oil combo) when some spell
  heats, Chilled when some spell chills.
- `BestAttack(context, self, filter)` — the best valid weapon / innate attack by `AttackValue` per token (every attack
  `◆ ◆`); ties → lowest HP, nearest, id. `AttackValue` — dice + damage bonus + shot bonus,
  expected with the odds, +4 when it would defeat, + on a Hit a Thermite Arrow's heating effect and Searing Weapon's
  1d4 Fire and heating effect.

### `ConditionValue.cs` — internal static class `ConditionValue`
- `Harm(context, condition, bearer)` — from the condition's effects: a downgrade +3 (only if the bearer has attacks of
  that kind), roll and Defense modifiers 0.75 per point (a Defense bonus counts only while an enemy is within 6), slowed
  Stride +1, no Stride +2, no reactions +0.5, no ranged attacks +2.5 for a unit with ranged options (else +0.5), no
  spells (Silenced) +2.5 for a caster, easier
  to hit +0.5 per point, poison (its average × 2 turns), Unstable (its blast's average), doubled collisions +0.5,
  conducting +1; benefits: ignoring
  ground states −0.5, Slipstream −1, Veiled −2 (while threatened), light aura −1, the next-projectile and next-weapon
  riders −1.5 (only with such an attack to use and a token left after casting); Accelerated −(0.75 × its bonus) − 1
  with a projectile to shoot, Braced −1.5 while threatened, Launched −1. Mixed or empty effects (Levitated's melee
  ban, Heavy's shoves, Charged) count 0.

### `AidBrain.cs` — class `AidBrain(IAiBrain inner) : IAiBrain`
Wraps a hero's brain (`BrainSelector`; Rulebook §3.3): Downed allies first, lowest Bleeding first, unstabilized before
stabilized. Beside one: Administer (it carries a salve), else Stabilize (the ally still bleeds); otherwise it walks to
the cheapest reachable cell beside one, keeping the aid's tokens. A stabilized ally is only worth a salve. Then `Inner`.

### `ConsumableBrain.cs` — class `ConsumableBrain(IAiBrain inner) : IAiBrain`
Wraps the melee, ranged and caster brains (`BrainSelector`): first uses a consumable from the bag when nothing would be
wasted — what the unit is missing (HP for a salve, mana for a shard) is at least the item's highest roll (Small
`1d4` → 4+ missing; the biggest such item). Emergency — the pool is at or below `EmergencyPercent` (20) % of its max: the
smallest item that covers what is missing, else the biggest (some may be wasted). Heals first, then mana. Asked again
after every use; each costs a token (Rulebook §8.4). Otherwise `Inner` decides. `IAiBrain Inner`; internal `Choose(context, self)`.

### `MeleeBrain.cs` — class `MeleeBrain : IAiBrain`
1. No token left → end turn.
2. The best cast (`AiScoring.BestCast`) when it is worth more per token than the best melee attack now — or, with none,
   than walking up and swinging (the best expected swing on an enemy beside the goal, over the Stride and attack tokens;
   0 when the goal isn't reachable this turn) → cast (the Vanguard and the Alchemist use their schools).
3. A melee attack is valid now → the best (`AiScoring.BestAttack`).
4. The cheapest enemy-adjacent cell (by **planned cost**) it could strike from — line of sight to the enemy, so not across
   a corner where both side cells block sight (wall, stone wall) — is reachable **this turn** → keep the melee weapon in
   hand (or equip the best carried one) and walk there.
5. Otherwise a carried ranged option (e.g. the javelin's Hurl) → `RangedOption` (equip, move if needed, attack).
6. Otherwise keep/equip the melee weapon and walk toward that cell as far as movement allows; nothing reachable → end turn.
   The unit's own cell counts as a goal (cost 0): already beside an enemy but unable to attack (e.g. a caster out of mana
   falling back here) → it stays and ends its turn.

### `RangedBrain.cs` — class `RangedBrain : IAiBrain`
0. A unit with spells casts its best cast when it is worth more per token than its best shot (`AiScoring`; ties
   shoot) or when it has no shot (no arrows, no ranged weapon, an enemy adjacent).
Built around the preferred **reusable** ranged weapon (falls back to `MeleeBrain` when it has none).
1. No token left → end turn. 2. A shot is valid now → the best shot (again for 2 tokens). 3. Could shoot from here with the ranged weapon → equip it.
4. Enemy adjacent and a melee weapon is carried → strike, equipping it first (never the unarmed Strike: a shooter steps away instead). 5. Re-equip the ranged weapon, then move to the
   reachable firing cell (least planned cost, then farthest from enemies), else approach the cheapest one
   (`AiTactics.MoveToFire`); none → end turn.

### `CasterBrain.cs` — class `CasterBrain : IAiBrain` (PROJECT_SPEC §4.8)
For units that fight with spells (`internal static OffensiveSpells(Unit)` — enemy-targeted or area spells with damage, a
heating or a chilling effect, area slides — makes a unit a caster for `BrainSelector`).
1. No token left → end turn.
2. The best cast (`AiScoring.BestCast` over `AffordableSpells`) → cast it.
3. No affordable enemy-targeted single-target spell → `MeleeBrain`.
4. Otherwise `AiTactics.MoveToFire` with those spells (the cheapest casting cell); none → end turn.

Steam: `AiTactics.CanHitFrom` never counts a steam cell for a ranged ability (the unit would be Blind there), so a Blind
shooter or caster walks out of the cloud to fire; melee checks use `MapFor(Melee)`, which ignores steam.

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
  attack → `RangedBrain`; neither, but offensive spells → `CasterBrain`; else `MeleeBrain`. Melee, ranged and caster brains come wrapped in `ConsumableBrain`, a hero's then in `AidBrain`. Fixed per unit: swapping weapons
  doesn't change the brain.

### `AiTactics.cs` — internal static class `AiTactics`
Shared helpers: `ProvocationPenalty` (6), `BurningPenalty` (4) and `PenalizedCost(context, area, cell)` — the planned
cost (`ReachableIgnoringBudget`: burning cells included) + 6 per opportunity attack on the way, used to pick destinations
(`MeleeGoal`, `MoveToFire`, `RangedOption`), so the AI avoids fire and walking out of melee reach unless nothing else
works. Walking: `MoveTo(context, self, cell)` (a cell reachable this turn: along the planned path when it fits with the
same tokens left, else the plain move) and `MoveAlong(context, self, path)` (as far as movement allows) issue **legs** —
a move command walks the cheapest path, so each leg ends at the farthest planned cell whose own walk crosses no more
fire and provokes no more than the plan. `Enemies`, `BestAttack(context, self, filter)` (`AiScoring.BestAttack`),
`CanHitFrom`, `CanAttackFrom`, `DistanceToNearestEnemy`, `AverageDamage`, `PreferredWeapon(self, kind)` (keep the weapon
in hand if it fits, else best carried — reusable first), `AbilitiesWith(self, weapon, kind)`, `IsUsableAttack` (a bow
needs loaded arrows), `EquipIfNeeded` (validated), `MoveToFire(context, self, abilities)` (cheapest reachable firing
cell, farthest from enemies; else approach), `Walk`, `ArrivesWithTokens`, `ThenByCell`.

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
- Not used by the AI: the spells `ScorableSpells` leaves out, and reactions beyond "take every offer".
