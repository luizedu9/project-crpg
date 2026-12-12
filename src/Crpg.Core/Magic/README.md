# src/Crpg.Core/Magic

The magic framework (Rulebook §9): pools, spell data, the shared effects and spell execution. Spells are abilities
(same `UseAbilityCommand`, validator and events); numbers live in `MagicRules` or content. No Godot types.
School code is in the subfolders — open only the one you change:
`Costs/`, `Areas/`, `Kinetic/`, `Thermal/`, `Electric/`, `Atmosphere/`, `Gravity/`, `Waves/`, `Chemistry/`, `Matter/`.

**Namespace:** `Crpg.Core.Magic` (every Magic subfolder shares it). Rules: Rulebook §9.

| File | What |
|---|---|
| `ResourcePool.cs` | `ResourcePool(Min, Max, Value)` — clamped pool value |
| `PoolKind.cs` | enum: Mana, Kinetic, Heat, Catalyst, Solvent, Precipitate |
| `ResourceChangeCause.cs` | enum: why a pool changed (Cost, Gain, Decay, Item, Attunement, Refill, Cheat) |
| `MagicRules.cs` | magic numbers (`RulesConfig.Magic`): kinetic/Heat/component maxima and gains |
| `SpellSchool.cs` | enum of the eight schools |
| `SpellDefinition.cs` | a spell: school, cost, effects, area and flags; `WithDiceSteps` (the caster's level, Rulebook §3.4) |
| `SpellDelivery.cs` | melee or ranged delivery from range and area (Rulebook §4.6) |
| `SpellEffect.cs` | abstract base of every effect; `virtual WithDiceSteps(steps, sidesPerStep)`, overridden by every effect with dice |
| `ReactionEffect.cs` | abstract base of reaction-spell effects; type picks the trigger (`Battle/Reactions`) |
| `DamageEffect.cs` | dice + Might damage; boosted dice vs a condition; object multiplier; ignoring Resistance |
| `HealingEffect.cs` | heals roll + Might |
| `ApplyConditionEffect.cs` | gives a catalog condition |
| `RemoveConditionEffect.cs` | ends a condition on Hit (optionally Graze) |
| `RemoveBeneficialEffect.cs` | Alkahest: ends every beneficial condition on a Hit |
| `ZoneEffect.cs` | gravity or weather zone on the area for N rounds |
| `ICellChoice.cs` | effect that lets the caster pick cells (`MaxCells`) |
| `CellChoices.cs` | which cells a cast may pick (validator + UI) |
| `SpellOption.cs` | `SpellOption(Id, Label)` — a named choice at the target |
| `SpellOptions.cs` | the options a spell offers at a target |
| `SpellExecutor.cs` | casts a spell: pay, roll, resolve effects, yield reactions |
