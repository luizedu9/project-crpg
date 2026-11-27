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
`DurationTurns` = turns of its clock it lasts (0 = only the turn it is gained: Thermal Tip). Init: `bool Stacks` (gaining it
again adds a stack: Corruption), `bool UntilCombatEnds` (never counts down), `string? Cancels` (the condition it removes when
gained: Heavy ↔ Buoyant). `bool BearerClock` (its clock is always the bearer: Levitated, "until the end of its next turn"). Otherwise the same id
again refreshes it.

### `ConditionCatalog.cs` — `sealed record ConditionCatalog` (`RulesConfig.Conditions`)
Every Rulebook §7 condition, independent of what causes it: `Arrested`, `Heavy`, `Buoyant`, `Levitated`, `Overheated`,
`Frostbite`, `CryoShell`, `ThermalTip`, `Wet`, `Blind` (the steam's), `Blinded` (`blinded`, shown as Blind: Overglow's
1 turn, kept apart so leaving steam doesn't end it), `Slipstream`, `StaticBolt`, `Charged`, `MagneticAura` (a
`ChargeAura` of radius 2), `Dazzled`, `Veiled` (`Veil(1)`), `LuminousAura` (`LightAura(2, "dazzled")`), `Pinned`,
`Stoneskin`, `VenomCoating`, `Poisoned`, `Corroded`, `Corruption`; `All`, `Get(id)` (throws for an unknown id);
`static Default`. Thermal Tip carries a `ProjectileHeat(2)`, Static Bolt a `ProjectileCharge("charged")`; Magnetic Aura
also charges its bearer. Venom Coating carries a `WeaponPoison("poisoned")`, Poisoned a
`StartOfTurnDamage(1d4, Chemical)` (Rulebook §17). Levitated: `NoStride`, `NoMeleeAttacks`, `IncomingAttackModifier(Ranged, +2)`,
`IgnoresGroundStates`, `BearerClock`.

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
The holder ignores ground states (Buoyant, Levitated): no rubble cost, oil slip, soaking or burning from cells.

### `ProjectileHeat.cs` — `ProjectileHeat(int Heat) : ConditionEffect`
The bearer's next physical projectile carries `Heat` to its target on a Hit (half on a Graze); the condition ends when
that shot is fired, whatever it rolls (Thermal Tip, Rulebook §12.1) — `Battle/Reactions.LoadShot`.

### `WeaponPoison.cs` — `WeaponPoison(string ConditionId) : ConditionEffect`
The bearer's next basic attack — weapon, unarmed, natural or opportunity, melee or projectile; not a spell — gives its
target `ConditionId` on a Hit (never on a Graze or an object); the condition ends when that attack is made, whatever it
rolls (Venom Coating, Rulebook §17) — `Magic/Chemistry.CoatWeapon`.

### `StartOfTurnDamage.cs` — `StartOfTurnDamage(DiceExpression Damage, DamageType Type) : ConditionEffect`
At the start of the bearer's turn, before everything else, it takes `Damage` of `Type` — no roll, no Might (Poisoned
`1d4` Chemical, Rulebook §5.3) — `Magic/Chemistry.StartOfTurn`.

### `ProjectileCharge.cs` — `ProjectileCharge(string ConditionId) : ConditionEffect`
The bearer's next physical projectile gives its target `ConditionId` on a Hit (never on a Graze); the condition ends when
that shot is fired, whatever it rolls (Static Bolt, Rulebook §14) — `Battle/Reactions.LoadShot`.

### `NoStride.cs` — `NoStride : ConditionEffect`
The holder can't Stride (Levitated, Pinned): Stride actions give 0 points.

### `DefenseModifier.cs` — `DefenseModifier(Delivery? Delivery, int Bonus) : ConditionEffect`
Adds to the unit's Defense against attacks of that delivery, or every attack when null (Cryo Shell: melee +2;
Stoneskin +2; Corroded −2).

