# src/Crpg.Core/Battle/Commands

**Purpose:** Commands — the only way to request a state change (spec §6.3).
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Items`
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Battle`, `game/Input`
**Rules:** Immutable records; no logic. Players and AI produce the same commands.

## Files

### `ICommand.cs` — interface `ICommand`
- `UnitId Unit` — the acting unit.

### `MoveCommand.cs` — `sealed record MoveCommand(UnitId Unit, GridPos Destination) : ICommand`
Walk the cheapest path; spends its cost from the movement pool. Leaving a hostile unit's melee reach may provoke an
opportunity attack on the way (spec §3.9).

### `UseAbilityCommand.cs` — `sealed record UseAbilityCommand(UnitId Unit, AbilityId Ability, GridPos Target, GridPos? SecondTarget = null) : ICommand`
`SecondTarget`: the second unit's cell for a two-target spell (Arc, Lodestone; MAGIC_SPEC §7.27); null otherwise.
Use an ability on a cell; spends one Action (or one bonus action for `AbilityCost.BonusAction`).

### `EquipItemCommand.cs` — `sealed record EquipItemCommand(UnitId Unit, string ItemId, EquipmentSlot? Slot = null) : ICommand`
Equip a bag item in `Slot` (null = the first free slot it fits, else its first slot); what was there goes to the bag.
Pays `RulesConfig.EquipBonusActionCost` (the bonus action) / `EquipActionCost` / `EquipMoveCost` (spec §3.12).

### `UnequipItemCommand.cs` — `sealed record UnequipItemCommand(UnitId Unit, EquipmentSlot Slot) : ICommand`
Put the item in `Slot` back in the bag; same cost.

### `UseItemCommand.cs` — `sealed record UseItemCommand(UnitId Unit, string ItemId) : ICommand`
Use one consumable from the bag on the user (spec §3.12); pays the item's `ItemUseCost` (the bonus action for every
crystal and potion).

### `EndTurnCommand.cs` — `sealed record EndTurnCommand(UnitId Unit) : ICommand`

### `ReactCommand.cs` — `sealed record ReactCommand(UnitId Unit, bool Use) : ICommand`
Answers the pending reactions (spec §3.9). `IReadOnlyList<PendingReaction>? Taken` (init): the whole group's answer —
the offers taken (`ReactionGroup.IsValidChoice`, else `InvalidReactionChoice`), the rest declined; `static Choose(answerer,
taken)` builds it. Without `Taken`: `Use` takes `Unit`'s first offer, false declines; the group's other offers are
declined. `Unit` is a reactor of the group (else `NotYourReaction`), not the active unit; the stopped command continues.

### `WorldTickCommand.cs` — `WorldTickCommand(UnitId Unit, GridPos? Destination = null)`
One real-time tick of the world outside combat (PROJECT_SPEC §3.15.2, §1.6), sent by the game on a clock, from a living
party member. Exploring: the party led by `Unit` takes one step toward `Destination` (null = stands; followers close
up), then the patrols act, then the detection check. During a combat: only the patrols outside it act (a destination
fails with `InCombat`).

## Notes
Validation rules per command: `Battle/Validation/README.md`.
