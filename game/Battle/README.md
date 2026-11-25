# game/Battle

**Purpose:** Owns the `BattleEngine`, runs the turn flow, routes player and AI commands, feeds events to the presenter.
**Depends on:** `Crpg.Core`, `game/Data`, `game/Presentation/Board`, `game/Presentation/Events`, Godot
**Used by:** main scene `Battle.tscn`
**Rules:** Godot 4 API only. No timing here (no timers/tweens); pauses go through `EventPlayer`. One `async Task` loop; no `async void`.

## Files

### `BattleController.cs` — `partial class BattleController : Node`
- `[Export] BoardView Board`, `[Export] BattleInput PlayerInput`, `[Export] Hud Hud`, `[Export] BattleSettings Settings`
- `TurnFlowState FlowState`
- `_Ready()` starts the guarded loop: load the settings' encounter map → `ContentMapper` (grid map + placements) →
  engine (seeded; reactions answered by `ReactionToggles.Wrap(ReactionBrain.Policy(…))`: AI units react, switched-off
  player reactions are declined, the rest are asked) → spawn views with their visuals →
  `Start()`; then repeat present events (HUD fed through `EventPlayer.EventStarting`) → refresh unit panel → if a
  reaction group is pending (player units may react, spec §3.9): `Hud.AskReactionsAsync` → `ReactCommand.Choose` → present the rest;
  otherwise decide → command
  (player: `PlayerTurnController`; AI: pause + `BrainSelector.For(unit)`) → execute. On `Ended` shows the end screen;
  its Restart reloads the scene. Errors are logged with `GD.PushError`.

### `PlayerTurnController.cs` — class `PlayerTurnController`
Routes player intents during a player unit's turn (spec §4).
- `PlayerTurnController(BattleEngine engine, BattleInput input, HighlightLayer highlights, Hud hud, ItemSprites itemSprites,
  IReadOnlyDictionary<string, Texture2D?> abilityIcons, ReactionToggles toggles)` — action bar icons: each ability's `Icon` (weapon abilities by
  weapon + ability id; without one, the weapon's sprite); the status shows the right-hand weapon's sprite.
  — subscribes once; intents are ignored while no command is requested (i.e. while presenting and on AI turns).
- I toggles the inventory (only while a command is requested; leaves targeting); clicking a bag item issues
  `EquipItemCommand`, double-clicking a consumable `UseItemCommand`, a filled slot `UnequipItemCommand`, and the window reopens for the same unit afterwards; Esc
  closes the inventory before cancelling targeting.
- Abilities that need ammunition show the loaded stack on their button (`1d6+2 · range 2–8 · Arrow ×20`; spells:
  `2 kin + 1 mana · Scraps ×10`) and are disabled with "No ammunition" when no stack of their type is loaded; their
  target preview adds the ammunition's bonus dice and on-hit effect.
- `InputMode Mode`
- `Task<ICommand> RequestCommandAsync(UnitId unit)` — shows the action bar and default mode; completes with the first
  command that `BattleEngine.Validate` accepts.
- Targeting an area spell: hovering a cell tints the cells it would hit (`GetAreaCells` → `HighlightLayer.ShowArea`) and
  the tooltip lists who is caught with hit chances and your thermal afterwards (`TooltipText.ForArea`), or why the cell
  can't be targeted.
- Move mode: reachable tint (`GetReachable`), hover shows path + `cost / remaining`; cells where leaving provokes an
  opportunity attack (`PreviewMove`) get a red ring and the tooltip adds `Provokes an opportunity attack from Goblin`;
  click moves.
- Ability buttons are disabled when the resource their `AbilityCost` needs (Action or bonus action) is spent.
  Reaction spells are not in the Kinetic group: the reactions button (left of the bag) opens a panel with the opportunity attack
  (`GetOpportunityAttack`) and the reaction spells as toggles; clicking one switches it in `ReactionToggles` and
  redraws the bar.
- Targeting: `GetTargetingArea` tints/outlines, hover on a unit shows `PreviewAbility` (hit %, damage or reason), click uses.
- Two-target spells (Arc, Lodestone): the first click on a valid unit stores it (`GetSecondTargetingArea` outlines the
  second targets; Arc tints its line to the hovered unit); the second click casts; right click / Esc goes back to the
  first pick. Chain Lightning: hovering a unit tints the units it would jump to (`PreviewChain`) and lists them.
