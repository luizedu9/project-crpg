# src/Crpg.Core/Battle/Commands

**Purpose:** Commands — the only way to request a state change (PROJECT_SPEC §3.3).
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Items`
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Battle`, `game/Input`
**Rules:** Immutable records; no logic. Players and AI produce the same commands.

## Files

### `ICommand.cs` — interface `ICommand`
- `UnitId Unit` — the acting unit.

### `MoveCommand.cs` — `sealed record MoveCommand(UnitId Unit, GridPos Destination) : ICommand`
Walk the cheapest path; spends its cost from the movement pool. Leaving a hostile unit's melee reach may provoke an
opportunity attack on the way (Rulebook §6.2).

### `UseAbilityCommand.cs` — `sealed record UseAbilityCommand(UnitId Unit, AbilityId Ability, GridPos Target, GridPos? SecondTarget = null, IReadOnlyList<GridPos>? Chosen = null, string? Option = null) : ICommand`
`SecondTarget`: the second unit's cell for a two-target spell (Conduit Line; Rulebook §14); null otherwise.
`Chosen`: cells the caster picks inside the area (Flashpoint's wet cells to boil, Rulebook §12); null or empty = none.
`Option`: the named choice the spell offers at its target (`Magic/SpellOptions`: Transmute's conversion, Exchange's
condition; Rulebook §17); null = the first.
Use an ability on a cell; pays `Unit.TokenCost` (the ability's own `Tokens`) and ends the Stride under way.

### `EquipItemCommand.cs` — `sealed record EquipItemCommand(UnitId Unit, string ItemId, EquipmentSlot? Slot = null, PoolKind? Component = null) : ICommand`
`Component` — the component gear with `ComponentMax` raises (Alembic Bracers; null = the last choice; not a component →
`InvalidTarget`).
Equip a bag item in `Slot` (null = the first free slot it fits, else its first slot); what was there goes to the bag.
Pays `RulesConfig.EquipTokenCost` (1) in combat and ends the Stride under way (Rulebook §8.1); free while exploring.

### `UnequipItemCommand.cs` — `sealed record UnequipItemCommand(UnitId Unit, EquipmentSlot Slot) : ICommand`
Put the item in `Slot` back in the bag; same cost.

### `UseItemCommand.cs` — `sealed record UseItemCommand(UnitId Unit, string ItemId, UnitId? Target = null) : ICommand`
Use one consumable from the bag on the user (Rulebook §8.4) — a Rousing Draught instead on `Target`, an Unconscious
party member, only while exploring (`InCombat` otherwise; `InvalidTarget` without a proper target, or with a target for
any other item); pays the item's `ItemUseCost` tokens in combat (1 for
every shard and salve); free for a party member while exploring.

### `CollectDropCommand.cs` — `sealed record CollectDropCommand(UnitId Unit, int Drop) : ICommand`
A living hero takes the drop `Drop` (its `Drop.Id`) into its bag (Rulebook §8.6): only while exploring, from anywhere,
free. Also: `UseItemCommand` is free while exploring (Rulebook §8.1).

### `BuyItemCommand.cs` — `sealed record BuyItemCommand(UnitId Unit, UnitId Vendor, string ItemId) : ICommand`
A living hero buys one item from a vendor (Rulebook §8.7): pays the price from its own gold, gets the item in its bag,
the vendor's stock drops by one. Only while exploring, from anywhere.

### `GiveItemCommand.cs` — `sealed record GiveItemCommand(UnitId Unit, UnitId Recipient, string ItemId, int Quantity = 1) : ICommand`
A living hero hands that many of a bag item to another living hero (Rulebook §8.1): only while exploring, from
anywhere, free. Equipped items must be put away first.

### `GiveGoldCommand.cs` — `sealed record GiveGoldCommand(UnitId Unit, UnitId Recipient, int Amount) : ICommand`
A living hero hands gold to another living hero (Rulebook §8.1, §8.7): only while exploring, free.

### `EndTurnCommand.cs` — `sealed record EndTurnCommand(UnitId Unit) : ICommand`

### `ReactCommand.cs` — `sealed record ReactCommand(UnitId Unit, bool Use) : ICommand`
Answers the pending reactions (Rulebook §6.1). `IReadOnlyList<PendingReaction>? Taken` (init): the whole group's answer —
the offers taken (`ReactionGroup.IsValidChoice`, else `InvalidReactionChoice`), the rest declined; `static Choose(answerer,
taken)` builds it. Without `Taken`: `Use` takes `Unit`'s first offer, false declines; the group's other offers are
declined. `Unit` is a reactor of the group (else `NotYourReaction`), not the active unit; the stopped command continues.

### `WorldTickCommand.cs` — `WorldTickCommand(UnitId Unit, GridPos? Destination = null, PartyFormation Formation = Line, IReadOnlyList<SoloWalk>? Solo = null)`
One real-time tick of the world outside combat (PROJECT_SPEC §4.7, Rulebook §18), sent by the game on a clock, from a living
party member. Linked (`Solo` null): the heroes outside combat led by `Unit` take one step toward `Destination` (null =
stands; followers close up) in `Formation` (`Exploration/PartyFormation`). Unlinked (`Solo` given, no `Destination`):
each listed hero takes one step toward its own destination, the others stand. Then the patrols act, then the
detection check. A destination for a hero in the combat fails with `InCombat`.

### `SoloWalk.cs` — `sealed record SoloWalk(UnitId Unit, GridPos Destination)`
One hero walking on its own in an unlinked `WorldTickCommand` (Rulebook §18).

### `SneakCommand.cs` — `sealed record SneakCommand(UnitId Unit, bool Sneaking) : ICommand`
A hero outside combat enters or leaves stealth (Rulebook §18): exploration encounters only, a living hero not
fighting; free. `SneakChanged` when it changes, nothing when it already is so.

### `CheatCommand.cs` — `sealed record CheatCommand(UnitId Unit, CheatKind Kind, int? Amount = null, PoolKind? Pool = null, GridPos? Cell = null, ItemStack? Item = null, string? ConditionId = null) : ICommand`
A debug cheat on `Unit` (PROJECT_SPEC §4.12), outside the rules: free, at any moment of a running battle while no
reaction waits. `Amount` null = the kind's default. Validated and applied by `Battle/Cheats`.

### `CheatKind.cs` — `enum CheatKind`
`Level` (hero; up or down), `Xp` (hero), `Heal` (null = full; gets a Downed / Unconscious hero up), `Damage` (plain),
`Kill` (standing → 0 HP; Downed → Unconscious), `KillEnemies` (every living enemy), `Pool` (null = max), `FillPools`,
`Tokens` (the acting unit; null = the turn's count), `Reaction`, `Gold` (adds; never below 0), `Item`, `Condition`,
`Cleanse`, `Teleport` (a free walkable cell), `Restore` (full HP, pools, tokens on its turn, reaction, no conditions).

## Notes
Validation rules per command: `Battle/Validation/README.md`.
