# src/Crpg.Core/Battle/Events

**Purpose:** Battle events — immutable, ordered records of what happened, used to drive presentation (spec §6.3, §7).
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`
**Used by:** `Crpg.Core.Battle`, `game/Presentation/Events`, `game/UI`
**Rules:** Records only; each carries enough data to animate without querying state.

## Files

### `IBattleEvent.cs` — marker interface `IBattleEvent`

### `BattleStarted.cs` — `BattleStarted(IReadOnlyList<UnitId> TurnOrder)`
### `RoundStarted.cs` — `RoundStarted(int Round)` — first round is 1.
### `TurnStarted.cs` — `TurnStarted(UnitId Unit)`
### `UnitMoved.cs` — `UnitMoved(UnitId Unit, IReadOnlyList<GridPos> Path, int CostSpent)` — `Path` starts with the origin cell.
### `AbilityUsed.cs` — `AbilityUsed(UnitId User, AbilityId Ability, GridPos Target, string VisualId)`
### `AttackRolled.cs` — `AttackRolled(UnitId Attacker, UnitId Target, int NaturalRoll, int Total, int TargetAc, bool Hit, bool Critical)`
### `DamageDealt.cs` — `DamageDealt(UnitId Target, int Amount, DamageType Type, int HpAfter)` — `HpAfter` floors at 0.
### `UnitDefeated.cs` — `UnitDefeated(UnitId Unit)`
### `TurnEnded.cs` — `TurnEnded(UnitId Unit)`
### `BattleEnded.cs` — `BattleEnded(Faction Winner)`
### `WeaponEquipped.cs` — `WeaponEquipped(UnitId Unit, string WeaponId)` — the weapon now in hand (§3.12).
### `WeaponLost.cs` — `WeaponLost(UnitId Unit, string WeaponId)` — left the inventory (e.g. thrown); the unit is unarmed.

All are `sealed record … : IBattleEvent`.

## Notes
Records holding lists compare those lists by reference; compare contents explicitly in tests.
