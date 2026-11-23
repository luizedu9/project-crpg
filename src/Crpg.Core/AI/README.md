# src/Crpg.Core/AI

**Purpose:** Chooses commands for AI-controlled units, including which carried weapon to hold (spec §3.11, §3.12).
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
- `int Provocations(IReadOnlyList<GridPos> path)` — opportunity attacks walking the path would provoke (spec §3.9).
- `ValidationResult Validate(ICommand command)`

### `ConsumableBrain.cs` — class `ConsumableBrain(IAiBrain inner) : IAiBrain`
Wraps the melee, ranged and caster brains (`BrainSelector`): first uses a consumable from the bag when nothing would be
wasted — what the unit is missing (HP for a potion, mana for a crystal) is at least the item's highest roll (Small
`1d4` → 4+ missing; the biggest such item). Emergency — the pool is at or below `EmergencyPercent` (20) % of its max: the
smallest item that covers what is missing, else the biggest (some may be wasted). Heals first, then mana. Asked again
after every use; each costs the bonus action, so one per turn. Otherwise `Inner` decides. `IAiBrain Inner`; internal `Choose(context, self)`.

### `MeleeBrain.cs` — class `MeleeBrain : IAiBrain`
1. Action spent → end turn.
2. A melee attack is valid now → attack (target: lowest HP, then nearest, then id).
3. The cheapest enemy-adjacent cell (by **path cost**) it could strike from — line of sight to the enemy, so not across a
   corner where both side cells block sight (wall, Ice Wall) — is reachable **this turn** → keep the melee weapon in hand
   (or equip the best carried one) and walk there.
4. Otherwise a carried ranged option (e.g. the lance's Throw) → `RangedOption` (equip, move if needed, attack).
5. Otherwise keep/equip the melee weapon and walk toward that cell as far as movement allows; nothing reachable → end turn.
   The unit's own cell counts as a goal (cost 0): already beside an enemy but unable to attack (e.g. a caster out of mana
   falling back here) → it stays and ends its turn.

### `RangedBrain.cs` — class `RangedBrain : IAiBrain`
Built around the preferred **reusable** ranged weapon (falls back to `MeleeBrain` when it has none).
1. Action spent → end turn. 2. A shot is valid now → shoot. 3. Could shoot from here with the ranged weapon → equip it.
4. Enemy adjacent and a melee weapon is carried → strike, equipping it first. 5. Re-equip the ranged weapon, then move to the
   reachable firing cell (least movement, then farthest from enemies), else approach the cheapest one
   (`AiTactics.MoveToFire`); none → end turn.

### `CasterBrain.cs` — class `CasterBrain : IAiBrain` (MAGIC_SPEC §10)
For units that fight with spells. Uses known spells that target an enemy and have a damage or thermal effect
(`internal static OffensiveSpells(Unit)`; Fire Bolt, Ice Grasp, Fling — not Push).
1. Action spent → end turn. 2. No affordable spell (cost, and loaded ammunition for Fling) → `MeleeBrain`.
3. A cast is valid now → the best by `Score`: +10 overloads the target, +2 pushes its thermal further the way it leans,
   +0.5 per point of average damage, −8 if its consequence would overload the caster, else −0.5 per point of the
   caster's thermal away from 0 afterwards; ties → lowest HP, nearest, spell order. Fire Bolt reaches 2–6 and Ice Grasp
   1, so it bolts at range and grasps up close.
4. Otherwise `AiTactics.MoveToFire` with the affordable spells (the cheapest casting cell); none → end turn.

### `RangedOption.cs` — internal static class `RangedOption`
- `ICommand? Choose(AiContext context, Unit self)` — best ranged attack using any carried weapon / innate ability:
  cheapest firing cell (current cell first), reusable before consumed, then damage; returns the next step (equip, move
  or attack) or null.

### `IdleBrain.cs` — class `IdleBrain : IAiBrain`
Ends the turn at once: never moves or attacks. For units with no ability at all (training dummies).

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

## Notes
- Goblin with Scimitar + Lance: closes in with the scimitar when it can strike this turn; otherwise equips the lance
  and throws it; once unarmed it re-equips the scimitar next turn.
- Every move costs ≥ 1 point, equips never repeat (the plan doesn't depend on what's in hand; one bonus action per
  turn), and there is one Action, so a turn always terminates. A brain asking for an equip with the bonus action spent
  (a potion drunk first) gets null from `EquipIfNeeded` and moves / attacks with what is in hand.
