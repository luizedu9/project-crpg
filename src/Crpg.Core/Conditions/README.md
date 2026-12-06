# src/Crpg.Core/Conditions

**Purpose:** Generic conditions — statuses a unit carries for some turns, whose behaviour is data (Rulebook §7).
**Depends on:** `Crpg.Core.Abilities` (`Delivery`), `Crpg.Core.Units` (`UnitId`: a condition's clock)
**Used by:** `Crpg.Core.Abilities` (`RulesConfig.Conditions`), `Crpg.Core.Units` (`Unit.Conditions`),
`Crpg.Core.Battle` (apply / tick / attack rolls), `Crpg.Core.Magic` (overload, spells, HP casting), `game/UI`
**Rules:** No Godot types. Rules never test for a specific condition id; they ask `ConditionRules` for the combined
effect. A new condition is new data; only a new kind of effect needs a new `ConditionEffect` record (and its handling
in `ConditionRules`).

## Files

### `ConditionDefinition.cs` — `sealed record ConditionDefinition(string Id, string Name, string Description, int DurationTurns, IReadOnlyList<ConditionEffect> Effects)`
`DurationTurns` = turns of its clock it lasts (0 = only the turn it is gained: Frost Tip, Searing Weapon). Init: `bool Stacks` (gaining it
again adds a stack: Corruption), `bool UntilCombatEnds` (never counts down), `string? Cancels` (the condition it removes when
gained: Heavy ↔ Buoyant). `bool BearerClock` (its clock is always the bearer), `bool CasterClock` (its clock is always its source: Levitated, "until the end of the caster's next turn").
`bool EndsAtTurnStart` (it ends when its bearer's turn starts: Braced, `StateOps.EndAtTurnStart`). Otherwise the same id
again refreshes it.

### `ConditionCatalog.cs` — `sealed record ConditionCatalog` (`RulesConfig.Conditions`)
Every Rulebook §7 condition, independent of what causes it: `Arrested`, `Heavy`, `Buoyant`, `Levitated`, `Scorched`,
`Chilled` (marks with no effect, 2 turns; Rulebook §9.6), `Overheated`, `Frostbite`, `FrostTip`, `SearingWeapon`, `Wet`, `Blind` (the steam's), `Blinded` (`blinded`, shown as Blind: Blinding Flash's
1 turn, kept apart so leaving steam doesn't end it), `Slipstream`, `StaticCharge`, `Charged`, `Superconductor`
(`Superconducts(1d6)`, 2 turns on its caster's clock), `Stunned` (`TokenLoss(1)`, ends at the start of its bearer's
turn), `MagneticAura` (a
`ChargeAura` of radius 2), `Dazzled`, `Veiled` (`Veil(1)`), `Silenced` (`NoSpells`, 1 turn: Thunderclap), `Pinned`, `Hardened` (+2 Defense: Mineral Crust, Hardening Draught),
`Unstable` (Chemical; it goes off at its bearer's turn end), `VenomCoating`, `Poisoned`, `Corroded`, `Corruption`, `Accelerated` (`ProjectileBoost(2, 1d4)`), `Braced`
(`AbsorbsImpact(1d4)`, ends at the start of its bearer's turn), `Launched` (`MeleeBonusDamage(1d6)`) — the three Kinetic
ones on the bearer's clock (Rulebook §10); `All`, `Get(id)` (throws for an unknown id);
`static Default`. Frost Tip carries a `ProjectileChill(2, 1)`, Searing Weapon a `WeaponHeat(1d4)`, Static Charge a
`WeaponCondition("charged")`; Magnetic Aura also charges its bearer. Venom Coating carries a
`WeaponCondition("poisoned")`, Poisoned a
`StartOfTurnDamage(1d4, Chemical)` (Rulebook §16). Levitated: `NoStride`, `NoMeleeAttacks`, `IncomingAttackModifier(Ranged, +2)`,
`IgnoresGroundStates`, `CasterClock`. Lightened (`lightened`, shown as Buoyant): Buoyant's effects while in a Lighten zone, cancels Heavy, never counts down (`Magic/Gravity`).

### `ConditionEffect.cs` — `abstract record ConditionEffect`

### `AttackDowngrade.cs` — `AttackDowngrade(bool Physical) : ConditionEffect`
The holder's attacks that deal physical (Frostbite) or other (Overheated) damage drop one tier (Rulebook §2.2) — in
`Battle/Reactions.RollAttack` and the previews.

### `AttackRollModifier.cs` — `AttackRollModifier(int Bonus) : ConditionEffect`
Added to the holder's attack rolls (Dazzled −2).

### `ConductsLightning.cs` — `ConductsLightning : ConditionEffect`
Lightning conducts through the holder as through the spell's conductor (Wet, Rulebook §4.9): `Magic/Lightning.Conducts`.
Grounding removes only the conductor, so this stays.

### `ChargeAura.cs` — `ChargeAura(int Radius, string ConditionId) : ConditionEffect`
The holder gives `ConditionId` to itself and to every other unit within `Radius` (never an object): applied by
`Magic/ChargeField` when the aura starts, at turn starts and after walks.

### `StrideModifier.cs` — `StrideModifier(int Numerator, int Denominator) : ConditionEffect`
Scales the points of each Stride action, rounded down (Arrested, Heavy: 6 → 3); `int Apply(int stride)`.

### `StrideAdjustment.cs` — `StrideAdjustment(int Points) : ConditionEffect`
Adds points to each Stride action after the scaling (Buoyant +2).

### `ForcedMovementModifier.cs` — `ForcedMovementModifier(int Numerator, int Denominator) : ConditionEffect`
Scales shoves, pulls and slides on the holder, rounded down (Heavy × ½, Buoyant × 2; Rulebook §4.4); `int Apply(int cells)`.

### `NoForcedMovement.cs` — `NoForcedMovement : ConditionEffect`
The holder can't be shoved, pulled or slid (Pinned); the effect's other damage still applies.

### `DoublesCollisionDice.cs` — `DoublesCollisionDice : ConditionEffect`
Collisions the holder takes part in double their dice before splitting (Heavy).

### `IgnoresGroundStates.cs` — `IgnoresGroundStates : ConditionEffect`
The holder ignores ground states (Buoyant, Levitated): no oil slip, soaking or burning from cells.

### `ProjectileChill.cs` — `ProjectileChill(int HeatOnHit, int HeatOnGraze) : ConditionEffect`
The bearer's next physical projectile, on a Hit, gives its target a chilling effect and the bearer `HeatOnHit` Heat; on a
Graze only `HeatOnGraze` Heat (an object gives none); the condition ends when that shot is fired, whatever it rolls
(Frost Tip, Rulebook §12) — `Battle/Reactions.LoadShot`.

### `WeaponHeat.cs` — `WeaponHeat(DiceExpression Damage) : ConditionEffect`
While it lasts, each of the bearer's weapon Hits (a weapon or opportunity attack, not a spell) deals `Damage` Fire more,
as its own damage, and gives the target a heating effect; a Graze gets neither (Searing Weapon, Rulebook §12).

### `WeaponCondition.cs` — `WeaponCondition(string ConditionId) : ConditionEffect`
The bearer's next basic attack — weapon, unarmed, natural or opportunity, melee or projectile; not a spell — gives its
target `ConditionId` on a Hit (never on a Graze or an object); the condition ends when that attack is made, whatever it
rolls (Venom Coating, Rulebook §16; Static Charge, §14) — `Magic/Chemistry.CoatWeapon`.

### `StartOfTurnDamage.cs` — `StartOfTurnDamage(DiceExpression Damage, DamageType Type) : ConditionEffect`
At the start of the bearer's turn, before everything else, it takes `Damage` of `Type` — no roll, no Might (Poisoned
`1d4` Chemical, Rulebook §5.3) — `Magic/Chemistry.StartOfTurn`.

### `Superconducts.cs` — `Superconducts(DiceExpression JumpBonus) : ConditionEffect`
Superconductor (Rulebook §7, §14): the bearer counts as Charged for lightning; the lightning of the condition's clock (its
caster) passes through it harmlessly — no damage, no grounding — and may jump to it though it is an ally; each jump that
leaves it adds `JumpBonus` — `Magic/Lightning.Conducts`, `Shields`, `JumpBonus`.

### `TokenLoss.cs` — `TokenLoss(int Tokens) : ConditionEffect`
The bearer starts its next turn with `Tokens` fewer action tokens (Stunned, Rulebook §7) — `Battle/CommandExecutor.StartTurn`.

### `NoStride.cs` — `NoStride : ConditionEffect`
The holder can't Stride (Levitated, Pinned): Stride actions give 0 points.

### `DefenseModifier.cs` — `DefenseModifier(int Bonus) : ConditionEffect`
Adds to the unit's Defense against every attack (Hardened +2; Corroded −2).

### `HpCastingMultiplier.cs` — `HpCastingMultiplier : ConditionEffect`
Corruption's marker: its stacks multiply the HP of casting with HP (Rulebook §9.3; `Magic/Energy.GiveMana`).

### `NoOpportunityAttacks.cs` — `NoOpportunityAttacks : ConditionEffect`
The holder's movement provokes no opportunity attacks (Slipstream): `Battle/OpportunityAttacks.Along` returns none.

### `DelayedBlast.cs` — `DelayedBlast(DiceExpression Damage, DiceExpression Splash, int Radius, DamageType Type) : ConditionEffect`
Unstable (Rulebook §7, Half-Life §17): at the end of its bearer's turn in its last turn it goes off
(`Magic/Chemistry.GoOff`): `Damage` + the giver's Might (`ActiveCondition.SourceMight`) to the bearer, `Splash` to each
other unit within `Radius` (no roll, no Might), then it ends.

### `NoSpells.cs` — `NoSpells : ConditionEffect`
Silenced (Rulebook §15): the holder can't cast spells, Reaction spells included — the validator refuses with
`Silenced`, `Reactions` offers it none (`Magic/Waves.IsSilenced`, which also covers standing inside a Hush).

### `NoRangedAttacks.cs` — `NoRangedAttacks : ConditionEffect`
The holder can't use ranged-delivery abilities (shots, throws, ranged spells; Blind) — the validator refuses with
`Blinded`. Reactions aren't commands and aren't affected.

### `NoMeleeAttacks.cs` — `NoMeleeAttacks : ConditionEffect`
The holder can neither make nor receive melee attacks (Levitated, Rulebook §7): a melee weapon, unarmed or natural attack,
an opportunity attack, or a melee spell aimed at a unit it rolls against — by the holder or at it (validator: `Levitated`;
`Battle/OpportunityAttacks`). Areas are never melee attacks.

### `IncomingAttackModifier.cs` — `IncomingAttackModifier(Delivery Delivery, int Bonus) : ConditionEffect`
Attack rolls of that delivery against the holder get `Bonus` (Levitated: ranged +2) — in `Battle/Reactions.RollAttack` and
the previews.

### `NoReactions.cs` — `NoReactions : ConditionEffect`
The unit can't react while it has it (Arrested): no opportunity attacks, no reaction spells.

### `Veil.cs` — `Veil(int Reach) : ConditionEffect`
Veiled (Rulebook §15): enemies farther than `Reach` (1) can't target the holder directly — single targets, second targets,
Flare's target (validator: `TargetVeiled`); areas aimed at a cell still reach it. Ends (`Magic/Light`) when the holder
attacks (opportunity attacks too), casts a damaging spell or a spell that rolls against an enemy, or is caught by a
Flare.

### `ProjectileBoost.cs` — `ProjectileBoost(int AttackBonus, DiceExpression Damage) : ConditionEffect`
Accelerated (Rulebook §7, §10): the bearer's next physical projectile gets `+AttackBonus` to the d20 and `Damage` more
(`Battle/Reactions.LoadShot`, with the ammunition; the condition ends with that shot, whatever it rolls).

### `AbsorbsImpact.cs` — `AbsorbsImpact(DiceExpression Reduction) : ConditionEffect`
Braced (Rulebook §7): each melee or collision damage the bearer takes drops by a `Reduction` roll (to 0 at least), and it
gains the prevented amount as kinetic (`Battle/Reactions.TakeDamage`, `DamageAbsorbed`).

### `MeleeBonusDamage.cs` — `MeleeBonusDamage(DiceExpression Damage) : ConditionEffect`
Launched (Rulebook §7, §10): the bearer's next aimed melee attack that deals damage adds `Damage` (`Battle/Reactions.RollAttack`;
the condition ends with that attack, whatever it rolls).

### `ActiveCondition.cs` — `sealed record ActiveCondition(ConditionDefinition Definition, int TurnsLeft, bool AppliedThisTurn)`
A condition on a unit now. Init `UnitId Clock` — whose turns count it down (Rulebook §7: the caster for one's own spell
or an ally's spell aimed at the bearer, otherwise the bearer); `int Stacks` (1); `int SourceMight` — the giver's Might
(Unstable's blast), 0 = none. `AppliedThisTurn`: applied during its clock's turn, so that turn's end doesn't count.

### `ConditionRules.cs` — static class `ConditionRules`
- `int ModifyStride(conditions, stride)` — 0 with `NoStride`; else every `StrideModifier`, then every `StrideAdjustment`.
- `int DefenseBonus(conditions)` — the highest positive `DefenseModifier` (bonuses don't stack); `int DefensePenalty(conditions)` — the negative ones, summed (`Unit.CurrentDefense`).
- `int AttackRollBonus(conditions)` — every `AttackRollModifier`; `int IncomingAttackBonus(conditions, delivery)` — every
  matching `IncomingAttackModifier` on the target; `bool AllowsMeleeAttacks(conditions)` — false with `NoMeleeAttacks`. `bool DowngradesAttack(conditions, bool physicalDamage)` — an `AttackDowngrade` for that damage kind.
- `int Corruption(conditions)` — the stacks of `HpCastingMultiplier` conditions.
- `int ModifyForcedMovement(conditions, cells)` — 0 with `NoForcedMovement`, else every `ForcedMovementModifier`;
  `bool DoublesCollisionDice(conditions)`; `bool IgnoresGroundStates(conditions)`.
- `bool AllowsReactions(IEnumerable<ActiveCondition> conditions)` — false with a `NoReactions` effect (`Unit.CanReact`).
- `int? VeilReach(conditions)` — the smallest `Veil` reach, null when not veiled.
- `bool ConductsLightning(IEnumerable<ActiveCondition> conditions)` — any `ConductsLightning` effect (Wet).
- `bool AllowsRangedAttacks(IEnumerable<ActiveCondition> conditions)` — false with a `NoRangedAttacks` effect (Blind).
- `bool AllowsSpells(IEnumerable<ActiveCondition> conditions)` — false with a `NoSpells` effect (Silenced).
- `bool ProvokesOpportunityAttacks(IEnumerable<ActiveCondition> conditions)` — false with a `NoOpportunityAttacks` effect.
- `IEnumerable<ChargeAura> Auras(IEnumerable<ActiveCondition> conditions)` — the auras a unit holds (Magnetic Aura).

## Notes
- Applying and counting down live in `Battle/StateOps` (`ApplyCondition`; `TickConditions` at the end of each turn, for
  every condition whose clock that turn is, before `TurnEnded`); events are `ConditionApplied` / `ConditionRemoved`. All
  conditions end with the combat (Corruption included).
