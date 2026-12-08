# src/Crpg.Core/Conditions

**Purpose:** Generic conditions — statuses a unit carries for some turns, whose behaviour is data (Rulebook §7).
**Depends on:** `Crpg.Core.Abilities` (`Delivery`), `Crpg.Core.Units` (`UnitId`: a condition's clock)
**Used by:** `Crpg.Core.Abilities` (`RulesConfig.Conditions`), `Crpg.Core.Units` (`Unit.Conditions`),
`Crpg.Core.Battle` (apply / tick / attack rolls), `Crpg.Core.Magic` (overload, spells, HP casting), `game/UI`
**Rules:** No Godot types. Rules never test for a specific condition id; they ask `ConditionRules` for the combined
effect. A new condition is new data; only a new kind of effect needs a new `ConditionEffect` record (and its handling
in `ConditionRules`).

## Files

| File | What |
|---|---|
| `AbsorbsImpact.cs` | Each melee or collision damage the bearer takes is reduced by `Reduction` (rolled each time, to 0 at least), and the… |
| `ActiveCondition.cs` | A condition on a unit right now. |
| `AttackDowngrade.cs` | The unit's attacks that deal damage of this kind are downgraded one tier (Rulebook §2.2): Physical damage… |
| `AttackRollModifier.cs` | Adds `Bonus` to the unit's attack rolls (Dazzled: −2). |
| `ChargeAura.cs` | An aura (Magnetic Aura, Rulebook §14): every other unit within `Radius` cells of the holder gets the condition… |
| `ConditionCatalog.cs` | The conditions of Rulebook §7, part of `RulesConfig.Conditions`. |
| `ConditionDefinition.cs` | A status a unit can carry for some turns (Rulebook §7), e.g. |
| `ConditionEffect.cs` | One thing a condition changes while active. |
| `ConditionRules.cs` | How active conditions change rule numbers. |
| `ConductsLightning.cs` | Lightning conducts through the holder as if it had the spell's conductor (Wet, Rulebook §4.9): chain jumps reach it… |
| `DefenseModifier.cs` | Adds `Bonus` to the unit's Defense against every attack (Hardened +2; Corroded −2). |
| `DelayedBlast.cs` | Unstable (Rulebook §7): at the end of its bearer's next turn it goes off — the bearer takes `Damage` + the Might of… |
| `DoublesCollisionDice.cs` | Collisions the holder takes part in double their dice, before splitting (Heavy; Rulebook §4.4). |
| `ForcedMovementModifier.cs` | Scales the cells of every shove, pull or slide on the holder, rounded down (Rulebook §4.4): Heavy × ½, Buoyant × 2. |
| `HpCastingMultiplier.cs` | No effect by itself: each stack multiplies the HP a unit pays to cast with HP (Corruption, Rulebook §9.3) —… |
| `IgnoresGroundStates.cs` | The holder ignores ground states (Buoyant, Levitated; Rulebook §4.1): no oil slip, no soaking from water, no burning… |
| `IncomingAttackModifier.cs` | Attack rolls of `Delivery` against the holder get `Bonus` (Levitated: ranged +2). |
| `MeleeBonusDamage.cs` | The bearer's next melee attack — a weapon, unarmed, natural or opportunity attack, or a melee spell aimed at one… |
| `NoForcedMovement.cs` | The holder can't be shoved, pulled or slid (Pinned; Rulebook §4.4). |
| `NoMeleeAttacks.cs` | The holder can neither make nor receive melee attacks (Levitated, Rulebook §7): no melee weapon, unarmed or natural… |
| `NoRangedAttacks.cs` | The holder can't use ranged abilities — weapon shots, throws or ranged spells (Blind, Rulebook §4.9); melee and… |
| `NoReactions.cs` | The unit can't react while it has this (Arrested): no opportunity attacks, no reaction spells (Rulebook §6.2). |
| `NoSpells.cs` | The holder can't cast spells, Reaction spells included (Silenced, Rulebook §7, §15); weapon attacks, items and aid… |
| `NoStride.cs` | The unit can't Stride while it has this (Levitated, Pinned): each Stride action gives 0 points. |
| `ProjectileBoost.cs` | The bearer's next physical projectile gets `AttackBonus` to its roll and `Damage` in its damage roll; the condition… |
| `ProjectileChill.cs` | Frost Tip (Rulebook §12): the bearer's next ranged weapon attack (a physical projectile), on a Hit or Critical,… |
| `StartOfTurnDamage.cs` | At the start of the bearer's turn it takes `Damage` of `Type` — no roll to hit, no Might (Poisoned: `1d4` Chemical,… |
| `StrideAdjustment.cs` | Adds `Points` to each Stride action, after any `StrideModifier` (Buoyant: +2). |
| `StrideModifier.cs` | Scales the unit's movement points at the start of its turn by `Numerator`/`Denominator`, rounded down (Arrested:… |
| `Superconducts.cs` | Superconductor (Rulebook §7, §14): the bearer counts as Charged for lightning, but its clock's (the caster's) own… |
| `TokenLoss.cs` | Stunned (Rulebook §7): the bearer starts its next turn with `Tokens` fewer action tokens; the condition ends as that… |
| `Veil.cs` | Veiled (Rulebook §15): enemies beyond `Reach` cells can't target the holder directly (areas still affect it). |
| `WeaponCondition.cs` | The bearer's next basic attack — weapon, unarmed, natural or opportunity, melee or projectile — gives its target… |
| `WeaponHeat.cs` | Searing Weapon (Rulebook §12): while it lasts, each of the bearer's weapon Hits (a Basic Weapon Attack or an… |
