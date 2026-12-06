# game/Battle

**Purpose:** Owns the `BattleEngine`, runs the turn flow, routes player and AI commands, feeds events to the presenter.
**Depends on:** `Crpg.Core`, `game/Data`, `game/Presentation/Board`, `game/Presentation/Events`, Godot
**Used by:** `Battle.tscn`, opened from the main menu (`game/Menu/`)
**Rules:** Godot 4 API only. No timing here (no timers/tweens); pauses go through `EventPlayer`. One `async Task` loop; no `async void`.

## Files

### `BattleController.cs` — `partial class BattleController : Node`
- `[Export] BoardView Board`, `[Export] BattleInput PlayerInput`, `[Export] Hud Hud`, `[Export] BattleSettings Settings`
- `TurnFlowState FlowState`
- `_Ready()` starts the guarded loop: load the settings' encounter map → `ContentMapper` (grid map + placements +
  starting water and oil) →
  engine (seeded; reactions answered by `ReactionToggles.Wrap(ReactionBrain.Policy(…))`: AI units react, switched-off
  player reactions are declined, the rest are asked) → spawn views with their visuals →
  `Start()`; then repeat present events (HUD fed through `EventPlayer.EventStarting`) → refresh unit panel → if a
  reaction group is pending (player units may react, Rulebook §6.1): `Hud.AskReactionsAsync` → `ReactCommand.Choose` → present the rest;
  otherwise decide → command
  (player: `PlayerTurnController`; AI: pause + `BrainSelector.For(unit)`) → execute. On `Ended` shows the end screen;
  its Restart reloads the scene. `Hud.MainMenuRequested` (HUD Menu button, end screen) changes to the main menu. Errors are logged with `GD.PushError`.
- The campaign (Rulebook §18, `Campaign.Active`): the map is `Campaign.EncounterPath`; a map visited before resumes its
  kept engine and reaction switches (`Campaign.Visited`; no `Start()`), a new one is built with `BattleSetup.Campaign`
  and started; then, when the party is travelling, `BattleEngine.Arrive` on the entry named `Campaign.Entry`. Views are
  spawned from the state after that. After each presentation: open exits glow (`BoardView.Exits`; one with
  `OpensWhenCleared` only once no enemy lives), and exploring with a living hero on an open exit cell →
  `Campaign.Travel` (every hero, living or fallen) and the scene reloads on the target map; a cleared map with
  `CompletesCampaign` shows "Campaign complete" once (`Hud.Notice`). Restart starts the campaign over; Main menu ends
  it. `_ExitTree` stops both loops so a kept engine is never touched by a left scene.
