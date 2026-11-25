# src/Crpg.Core/Battle/Events

**Purpose:** Battle events — immutable, ordered records of what happened, used to drive presentation (spec §6.3, §7).
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Magic`
**Used by:** `Crpg.Core.Battle`, `game/Presentation/Events`, `game/UI`
**Rules:** Records only; each carries enough data to animate without querying state.

## Files

### `IBattleEvent.cs` — marker interface `IBattleEvent`

### `InitiativeRolling.cs` — `InitiativeRolling(IReadOnlyList<UnitId> Rollers)` — initiative is about to be rolled by `Rollers` in this order (battle start, combat start, enemies joining); one `DiceRolled(Initiative)` per roller follows.
### `BattleStarted.cs` — `BattleStarted(IReadOnlyList<UnitId> TurnOrder)`
### `RoundStarted.cs` — `RoundStarted(int Round)` — first round is 1.
### `TurnStarted.cs` — `TurnStarted(UnitId Unit)`
### `UnitMoved.cs` — `UnitMoved(UnitId Unit, IReadOnlyList<GridPos> Path, int CostSpent)` — `Path` starts with the origin cell.
### `AbilityUsed.cs` — `AbilityUsed(UnitId User, AbilityId Ability, GridPos Target, string VisualId)`
### `AttackRolled.cs` — `AttackRolled(UnitId Attacker, UnitId Target, int NaturalRoll, int Total, int TargetAc, bool Hit, bool Critical, Delivery Delivery)`
`Total` = d20 + attacker's Finesse; `TargetAc` = the target's AC for `Delivery` (base + Might or Finesse bonus).
### `DiceRolled.cs` — `DiceRolled(UnitId Roller, UnitId? Target, RollPurpose Purpose, IReadOnlyList<DieResult> Dice, int Modifier, int Total, RollCheck? Check = null, DamageType? DamageType = null)`
Every roll, just before the event it decides. `Dice` in roll order; `Modifier` = expression bonus + attribute; `Total` = the
value used (raised by the minimum damage on hit; before condition changes and the HP/mana cap). `Check` only for rolls vs AC.
### `RollPurpose.cs` — `enum RollPurpose` — `Initiative`, `Attack`, `Damage`, `CollisionDamage`, `OverloadDamage`, `Healing`, `ManaRestore`, `Absorb` (damage Absorb Impact prevents).
### `RollCheck.cs` — `RollCheck(int TargetNumber, bool Success, bool Critical)` — the AC a roll had to reach and the verdict.
### `DamageDealt.cs` — `DamageDealt(UnitId Target, int Amount, DamageType Type, int HpAfter)` — `HpAfter` floors at 0.
### `UnitDefeated.cs` — `UnitDefeated(UnitId Unit)` — also an object broken or melted (its cells are freed).
### `ObjectCreated.cs` — `ObjectCreated(UnitId Unit, string Name, IReadOnlyList<GridPos> Cells, int Hp, int Thermal)` — an ambient object (Ice Wall) appeared on `Cells` (its position first).
### `ObjectMelted.cs` — `ObjectMelted(UnitId Unit)` — an object reached its melt thermal; `WaterChanged(Melt)` (its cells become wet) and `UnitDefeated` follow.

### `WaterChanged.cs` — `WaterChanged(IReadOnlyList<GridPos> Added, IReadOnlyList<GridPos> Removed, WaterChangeCause Cause)` (+ `enum WaterChangeCause`: `Cost`, `Spell`, `Melt`, `Freeze`, `Evaporate`, `Condense`) — cells became wet / dry, row by row (MAGIC_SPEC §7.29).

### `SteamChanged.cs` — `SteamChanged(IReadOnlyList<GridPos> Added, IReadOnlyList<GridPos> Removed)` — steam rose (after `WaterChanged(Evaporate)`) or cleared (round end, before the walls warm); steam blocks sight (MAGIC_SPEC §7.29).
### `TurnEnded.cs` — `TurnEnded(UnitId Unit)`
### `BattleEnded.cs` — `BattleEnded(Faction Winner)`
### `ItemEquipped.cs` — `ItemEquipped(UnitId Unit, string ItemId, EquipmentSlot Slot)` — the item is now in `Slot` (spec §3.12).
### `ItemUnequipped.cs` — `ItemUnequipped(UnitId Unit, string ItemId, EquipmentSlot Slot)` — the item left `Slot` for the bag (unequipped or displaced).
### `ItemConsumed.cs` — `ItemConsumed(UnitId Unit, string ItemId, EquipmentSlot Slot, int Remaining)` — one was spent from `Slot` (thrown lance, shot arrow); `Remaining` 0 = the slot is empty.
### `ItemUsed.cs` — `ItemUsed(UnitId Unit, string ItemId, int Remaining)` — one consumable was used from the bag; `Remaining` 0 = gone. Its effects follow (`ResourceChanged(Item)`, `UnitHealed`).
### `UnitHealed.cs` — `UnitHealed(UnitId Unit, int Amount, int HpAfter)` — HP regained; `Amount` is after the cap at max HP.
### `ResourceChanged.cs` — `ResourceChanged(UnitId Unit, PoolKind Pool, int Before, int After, ResourceChangeCause Cause)` — a magic pool changed (only emitted when the value changes); `int Delta`.
### `ConditionApplied.cs` — `ConditionApplied(UnitId Unit, string ConditionId, string Name, int Turns)` — gained or refreshed.
### `ConditionRemoved.cs` — `ConditionRemoved(UnitId Unit, string ConditionId, string Name)` — ran out at the end of the unit's own turn.
### `LightningJumped.cs` — `LightningJumped(UnitId From, UnitId To, bool Conducted)` — chain lightning jumped to a Charged unit (MAGIC_SPEC §7.26); `Conducted` = on the caster's side (no effects, only grounded). Before the jumped unit's `DamageDealt` and its `ConditionRemoved`.
### `OpportunityAttackMade.cs` — `OpportunityAttackMade(UnitId Attacker, UnitId Target, AbilityId Ability)` — the attacker spends its reaction on the target leaving its reach; `AbilityUsed` and the attack follow (spec §3.9).
### `ReactionUsed.cs` — `ReactionUsed(UnitId Reactor, AbilityId Ability, ReactionTrigger Trigger, UnitId Source, UnitId Target)` — a reaction spell is taken (its cost and effect follow; opportunity attacks use `OpportunityAttackMade`).
### `AttackDeflected.cs` — `AttackDeflected(UnitId Reactor, UnitId Attacker, UnitId Target, int ArmorBonus)` — Deflect raised the target's AC; the `AttackRolled` that follows is a miss.
### `DamageAbsorbed.cs` — `DamageAbsorbed(UnitId Unit, int Incoming, int Prevented)` — Absorb Impact; the reduced `DamageDealt` and the kinetic gain follow.
### `MovePointsGained.cs` — `MovePointsGained(UnitId Unit, int Points, int MovePointsAfter)` — Haste's extra movement this turn.
### `UnitPushed.cs` — `UnitPushed(UnitId Unit, IReadOnlyList<GridPos> Path, bool StoppedEarly, UnitId? BlockedBy)` — forced move; `Path` starts at the origin (may be only it); `BlockedBy` = the unit it ran into, null for wall/chasm/corner/edge; `int CellsMoved`.

All are `sealed record … : IBattleEvent`.

### `ExplorationStarted.cs` — `ExplorationStarted()` — the party explores (PROJECT_SPEC §3.15.1): at the start and after each won combat.
### `UnitsWalked.cs` — `UnitsWalked(IReadOnlyList<UnitPath> Paths)` (+ `UnitPath(UnitId Unit, IReadOnlyList<GridPos> Cells)`) — the steps of one world tick outside combat (the party and the patrols, at once); each path is the start cell and the cell reached.
### `UnitTurned.cs` — `UnitTurned(UnitId Unit, Facing Facing)` — a patrol turned its vision cone (PROJECT_SPEC §3.15.6).
### `CombatStarted.cs` — `CombatStarted(UnitId Spotter, UnitId Seen, IReadOnlyList<UnitId> Combatants)` — combatants in placement order; initiative and `BattleStarted` follow.
### `CombatJoined.cs` — `CombatJoined(IReadOnlyList<UnitId> Units, IReadOnlyList<UnitId> TurnOrder)` — bystanders joined at a round start (or when the last combatant fell), after their initiative rolls; `TurnOrder` is the whole order now.
### `CombatEnded.cs` — `CombatEnded()` — the combat is won but enemies remain; clean-up events and `ExplorationStarted` follow.

## Notes
Records holding lists compare those lists by reference; compare contents explicitly in tests.

Every roll is a `DiceRolled` right before its result: start is `DiceRolled(Initiative)`… → `BattleStarted`; an attack is
`DiceRolled(Attack)` → `AttackRolled`; damage `DiceRolled(Damage)` → `DamageDealt`; a consumable `ItemUsed` →
`DiceRolled(Healing | ManaRestore)` → `UnitHealed` / `ResourceChanged(Item)`; an overload's damage `DiceRolled(OverloadDamage)` →
`DamageDealt`; a push collision `DiceRolled(CollisionDamage)` → `DamageDealt`. The orders below leave them out.

Event orders added by magic (MAGIC_SPEC): a move is `UnitMoved` → `ResourceChanged(Kinetic, Gain)`; a weapon hit is
`AttackRolled` → `ResourceChanged(Kinetic +2, Gain)` → `DamageDealt`; End Turn is `ResourceChanged(Decay)`… → `ConditionRemoved`… → `TurnEnded`, and when the round wraps →
`ResourceChanged(Ambient)` for each wall and its neighbours → `RoundStarted`;
a thermal overload is `ResourceChanged(Overload)` → `ConditionApplied` → `DamageDealt`;
a spell is `AbilityUsed` → `ResourceChanged(Cost)` → `AttackRolled` (enemy only; a miss ends here) → effects
(`UnitPushed`, `DamageDealt`, `ResourceChanged(Transfer)`) → `UnitDefeated`… → caster `UnitPushed`.

Reactions (MAGIC_SPEC §7.13): Accelerate Shot is `ReactionUsed` → `ResourceChanged(Cost)` before the shot's `DiceRolled`;
Deflect is `DiceRolled(Attack)` → `ReactionUsed` → `ResourceChanged(Cost)` → `AttackDeflected` → `AttackRolled` (miss);
Absorb Impact is `DiceRolled(Damage)` → `ReactionUsed` → `ResourceChanged(Cost)` → `DiceRolled(Absorb)` →
`DamageAbsorbed` → `DamageDealt` → `ResourceChanged(Kinetic, Gain)`. Haste is `MovePointsGained` after its cost.
