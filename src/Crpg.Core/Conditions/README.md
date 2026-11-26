# src/Crpg.Core/Conditions

**Purpose:** Generic conditions — statuses a unit carries for a number of its own turns, whose behaviour is data
(Rulebook §7). First users: Overheated and Frostbite (thermal overload, Rulebook §9.5).
**Depends on:** `Crpg.Core.Abilities` (`Delivery`)
**Used by:** `Crpg.Core.Abilities` (`RulesConfig.Conditions`), `Crpg.Core.Units` (`Unit.Conditions`),
`Crpg.Core.Battle` (apply / tick / damage), `Crpg.Core.Magic` (thermal overload applies them), `game/UI`
**Rules:** No Godot types. Rules never test for a specific condition id; they ask `ConditionRules` for the combined
effect. A new condition is new data; only a new kind of effect needs a new `ConditionEffect` record (and its handling
in `ConditionRules`).

## Files

### `ConditionDefinition.cs` — `sealed record ConditionDefinition(string Id, string Name, string Description, int DurationTurns, IReadOnlyList<ConditionEffect> Effects)`
`DurationTurns` = own future turns it lasts. Same id again refreshes instead of stacking.

### `ConditionCatalog.cs` — `sealed record ConditionCatalog` (`RulesConfig.Conditions`)
The conditions the rules can apply, independent of what causes them: `Overheated` (melee damage dealt × ½, 2 turns),
`Frostbite` (ranged damage dealt × ½, 2 turns), `Arrested` (Stride × ½ and no reactions, 1 turn — Arrest),
`CryoShell` (+2 Defense against melee, 1 turn — Cryo Shell), `Charged` (no effect of its own, 2 turns — the mark Electric
spells read, Rulebook §14), `MagneticAura` (a `ChargeAura` of radius 1 giving `charged`, 2 turns — Magnetic Aura), `Wet` (`ConductsLightning`,
2 turns — water, Rulebook §4.9), `Slipstream` (`NoOpportunityAttacks`, 1 turn — Rulebook §13), `Blind` (`NoRangedAttacks`; follows the steam —
`Magic/Water.UpdateBlind`, Rulebook §4.9);
`All`, `Get(id)` (throws for an unknown id); `static Default`. Thermal overload (Magic) uses them today; other
causes can apply them later.

### `ConditionEffect.cs` — `abstract record ConditionEffect`

### `DamageDealtModifier.cs` — `DamageDealtModifier(Delivery Delivery, int Numerator, int Denominator) : ConditionEffect`
Scales damage the unit deals with abilities **and spells** of that delivery; `int Apply(int damage)` rounds up (half of 5 = 3).

### `ConductsLightning.cs` — `ConductsLightning : ConditionEffect`
Lightning conducts through the holder as through the spell's conductor (Wet, Rulebook §4.9): `Magic/Lightning.Conducts`.
Grounding removes only the conductor, so this stays.

### `ChargeAura.cs` — `ChargeAura(int Radius, string ConditionId) : ConditionEffect`
The holder gives `ConditionId` to every other unit within `Radius` (never an object): applied by
`Magic/ChargeField` when the aura starts, at turn starts and after walks.

### `StrideModifier.cs` — `StrideModifier(int Numerator, int Denominator) : ConditionEffect`
Scales the movement points a turn starts with, rounded down (Arrested: 6 → 3); `int Apply(int speed)`.

### `DefenseModifier.cs` — `DefenseModifier(Delivery Delivery, int Bonus) : ConditionEffect`
Adds to the unit's Defense against attacks of that delivery (Cryo Shell: melee +2).

### `NoOpportunityAttacks.cs` — `NoOpportunityAttacks : ConditionEffect`
The holder's movement provokes no opportunity attacks (Slipstream): `Battle/OpportunityAttacks.Along` returns none.

### `NoRangedAttacks.cs` — `NoRangedAttacks : ConditionEffect`
The holder can't use ranged-delivery abilities (shots, throws, ranged spells; Blind) — the validator refuses with
`Blinded`. Reactions aren't commands and aren't affected.

### `NoReactions.cs` — `NoReactions : ConditionEffect`
The unit can't react while it has it (Arrested): no opportunity attacks, no reaction spells.

### `ActiveCondition.cs` — `sealed record ActiveCondition(ConditionDefinition Definition, int TurnsLeft, bool AppliedThisTurn)`
A condition on a unit now. `AppliedThisTurn`: applied during the unit's own turn, so that turn's end doesn't count.

### `ConditionRules.cs` — static class `ConditionRules`
- `int ModifyDamageDealt(IEnumerable<ActiveCondition> conditions, Delivery delivery, int damage, int minimum)` — every
  matching `DamageDealtModifier` in order, never below `minimum`. Used by weapon attacks, spell damage, Push collisions
  and previews.
- `int ModifyStride(IEnumerable<ActiveCondition> conditions, int speed)` — every `StrideModifier` (turn start).
- `bool AllowsReactions(IEnumerable<ActiveCondition> conditions)` — false with a `NoReactions` effect (`Unit.CanReact`).
- `bool ConductsLightning(IEnumerable<ActiveCondition> conditions)` — any `ConductsLightning` effect (Wet).
- `bool AllowsRangedAttacks(IEnumerable<ActiveCondition> conditions)` — false with a `NoRangedAttacks` effect (Blind).
- `bool ProvokesOpportunityAttacks(IEnumerable<ActiveCondition> conditions)` — false with a `NoOpportunityAttacks` effect.
- `IEnumerable<ChargeAura> Auras(IEnumerable<ActiveCondition> conditions)` — the auras a unit holds (Magnetic Aura).
- `int DefenseBonus(conditions, delivery)` — the highest positive matching `DefenseModifier` (bonuses don't stack); `int DefensePenalty(conditions, delivery)` — the negative ones, summed (`Unit.DefenseAgainst`).

## Notes
- Applying and counting down live in `Battle/StateOps` (`ApplyCondition`, `TickConditions` at the end of the unit's own
  turn, before `TurnEnded`); events are `ConditionApplied` / `ConditionRemoved`.
