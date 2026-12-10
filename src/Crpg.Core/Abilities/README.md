# src/Crpg.Core/Abilities

**Purpose:** Ability definitions, range targeting, attack resolution and preview numbers (weapons are items: `Items/`).
**Depends on:** `Crpg.Core.Dice`, `Crpg.Core.Grid`, `Crpg.Core.Magic` (spell data), `Crpg.Core.Conditions` (catalog)
**Used by:** `Crpg.Core.Units`, `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`
**Rules:** No Godot types. Rule numbers come from `RulesConfig`, never literals.

## Files

| File | What |
|---|---|
| `AbilityCost.cs` | What an ability spends from the unit's turn (PROJECT_SPEC §4.2, Rulebook §5.2). |
| `AbilityDefinition.cs` | Immutable ability content (PROJECT_SPEC §4.2, Rulebook §3). `WithDiceSteps`: a spell with its dice (and the dice in its text) made bigger by the caster's level (Rulebook §3.4). |
| `AbilityId.cs` | Identity of an ability within a unit (e.g. |
| `AbilitySource.cs` | Where an ability comes from (Rulebook §3). |
| `AbilityTargeting.cs` | Range checks for abilities, using octagonal distance only (Rulebook §4.2, PROJECT_SPEC §4.2). |
| `AidKind.cs` | What an aid ability (`Aid`) does to a Downed ally (Rulebook §3.3). |
| `AttackAttribute.cs` | The attribute an ability adds to its d20 (Rulebook §2.2, the Attack column of every table). |
| `AttackOutcome.cs` | Result of one attack (Rulebook §2.2). |
| `AttackResolver.cs` | Attack resolution and preview numbers (Rulebook §2.2, §2.3): `d20 + attack bonus` against Defense gives a Critical… |
| `AttackRoll.cs` | The d20 part of an attack: natural roll, total with bonus, and its outcome tier (Rulebook §2.2). |
| `DamageType.cs` | Damage type (Rulebook §2.3); Resistance and Vulnerability are per type. |
| `Delivery.cs` | How an ability reaches its target (Rulebook §3, §4.6). |
| `RollOutcome.cs` | The outcome tier of an attack roll (Rulebook §2.2), lowest first: a downgrade moves one step down (`Critical → Hit →… |
| `RulesConfig.cs` | Rule numbers in one place (PROJECT_SPEC §10 "no magic numbers"). |
| `TargetRule.cs` | What an ability may target (PROJECT_SPEC §4.2). |
