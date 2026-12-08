# src/Crpg.Core/Battle

**Purpose:** Battle state, initiative, the public `BattleEngine` API, and command execution.
**Depends on:** `Crpg.Core.Dice`, `Crpg.Core.Grid`, `Crpg.Core.Units`, `Crpg.Core.Abilities`, `Crpg.Core.Magic`, `Crpg.Core.Saving`; subfolders `Commands/`, `Events/`, `Validation/`.
**Used by:** `Crpg.Core.AI`, `game/Battle`, `game/Presentation/Events`
**Rules:** No Godot types. State changes only through `BattleEngine.Execute`; it is synchronous and instant. Invalid commands change nothing.

## Files

| File | What |
|---|---|
| `AbilityPreview.cs` | Numbers for the targeting UI (Rulebook §2.2, PROJECT_SPEC §5), computed by the same validator as execution. |
| `AreaPreview.cs` | What an area spell (Rulebook §4.7) would reach if cast now (PROJECT_SPEC §5): each unit it would resolve, with the… |
| `BattleEngine.cs` | The Core public API (PROJECT_SPEC §3.3): queries are pure; commands are the only way to change state, are validated… |
| `BattleMode.cs` | How an encounter plays (PROJECT_SPEC §4.7). |
| `BattlePhase.cs` | Lifecycle of a battle. |
| `BattleSetup.cs` | Everything needed to create a battle. |
| `BattleState.cs` | Mutable battle state; the only holder of game facts. |
| `Cheats.cs` | Debug cheats (`CheatCommand`, PROJECT_SPEC §4.12): outside the rules, for testing. |
| `CommandExecutor.cs` | Applies already-validated commands to `BattleState` and records the events. |
| `CommandResult.cs` | Outcome of `BattleEngine.Execute`: accepted with ordered events, or rejected with a reason and no change. |
| `Drop.cs` | One stack a defeated unit dropped (Rulebook §8.6): it lies on `Cell` until a hero collects it after the fight. |
| `ExplorationSteps.cs` | Rule steps of exploration (PROJECT_SPEC §4.7, Rulebook §18) on the state; the executor records the events. |
| `IReadOnlyBattleState.cs` | Read-only view of a battle for UI and AI (PROJECT_SPEC §3.3). |
| `OpportunityAttacks.cs` | Opportunity attacks (Rulebook §6.2): a hostile unit with its reaction and a melee attack strikes a unit that walks… |
| `OpportunityThreat.cs` | An opportunity attack a move provokes (Rulebook §6.2): `Reactor` strikes with `Ability` as the mover leaves `From`,… |
| `PendingReaction.cs` | A reaction the battle is waiting on (Rulebook §6.1): `Reactor` may use `Ability` now. |
| `ReactionGroup.cs` | Every reaction offered at one moment that waits for the player (Rulebook §6.1): one shot about to fly, one cell… |
| `ReactionPolicy.cs` | Delegate that answers reactions without pausing: react, decline or ask (null). |
| `ReactionTrigger.cs` | What a pending reaction answers (Rulebook §6.1). |
| `Reactions.cs` | The to-hit result of an attack after its reactions, and the dice they add to its damage. |
| `RollEvents.cs` | Rolls that also record a `DiceRolled` event (same dice order as the plain rolls). |
| `SetupValidator.cs` | Rejects malformed battle setups with exceptions (programmer/content errors, PROJECT_SPEC §10 "fail loudly"). |
| `SharedRolls.cs` | An area's rolls, made once per cast (Rulebook §4.7): its attack d20 (`AttackDie`), checked against each unit's Defense… |
| `StateOps.cs` | Small state changes shared by weapon attacks and spells, each recording its event. |
| `TargetingArea.cs` | Highlight data for ability targeting (PROJECT_SPEC §5), computed with the same rules as execution. |
| `TerrainEffects.cs` | How ground states and area effects act on units and on each other (Rulebook §4.9, §5.4, §18): soaking and burning… |
| `TurnOrder.cs` | Initiative rolling and ordering (Rulebook §5). |
| `UnitPlacement.cs` | One unit entering a battle: its id, content, side, starting cell, facing (Rulebook §18), patrol radius (Rulebook… |
