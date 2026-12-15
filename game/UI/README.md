# game/UI

**Purpose:** Battle HUD: action bar, hover tooltip, combat turn order bar, party panel, unit sheet, combat log, end screen.
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Units`, `Crpg.Core.Magic`, `Crpg.Core.Dice`, `game/Presentation/Events` (`IEventPresenter`), `game/Presentation/Units` (`ConditionBadges` condition kinds), Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Layout with containers/anchors (no absolute positions). UI → controller via signals.
Shows values computed by Core; never computes rules. Event-driven widgets update from events, not Core state.

## Files

| File | What |
|---|---|
| `AbilityIcon.cs` | The icon of one of a unit's abilities, shared by the action bar and the unit sheet: the unarmed… |
| `ActionBar.cs` | Bottom bar (PROJECT_SPEC §5): the active unit's status as icons (weapon in hand, then action, move, mana, kinetic… |
| `AidMenu.cs` | The small menu that opens at the mouse when the player clicks a fallen ally (Rulebook §3.3): Stabilize and… |
| `CheatConsole.cs` | The debug cheat prompt (PROJECT_SPEC §4.12): F2 opens it at the top left with its target line, a scrolling output… |
| `CombatLog.cs` | Scrolling text log of the battle, one line per event, oldest lines trimmed. |
| `CombatLogText.cs` | One combat-log line per battle event. |
| `CostLine.cs` | What using an ability takes, in the one order every ability tooltip shows it (after the name): the turn resource… |
| `DamageMarkup.cs` | Plain tooltip text → BBCode with each typed damage (`2d8 + Might Ice`, `5–14 Fire dmg`) in its type's colour (`DamageColors`). |
| `DiceAdvance.cs` | How the dice tray (`DiceTray`) moves on from a landed card. |
| `DiceCard.cs` | Code-only card for one `DiceRolled`: title (what for), subtitle (who → whom), the dice, then — once landed — the… |
| `DiceRollText.cs` | Labels for a dice card (`DiceCard`); text only, no rules. |
| `DiceTray.cs` | The dice HUD at the bottom, just above the action bar: presents every `DiceRolled` as a `DiceCard` (roll, land, hold), blocking the… |
| `DieView.cs` | Code-only die (PROJECT_SPEC §10 allows code trees for tiny dynamic nodes): tumbles showing random faces, then lands… |
| `EquipmentView.cs` | A unit's equipment as slot buttons (Rulebook §8), shared by the inventory and the unit sheet: the body… |
| `EndScreen.cs` | Full-screen victory/defeat overlay with Restart and Main menu buttons; blocks board input while shown. |
| `Hud.cs` | Root of the battle HUD (screen space): action bar, tooltip, turn order, unit panel, combat log, reaction prompt, end… Signal `GearOpening` before the gear menu shows (the save thumbnail is taken then). |
| `InventoryPanel.cs` | Inventory of the acting hero (Rulebook §8): equipment on the left (body slots, hands, ammunition), the bag on the right. |
| `LootPanel.cs` | The after-victory loot window (Rulebook §8.6, §18): every drop still on the field, one row each (icon, item,… |
| `NoticePanel.cs` | A short message in a centered window with an OK button: what a sign says, or a campaign message (Rulebook §18). |
| `PartyIcons.cs` | The party buttons' icons, drawn in code (20×20, light grey on transparent): a linked chain, a broken chain, four… |
| `PartyPanel.cs` | The party on the left edge (created in code): a column of hero portraits with HP — no names, to keep it narrow —… |
| `PortraitBook.cs` | Each unit's HUD portrait; a unit with Heat looks shows its Ice, Warm or Fire portrait by its Heat (PROJECT_SPEC §6). |
| `ReactionPrompt.cs` | The reaction question (Rulebook §6.1): a panel below the screen center listing every reaction offered at one moment… |
| `ReactionText.cs` | Player-facing text of a pending reaction for the `ReactionPrompt` (Rulebook §6.1, PROJECT_SPEC §5). |
| `SaveLoadPanel.cs` | The save / load window (PROJECT_SPEC §4.11): one row per slot with its thumbnail, what it holds (map, level, play time, time) and a Save or Load… |
| `ShopPanel.cs` | Talking to a vendor (Rulebook §8.7): first its greeting with "Show me your wares" / "Goodbye", then its wares — one… |
| `StatIconRow.cs` | A row of icon + number pairs for a unit: its HP, Stride and pools; its Defense; its four attributes; or its… |
| `TargetTooltip.cs` | Small panel that follows the mouse with hover info: unit stats, path cost or attack preview (PROJECT_SPEC §5). |
| `TooltipButton.cs` | A button whose tooltip is a control built on hover by `TooltipContent` (icons and text, e.g. |
| `TooltipText.cs` | Player-facing text for tooltips and the action bar; the UI's translation of Core values (PROJECT_SPEC §3.3). |
| `TradePanel.cs` | Trading between heroes outside combat (Rulebook §8.1): pick who gives and who receives; the giver's bag is listed… |
| `TurnOrderBar.cs` | The combat's initiative order across the top center (PROJECT_SPEC §3.4) as portraits with HP, driven by battle… |
| `TurnPortrait.cs` | One entry of the `TurnOrderBar`: the unit's portrait (initials on a tinted square when it has none) in a… |
| `UnitPanel.cs` | The unit sheet (PROJECT_SPEC §5): everything about one unit in one column, in a window in the middle of the… |