- Saving (PROJECT_SPEC §4.11, campaign only): a map with a loaded state (`Campaign.SavedState`) is built with
  `BattleEngine.Restore` (items: the map's own, else `Data/ItemCatalog`) and not started; a combat loaded mid-turn
  opens with `BattleStarted`, `RoundStarted` and `TurnStarted` for the HUD. `Hud.EnableSaving(SaveSlots.Rows, …)`
  gives the Save / Load buttons; F5 quicksaves, F9 quickloads (`_UnhandledInput`).
- Cheats (PROJECT_SPEC §4.12, every encounter): F2 toggles `Hud.Cheats`, fixing its `CheatContext` — the unit under the
  mouse (not a hidden ambusher), the acting hero on a hero's turn or the exploring leader, the hovered cell. A line goes
  through `CheatParser`; a cheat `Validate`s (else its reason, `TooltipText.ForReason`) and is sent as the hero's
  command (`PlayerTurnController.Submit`) or the world's next one (`ExplorationController.Submit`); `clear` empties it. Saving needs exploring or a hero's
  turn and no reaction waiting (else a notice says why); loading reloads the scene.
- Signs (`EncounterResource.Signs`) and exit labels go to `ExplorationController.Signs` / `ExitLabel`. Ambushers
  (`Unit.IsHidden`) get no vision cone.

### `PlayerTurnController.cs` — class `PlayerTurnController`
Routes player intents during a player unit's turn (PROJECT_SPEC §5). `Func<bool> BoardTaken` — while true, board clicks,
hover and Esc are left to another controller (a hero outside the fight is walked) and no move tint is drawn;
`void Redraw()` — redraws the turn's move highlights when the board comes back.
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
  command that `BattleEngine.Validate` accepts. `bool Submit(ICommand)` — completes it with a cheat (PROJECT_SPEC §4.12);
  false when none is requested or it isn't valid.
- Targeting an area spell: hovering a cell tints the cells it would hit (`GetAreaCells` → `HighlightLayer.ShowArea`) and
  the tooltip lists who is reached, one line each with Hit and Graze chances (`PreviewArea` → `TooltipText.ForArea`),
  the damage, the conditions a Hit gives and the Heat you could gain, or why the cell can't be targeted. A cell spell
  without an area (Quicklime, Ball Lightning, Wind) hovered on an empty in-range cell tints the cell with its name and
  cost, or why not (`TooltipText.ForCell`). Flashpoint and Wind (Rulebook §12, §13; Wind's tooltip: `TooltipText.ForCloudPicking`): when there are cells to pick (`GetMaxChosenCells`), the first click fixes the target and the
  pickable cells are outlined (`GetChoosableCells`: the area's wet cells, or the clouds); clicking one picks or unpicks it (`ShowPicked`, `TooltipText.ForPicking`),
  the cast goes out with the target clicked again or once the last allowed cell is picked; Escape returns to the target.
  Swing and Launch (Rulebook §10) are two-step too (`SpellMoves.PicksDestination`): the unit, then
  its destination — Swing's arc or Launch's line tinted (`SpellMoves.Path`), the tooltip the odds and cost; the second
  click casts. Juggernaut's hover on a valid cell tints its charge line and names the enemies it passes
  (`SpellMoves.ChargePath`, `Passed`). Waves spells with a Charged cost (Rulebook §15; an area spell's own area counts) pick the paying unit the same way when two or
  more Charged units could pay (`GetChoosableCells`: their cells; `TooltipText.ForChargePicking`); unpicked, the
  suggested one pays. Equipping Alembic Bracers first asks which component they
  raise (`AidMenu.ComponentOptions`, also in `ExplorationController`). Transmutation (Rulebook §17): a spell with options
  (`SpellOptions.Offers`: Transmute, Transpose, Exchange) asks which one in the `AidMenu` when the target offers more
  than one (`GetSpellOptions`), then picks its cells like the others with that option (`GetChoosableCells(…, option)`:
  Transpose's destinations, Fixation's states, Exchange's receivers, Solidify's further cells, Permute's allies); a
  target still waiting for its cells (`NothingChosen`) starts the pick.
- Move mode: reachable tint (`GetReachable`), hover shows path + `cost / remaining`; cells where leaving provokes an
  opportunity attack (`PreviewMove`) get a red ring and the tooltip adds `Provokes an opportunity attack from Ash-Kin Marauder`;
  click moves. The ground and area effects of the hovered cell (`TooltipText.ForTerrain`) follow the move or unit
  tooltip, or show alone on an empty cell outside targeting.
- Ability buttons are disabled when the unit can't pay their tokens (`Unit.TokenCost`). The move tooltip says how many Stride tokens a path takes (`StrideSteps.Walk`).
  Reaction spells are not in the Kinetic group: the reactions button (left of the bag) opens a panel with the opportunity attack
  (`GetOpportunityAttack`) and the reaction spells as toggles; clicking one switches it in `ReactionToggles` and
  redraws the bar.
- Targeting: `GetTargetingArea` tints/outlines, hover on a unit shows `PreviewAbility` (Hit and Graze %, damage, the
  conditions a Hit gives, the cost with its tokens — `TooltipText.ForAttack(..., ability)` — or the reason), click uses.
- Two-target spells (Conduit Line): the first click on a valid unit stores it (`GetSecondTargetingArea` outlines the
  second targets; Conduit Line tints its line to the hovered unit); the second click casts; right click / Esc goes back to the
  first pick. Arc Discharge: hovering a unit tints the units it would jump to (`PreviewChain`) and lists them.
- Clicking an ability or spell button toggles targeting (no number keys); the bar is grouped Weapon | Kinetic | Thermal |
  Electric | Atmosphere | Gravity | Waves | Chemistry | Transmutation and disabled buttons say why on hover (a Silenced caster's
  spells: "Silenced: no spells"; a sound spell stays usable while Blind); right click / Esc cancels; Space / End Turn ends the turn.
- Clicking a Downed ally (not while targeting) opens `Hud.Aid` with Stabilize and Administer (Rulebook §3.3); a disabled
  entry says why; choosing one sends the `UseAbilityCommand`.

### `CheatParser.cs` — static class `CheatParser`, `sealed record CheatContext(UnitId? Target, UnitId? Self, GridPos? Cell)`, `sealed record CheatLine(CheatCommand? Command, string? Reply)` (PROJECT_SPEC §4.12)
A line typed in the cheat console → a `CheatCommand`, or text to print. `IReadOnlyList<(string Usage, string Does)> Help`
(the `help` list); `CheatLine Parse(line, context, state, findItem, items)` — words case-insensitive, a missing number
takes the default: `level`, `xp`, `hp` / `heal`, `damage`, `kill`, `killall`, `mana` / `kinetic` / `heat` / `catalyst` /
`solvent` / `precipitate`, `magic`, `tokens`, `reaction`, `gold`, `item <id> [qty]`, `items [text]`, `cond <id>`, `conds`,
`cleanse`, `tp`, `full`. Unit cheats go to `Target` (else `Self`); `tp`, `tokens` and `killall` to `Self`.

### `ReactionToggles.cs` — class `ReactionToggles`
Reactions the player switched off, per unit (a UI preference; Core never sees it). Keys: `OpportunityAttackKey`
(`opportunity_attack`) or the spell id.
- `static string KeyFor(PendingReaction)`, `bool IsOff(UnitId, string key)`, `void Toggle(UnitId, string key)`
- `IReadOnlyList<string[]> Off` (unit id, key; saved with the map), `static ReactionToggles From(off)`.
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
  `[Export] double AiThinkSeconds`, `[Export] double WorldTickSeconds` (0.25; the world clock outside combat), `[Export] bool ShowCombatRange` (debug,
  off by default; when on: after each presentation `BattleController` draws the running fight's `CombatRange.Cells` on `BoardView.CombatRange`),
  `[Export] bool PlayersAreAi`.
- Which encounter runs when none was picked: `Encounter` in `content/settings/battle_settings.tres` (`sandbox`; the
  other is `training_ground`).

### `RunOverrides.cs` — `sealed record RunOverrides(string? EncounterPath, bool? PlayersAreAi, int? Seed, bool Campaign = false)`
Per-run overrides of `BattleSettings` from the command line after `--`: `--encounter=res://…tres`, `--players-ai`,
`--seed=N`, `--campaign` (starts the campaign, at `--encounter`'s map when given; read by the main menu). Headless checks use them instead of editing `battle_settings.tres`, e.g.
`godot --headless --path . --quit-after 30000 -- --encounter=res://content/encounters/sandbox.tres --players-ai`.
- `static RunOverrides Parse(IEnumerable<string> args)` (unknown arguments ignored), `static FromCommandLine()`.
- `EncounterResource Encounter(BattleSettings settings)` — the menu's pick (`BattleLaunch`), else the override (loaded,
  throws if missing), else the setting's.

### `Campaign.cs` — `static class Campaign` (Rulebook §18), `sealed record CampaignMap(BattleEngine Engine, ReactionToggles Toggles)`
The running campaign, kept across the battle scene's reloads; saved and loaded through `CampaignSave` (PROJECT_SPEC §4.11).
- `const string StartPath` (`res://content/campaign/forest_road.tres`); `IReadOnlyList<string> Parts` (the three maps in
  order; the menu's Part 1–3); `bool Active`, `string StartedAt` (the part the campaign began at; Restart begins there
  again), `string EncounterPath` (the map to load), `string? Entry` (the entry to arrive on; null = the map's own hero spawns), `IReadOnlyList<Unit>? Party` (the
  heroes travelling, as they were), `bool Completed` (the boss's lair cleared; told once).
- `Begin(startPath)` — a new campaign (forgets every map); `End()` — back to the menu; `CampaignMap? Visited(path)`,
  `Remember(path, map)` — each visited map's engine as it was left (the fallen stay down; drops, ground, stock stay);
  `Travel(party, target, entry)`.
- `CampaignSave Save(mapName)` — every map: the kept engines captured (throws while one waits on a reaction), the
  loaded maps not shown yet as they were saved. `Load(save)` — replaces the campaign (its current map loads next,
  without an arrival); `SavedMap? SavedState(path)` — a loaded map not rebuilt yet (`Remember` drops it).

### `CampaignSave.cs` — `sealed record CampaignSave(int Version, string SavedAt, string MapName, string StartedAt, string EncounterPath, bool Completed, IReadOnlyList<SavedMap> Maps)`, `sealed record SavedMap(string Path, BattleSnapshot State, IReadOnlyList<string[]> ReactionsOff)`
A saved campaign (PROJECT_SPEC §4.11); `const int CurrentVersion` (1). JSON through `Core/Saving/SnapshotJson`.

### `SaveSlots.cs` — static class `SaveSlots` (PROJECT_SPEC §4.11)
`const string Quick`, `IReadOnlyList<string> Manual` (`slot1`–`slot3`), `All`; files `user://saves/<slot>.json`.
- `Title(slot)` (Quicksave, Slot 1…), `Exists(slot)`, `Write(slot, save)`, `CampaignSave? Read(slot)` (null = empty;
  throws `InvalidDataException` for a damaged file or another version), `Describe(slot)` ("map — time", "Empty",
  "Damaged save"), `IReadOnlyList<SlotRow> Rows(bool saving)` (the window's rows: saving the manual slots, loading the
  quicksave too, empty ones disabled), `string? LoadCampaign(slot)` (`Campaign.Load`; returns why it failed, or null).

### `BattleLaunch.cs` — `static class BattleLaunch`
Hands the main menu's encounter choice to the battle scene (kept across Restart's reload).
- `const string BattleScenePath`, `const string MenuScenePath`; `static string? EncounterPath` — the chosen
  encounter, null = none.

### `ExplorationController.cs` — class `ExplorationController` (PROJECT_SPEC §4.7)
Routes player intents outside combat; the action bar stays hidden.
- `ExplorationController(BattleEngine engine, BattleInput input, BoardView board, Hud hud, ItemSprites itemSprites,
  Func<double, Task> pause, double tickSeconds)` — subscribes once; intents are ignored unless it owns the board.
- `bool OwnsBoard` — exploring, or a hero outside a running combat is selected (Rulebook §18);
  `event Action BoardReleased` — the board went back to the combat.
- Stealth is per hero (Rulebook §18, `Unit.IsSneaking`): C queues `SneakCommand`s — exploring and linked, the whole
  party takes the selected hero's new state; unlinked, or a hero outside a combat holding the board, only that hero
  (in a combat the clock sends it). A walking linked party with anyone sneaking sends every other tick without a
  destination (as `PartyFormation.Line`, so two abreast forms only once the walk ends); an unlinked sneaking hero skips every other tick of its walk (half speed; the patrols still tick).
- `bool Linked` (starts true, every map) and `PartyFormation Formation` (starts `Line`) — the party panel's chain and
  formation buttons (`PartyPanel.ChainToggled` / `FormationToggled`), exploring only; the formation only while
  linked. Unlinking stops the walk; linking stops every walk and the others walk back into formation behind the
  selected hero (logged both ways).
- `UnitId Leader` — exploring: the chosen party member while it lives, else the first living one; in a combat: the
  selected outside hero (else the first outside hero, else any hero).
- `Task<ICommand> RequestCommandAsync()` — the world clock while exploring (Rulebook §18): an equip / unequip
  picked in the inventory at once, otherwise — a tick after the last one — linked: `WorldTickCommand(Leader, destination,
  Formation)`; unlinked: `WorldTickCommand(Leader, Solo: …)` with each hero that was sent somewhere (destinations
  dropped when reached or no longer reachable). Unlinked, a click sends only the selected hero; the others keep
  walking where they were sent. The first call frames the leader gold in the party panel and (on arriving on the map only, not after a fight) centers the camera on the leader once. A click sets the destination at any time (the party walks one
  step per tick); Esc closes the inventory, else stops; hover on a unit shows its name (right click: its sheet), on a reachable cell the path
  (`GetExploreReachable`) and "Walk N cells", else why it can't be reached; Tab / a portrait click changes the leader
  (and stops); I opens the leader's inventory (equip / unequip and consumables free, reopened afterwards). Loot
  (Rulebook §8.6): entering exploration with drops on the field (after a fight) opens `Hud.Loot`; L toggles it; Take /
  Take all queue `CollectDropCommand`s for the picked hero (sent one per request, before any tick) and the window
  reopens while drops remain. Vendors (Rulebook §8.7): a click on one walks the leader to the cell in front of it (its
  facing; else the cheapest free cell beside it) and opens `Hud.Shop` on arrival (at once when already beside it; a
  click elsewhere or a stop drops the talk); Buy queues a `BuyItemCommand`. Signs (Rulebook §18, `Signs`: cell → title
  and text): hover says "click to read"; a click walks the leader beside it and shows the text in `Hud.Notice` on
  arrival. Hover on an open exit's cell (`ExitLabel`) adds its label above the walk; hover on an ambusher lying hidden
  shows nothing. T toggles `Hud.Trade` (Rulebook §8.1):
  Give / Give gold queue `GiveItemCommand` / `GiveGoldCommand`. The shop and trade windows stay open and redraw once
  the command is presented. Esc closes the inventory, else the loot, shop or trade window, else stops.
- `bool Submit(ICommand)` — queues a cheat (PROJECT_SPEC §4.12) for the next request while exploring (or the next combat
  tick while it owns the board); false otherwise.
- `ICommand CombatTick()` — the combat-time clock's command: a queued `SneakCommand` first; else a solo tick — each
  outside hero sent somewhere walks alone (a hero keeps walking after the board goes back to the combat), the others
  stand; frames the selected outside hero gold in the party panel and drops a selection that joined or fell. In a combat a
  party-panel click on an outside hero (status "Exploring") selects it (the board is its: clicks walk it; the camera centers on it once), on a fighter
  deselects; Tab cycles the outside heroes; Esc stops it, then deselects.
- `void Deactivate()` — a combat started: clears its highlights, disables the party buttons and hands hover back to
  `PlayerTurnController`.

## Notes
- Exploration encounters (`EncounterResource.Exploration`, e.g. `ruined_village`): while exploring, `BattleController`
  asks `ExplorationController` for each world tick (players-AI runs: `ExplorationBrain.ChooseNext` every
  `WorldTickSeconds`) and after every presentation draws the vision cones of the enemies outside combat
  (`BoardView.Vision`) — only while a hero outside combat sneaks (`Unit.IsSneaking`); sneaking heroes outside combat
  crouch (`IUnitVisual.SetCrouched`; they stand once a fight they joined has been presented); as a `CombatStarted`
  starts playing, cones that were shown are redrawn from the spotting's state with the spotter's cone kept until the
  presentation ends, so the "!" shows over a cone that reaches the hero; the camera stops following the leader once a combat turn is requested. During combats a second
  loop, `RunWorldClockAsync`, sends `ExplorationController.CombatTick()` (players-AI: `ExplorationBrain.ChooseNext`)
  every `WorldTickSeconds` (skipped while a reaction waits; a failing tick is logged and the clock goes on) and plays it
  on a second default `EventPlayer` beside the
  combat (a joining hero's initiative dice show there). `PlayerTurnController.BoardTaken` is
  `ExplorationController.OwnsBoard`; `BoardReleased` calls `PlayerTurnController.Redraw`.
- A click on any portrait (party panel or turn order) glides the camera to that unit once (`BoardCamera.CenterOn`; the
  exploration controller does it too for a new leader, Tab and a new map). Clicking to walk never moves the camera.
- `Battle.tscn` is the main scene: `Board` (BoardView with `Highlights`, `Units`, `Feedback`, `Camera`; the map is
  loaded at runtime), `Input`, `Hud` and `Controller`.
- Settings live in `content/settings/battle_settings.tres` (default encounter `sandbox`).
- `PlayersAreAi = true` in the settings turns the battle into AI vs AI (demo / soak runs).
- Commands reaching `Execute` are always pre-validated; a rejection there throws (it is a bug, not a player error).