### `HpCastingMultiplier.cs` — `HpCastingMultiplier : ConditionEffect`
Corruption's marker: its stacks multiply the HP of casting with HP (Rulebook §9.3; `Magic/Energy.GiveMana`).

### `NoOpportunityAttacks.cs` — `NoOpportunityAttacks : ConditionEffect`
The holder's movement provokes no opportunity attacks (Slipstream): `Battle/OpportunityAttacks.Along` returns none.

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
attacks (opportunity attacks too), casts a damaging spell or a spell that rolls against an enemy, is caught by a Flare,
or stands within a `LightAura`.

### `LightAura.cs` — `LightAura(int Radius, string DazzleCondition) : ConditionEffect`
Luminous Aura (Rulebook §15): within `Radius` (2) of the holder no unit stays Veiled (`Magic/Light.Update`), darkness
is lit (`BattleState.IsDark`), and an enemy aiming an attack roll at the holder gains `DazzleCondition` (Dazzled) before
the roll (`Battle/Reactions.RollAttack`; not area rolls or jumps).

### `ActiveCondition.cs` — `sealed record ActiveCondition(ConditionDefinition Definition, int TurnsLeft, bool AppliedThisTurn)`
A condition on a unit now. Init `UnitId Clock` — whose turns count it down (Rulebook §7: the caster for one's own spell
or an ally's spell aimed at the bearer, otherwise the bearer); `int Stacks` (1). `AppliedThisTurn`: applied during its
clock's turn, so that turn's end doesn't count.

### `ConditionRules.cs` — static class `ConditionRules`
- `int ModifyStride(conditions, stride)` — 0 with `NoStride`; else every `StrideModifier`, then every `StrideAdjustment`.
- `int DefenseBonus(conditions, delivery)` — the highest positive matching `DefenseModifier` (bonuses don't stack); `int DefensePenalty(conditions, delivery)` — the negative ones, summed (`Unit.DefenseAgainst`).
- `int AttackRollBonus(conditions)` — every `AttackRollModifier`; `int IncomingAttackBonus(conditions, delivery)` — every
  matching `IncomingAttackModifier` on the target; `bool AllowsMeleeAttacks(conditions)` — false with `NoMeleeAttacks`. `bool DowngradesAttack(conditions, bool physicalDamage)` — an `AttackDowngrade` for that damage kind.
- `int Corruption(conditions)` — the stacks of `HpCastingMultiplier` conditions.
- `int ModifyForcedMovement(conditions, cells)` — 0 with `NoForcedMovement`, else every `ForcedMovementModifier`;
  `bool DoublesCollisionDice(conditions)`; `bool IgnoresGroundStates(conditions)`.
- `bool AllowsReactions(IEnumerable<ActiveCondition> conditions)` — false with a `NoReactions` effect (`Unit.CanReact`).
- `int? VeilReach(conditions)` — the smallest `Veil` reach, null when not veiled; `IEnumerable<LightAura> LightAuras(conditions)`.
- `bool ConductsLightning(IEnumerable<ActiveCondition> conditions)` — any `ConductsLightning` effect (Wet).
- `bool AllowsRangedAttacks(IEnumerable<ActiveCondition> conditions)` — false with a `NoRangedAttacks` effect (Blind).
- `bool ProvokesOpportunityAttacks(IEnumerable<ActiveCondition> conditions)` — false with a `NoOpportunityAttacks` effect.
- `IEnumerable<ChargeAura> Auras(IEnumerable<ActiveCondition> conditions)` — the auras a unit holds (Magnetic Aura).

## Notes
- Applying and counting down live in `Battle/StateOps` (`ApplyCondition`; `TickConditions` at the end of each turn, for
  every condition whose clock that turn is, before `TurnEnded`); events are `ConditionApplied` / `ConditionRemoved`. All
  conditions end with the combat (Corruption included).
