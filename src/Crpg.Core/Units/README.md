# src/Crpg.Core/Units

**Purpose:** Unit definitions (immutable content) and runtime unit state.
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Abilities`, `Crpg.Core.Magic` (pools), `Crpg.Core.Conditions`
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Data`
**Rules:** No Godot types. Definitions are immutable; `Unit` setters are `internal` and only `BattleEngine` uses them.

## Files

| File | What |
|---|---|
| `AttributeRules.cs` | Attribute numbers (Rulebook §3, PROJECT_SPEC §5); part of `RulesConfig.Attributes`. |
| `Attributes.cs` | A unit's four attributes (Rulebook §3), each 0..`AttributeRules.Max`: Might (damage, healing, kinetic), Finesse… |
| `BattleObject.cs` | What makes a unit an object (Rulebook §4.8): no turns, no side; it occupies its cells, blocks movement and sight, is… |
| `EliteRules.cs` | The Elite template's numbers (Rulebook §19); `RulesConfig.Elite`. |
| `EliteTemplate.cs` | The Elite template (Rulebook §19): a stronger version of any non-hero creature. |
| `Faction.cs` | Side a unit fights for. |
| `LevelRules.cs` | Experience and levels (Rulebook §3.4); `RulesConfig.Levels`. `DiceStepLevels` (4, 8, 12), `SidesPerDiceStep` (2), `DiceSteps(level)`. |
| `StrideSteps.cs` | Walking with action tokens (Rulebook §4.3): steps are paid from the current Stride action's points; when the next… |
| `StrideWalk.cs` | The result of walking a path with action tokens (`Walk`): the index of the last cell reached, the movement points… |
| `TurnResources.cs` | Per-turn resources (Rulebook §5.2, §4.3): the action tokens left, the movement points left in the current Stride… |
| `Unit.cs` | Runtime state of one unit in a battle. `Level` (a hero's from XP, any other unit's `UnitDefinition.Level`), `DiceSteps`, `SpellDice(dice)`; `KnownSpells` come with their dice stepped (cached per step); `SteppedConditionEffects` / `SteppedEffects(condition)` give condition effects with their giver's dice steps (Rulebook §3.4). `GodMode`: the god-mode cheat (PROJECT_SPEC §4.12). |
| `UnitDefinition.cs` | Immutable unit content (Rulebook §3.2, §8): attributes, base stats, `Level` (a creature's fixed level, 1 by default; heroes ignore it), starting items and equipment, innate abilities… |
| `UnitId.cs` | Identity of a unit in a battle; the only way other layers refer to units. |
