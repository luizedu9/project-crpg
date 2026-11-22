# src/Crpg.Core/Battle/Events

**Purpose:** Battle events — immutable, ordered records of what happened, used to drive presentation (spec §6.3, §7).
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Magic`
**Used by:** `Crpg.Core.Battle`, `game/Presentation/Events`, `game/UI`
**Rules:** Records only; each carries enough data to animate without querying state.

## Files

### `IBattleEvent.cs` — marker interface `IBattleEvent`

### `BattleStarted.cs` — `BattleStarted(IReadOnlyList<UnitId> TurnOrder)`
### `RoundStarted.cs` — `RoundStarted(int Round)` — first round is 1.
### `TurnStarted.cs` — `TurnStarted(UnitId Unit)`
### `UnitMoved.cs` — `UnitMoved(UnitId Unit, IReadOnlyList<GridPos> Path, int CostSpent)` — `Path` starts with the origin cell.
### `AbilityUsed.cs` — `AbilityUsed(UnitId User, AbilityId Ability, GridPos Target, string VisualId)`
### `AttackRolled.cs` — `AttackRolled(UnitId Attacker, UnitId Target, int NaturalRoll, int Total, int TargetAc, bool Hit, bool Critical, Delivery Delivery)`
`Total` = d20 + attacker's Finesse; `TargetAc` = the target's AC for `Delivery` (base + Might or Finesse bonus).
### `DamageDealt.cs` — `DamageDealt(UnitId Target, int Amount, DamageType Type, int HpAfter)` — `HpAfter` floors at 0.
### `UnitDefeated.cs` — `UnitDefeated(UnitId Unit)`
### `TurnEnded.cs` — `TurnEnded(UnitId Unit)`
### `BattleEnded.cs` — `BattleEnded(Faction Winner)`
### `WeaponEquipped.cs` — `WeaponEquipped(UnitId Unit, string WeaponId)` — the weapon now in hand (§3.12).
### `WeaponLost.cs` — `WeaponLost(UnitId Unit, string WeaponId)` — left the inventory (e.g. thrown); the unit is unarmed.
### `ResourceChanged.cs` — `ResourceChanged(UnitId Unit, PoolKind Pool, int Before, int After, ResourceChangeCause Cause)` — a magic pool changed (only emitted when the value changes); `int Delta`.
### `ConditionApplied.cs` — `ConditionApplied(UnitId Unit, string ConditionId, string Name, int Turns)` — gained or refreshed.
### `ConditionRemoved.cs` — `ConditionRemoved(UnitId Unit, string ConditionId, string Name)` — ran out at the end of the unit's own turn.
### `UnitPushed.cs` — `UnitPushed(UnitId Unit, IReadOnlyList<GridPos> Path, bool StoppedEarly, UnitId? BlockedBy)` — forced move; `Path` starts at the origin (may be only it); `BlockedBy` = the unit it ran into, null for wall/chasm/corner/edge; `int CellsMoved`.

All are `sealed record … : IBattleEvent`.

## Notes
Records holding lists compare those lists by reference; compare contents explicitly in tests.

Event orders added by magic (MAGIC_SPEC): a move is `UnitMoved` → `ResourceChanged(Kinetic, Gain)`; a weapon hit is
`AttackRolled` → `ResourceChanged(Kinetic +2, Gain)` → `DamageDealt`; End Turn is `ResourceChanged(Decay)`… → `ConditionRemoved`… → `TurnEnded`;
a thermal overload is `ResourceChanged(Overload)` → `ConditionApplied` → `DamageDealt`;
a spell is `AbilityUsed` → `ResourceChanged(Cost)` → `AttackRolled` (enemy only; a miss ends here) → effects
(`UnitPushed`, `DamageDealt`, `ResourceChanged(Transfer)`) → `UnitDefeated`… → caster `UnitPushed`.