- Clicking an ability or spell button toggles targeting (no number keys); the bar is grouped Weapon | Kinetic | Thermal
  and disabled buttons say why on hover; right click / Esc cancels; Space / End Turn ends the turn.

### `ReactionToggles.cs` — class `ReactionToggles`
Reactions the player switched off, per unit (a UI preference; Core never sees it). Keys: `OpportunityAttackKey`
(`opportunity_attack`) or the spell id.
- `static string KeyFor(PendingReaction)`, `bool IsOff(UnitId, string key)`, `void Toggle(UnitId, string key)`
- `ReactionPolicy Wrap(ReactionPolicy inner)` — what `inner` (the AI policy) leaves to the player is declined at once
  when switched off, asked otherwise. `BattleController` builds the engine with it.

### `TurnFlow.cs` — class `TurnFlow`
- `TurnFlowState State`
- `void BeginPresenting()`
- `TurnFlowState Decide(IReadOnlyBattleState battle, bool playersAreAi)` — `Ended`, `Exploring` (out of combat),
  `AwaitingPlayerInput` or `AiThinking`.

### `TurnFlowState.cs` — `enum TurnFlowState`
`Presenting`, `NextDecision`, `AwaitingPlayerInput`, `AiThinking`, `Exploring`, `Ended`.

### `BattleSettings.cs` — `[GlobalClass] partial class BattleSettings : Resource`
- `[Export] EncounterResource Encounter`, `[Export] int Seed` (0 = random; printed at start),
  `[Export] double AiThinkSeconds`, `[Export] bool PlayersAreAi`.
- Which encounter runs: `Encounter` in `content/settings/battle_settings.tres` (`goblin_ambush`, `ruined_village` (exploration), `first_encounter`,
  `training_ground`).

### `RunOverrides.cs` — `sealed record RunOverrides(string? EncounterPath, bool? PlayersAreAi, int? Seed)`
Per-run overrides of `BattleSettings` from the command line after `--`: `--encounter=res://…tres`, `--players-ai`,
`--seed=N`. Headless checks use them instead of editing `battle_settings.tres`, e.g.
`godot --headless --path . --quit-after 30000 -- --encounter=res://content/encounters/goblin_ambush.tres --players-ai`.
- `static RunOverrides Parse(IEnumerable<string> args)` (unknown arguments ignored), `static FromCommandLine()`.
- `EncounterResource Encounter(BattleSettings settings)` — the override (loaded; throws if missing) or the setting's.

### `ExplorationController.cs` — class `ExplorationController` (EXPLORATION_SPEC §1.2)
Routes player intents outside combat; the action bar stays hidden.
- `ExplorationController(BattleEngine engine, BattleInput input, BoardView board, Hud hud, ItemSprites itemSprites)` —
  subscribes once; intents are ignored while no command is requested.
- `UnitId Leader` — the chosen party member while it lives, else the first living one.
- `Task<ICommand> RequestCommandAsync()` — shows the party in the turn-order bar (leader gold), makes the camera follow
  the leader; hover on a unit shows its summary, on a reachable cell the path (`GetExploreReachable`) and "Walk N cells", else why
  it can't be reached (inactive: hover is left to `PlayerTurnController`); a click issues
  `ExploreMoveCommand`; Tab / a portrait click changes the leader; I opens the leader's inventory (equip / unequip free,
  reopened after the command; Esc closes it).

## Notes
- Exploration encounters (`EncounterResource.Exploration`, e.g. `ruined_village`): while exploring, `BattleController`
  asks `ExplorationController` (players-AI runs: `ExplorationBrain.ChooseNext`, stopping when it has nowhere to go) and
  after every presentation draws the vision cones of the enemies outside combat (`BoardView.Vision`); the camera stops
  following the leader once a combat turn is requested.
- `Battle.tscn` is the main scene: `Board` (BoardView with `Highlights`, `Units`, `Feedback`, `Camera`; the map is
  loaded at runtime), `Input`, `Hud` and `Controller`.
- Settings live in `content/settings/battle_settings.tres`; switch encounters there (`first_encounter`, `goblin_ambush`).
- `PlayersAreAi = true` in the settings turns the battle into AI vs AI (demo / soak runs).
- Commands reaching `Execute` are always pre-validated; a rejection there throws (it is a bug, not a player error).
