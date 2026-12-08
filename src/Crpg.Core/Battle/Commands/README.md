# src/Crpg.Core/Battle/Commands

**Purpose:** Commands — the only way to request a state change (PROJECT_SPEC §3.3).
**Depends on:** `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Items`
**Used by:** `Crpg.Core.Battle`, `Crpg.Core.AI`, `game/Battle`, `game/Input`
**Rules:** Immutable records; no logic. Players and AI produce the same commands.

## Files

| File | What |
|---|---|
| `BuyItemCommand.cs` | A living hero buys one `ItemId` from the vendor `Vendor` (Rulebook §8.7): it pays the price from its own gold and… |
| `CheatCommand.cs` | A debug cheat on `Unit` (PROJECT_SPEC §4.12; the game's F2 console): outside the rules, free, at any moment of a… |
| `CheatKind.cs` | What a `CheatCommand` does (debug and testing only, PROJECT_SPEC §4.12). |
| `CollectDropCommand.cs` | A living hero collects the drop `Drop` (its `Drop.Id`) into its bag (Rulebook §8.6): only while exploring — never… |
| `EndTurnCommand.cs` | End the acting unit's turn; the next living unit in initiative order starts (Rulebook §5). |
| `EquipItemCommand.cs` | Equip the bag item `ItemId` in `Slot` (null = the first free slot it fits, else its first slot), paying the equip… |
| `GiveGoldCommand.cs` | A living hero hands `Amount` of its gold to another living hero (Rulebook §8.1): only while exploring, from… |
| `GiveItemCommand.cs` | A living hero hands `Quantity` of a bag item to another living hero (Rulebook §8.1): only while exploring, from… |
| `ICommand.cs` | A request to change battle state; validated, then executed by `BattleEngine` (PROJECT_SPEC §3.3). |
| `MoveCommand.cs` | Walk the cheapest path to `Destination`, spending movement points (Rulebook §4.3). |
| `ReactCommand.cs` | Answers the pending reactions (Rulebook §6.1). |
| `SneakCommand.cs` | A hero outside combat enters (`Sneaking` true) or leaves stealth (Rulebook §18): only in an exploration encounter,… |
| `SoloWalk.cs` | One hero walking on its own (an unlinked party, Rulebook §18): one step per world tick toward `Destination`. |
| `UnequipItemCommand.cs` | Move the item in `Slot` back to the bag, paying the equip cost (Rulebook §8). |
| `UseAbilityCommand.cs` | Use `Ability` on the `Target` cell, spending its cost (PROJECT_SPEC §4.2, Rulebook §2.2). |
| `UseItemCommand.cs` | Use one consumable `ItemId` from the bag (Rulebook §8); pays the item's cost. |
| `WorldTickCommand.cs` | One real-time tick of the world outside combat (PROJECT_SPEC §4.7, Rulebook §18). |
