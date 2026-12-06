# game/UI

**Purpose:** Battle HUD: action bar, hover tooltip, combat turn order bar, party panel, unit sheet, combat log, end screen.
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Units`, `Crpg.Core.Magic`, `Crpg.Core.Dice`, `game/Presentation/Events` (`IEventPresenter`), Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Layout with containers/anchors (no absolute positions). UI → controller via signals.
Shows values computed by Core; never computes rules. Event-driven widgets update from events, not Core state.

## Files

### `Hud.cs` — `partial class Hud : CanvasLayer` (scene `Hud.tscn`)
- `[Export] ActionBar ActionBar`, `TargetTooltip Tooltip`, `TurnOrderBar TurnOrderBar`, `UnitPanel UnitPanel`, `CombatLog CombatLog`,
  `EndScreen EndScreen`, `InventoryPanel Inventory`, `DiceTray DiceTray`, `Button MenuButton` (top right: the gear,
  `assets/placeholder/ui/gear.png`; opens a `PopupMenu` under it — Save game, Load game (campaign), Main menu)
- Signal: `MainMenuRequested()` — the gear menu's Main menu after its "Leave this battle?" confirmation, or the end screen's
  Main menu button. The Menu button hides when the end screen shows.
- `void Initialize(IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, Texture2D?> portraits, IReadOnlyDictionary<string, Texture2D?> abilityIcons)` — name/stat lookups; portraits go to the turn order bar; ability icons feed the reaction prompt.
- `void OnBattleEvent(IBattleEvent battleEvent)` — subscribe to `EventPlayer.EventStarting`; feeds turn order bar, party panel, dice tray and log.
- `PartyPanel Party` — the heroes on the left edge (created in code, under the popups).
- `void RefreshUnitInfo()` — refreshes the party panel and the open unit sheet (call after presenting).
- `void InspectUnit(UnitId id)` — opens the unit sheet (`UnitPanel`) on it (not once the end screen shows); a right click
  on a turn-order portrait or party card calls it.
- `bool InspectCell(GridPos cell)` — `BattleInput.Inspect` (set by `BattleController`): a unit on the cell (not a hidden
  ambusher, not an object) opens its sheet; empty ground closes an open sheet; false otherwise (the right click cancels).
- `void ShowResult(bool victory, int round)` — disables controls, shows the end screen.
- `AidMenu Aid` (created in code, added under `Root`).
- `SaveLoadPanel SaveLoad` (created in code); `void EnableSaving(rows, save, load)` — adds Save game and Load game to the
  gear menu, each opening `SaveLoad` (PROJECT_SPEC §4.11); `ShowResult` hides the gear and closes both.
- `LootPanel Loot`, `ShopPanel Shop`, `TradePanel Trade`, `NoticePanel Notice` (created in code, added under `Root`;
  closed by `ShowResult`).
- `CheatConsole Cheats` (created in code, added under `Root`) — the F2 debug console; `BattleController` opens it and
  runs its lines (PROJECT_SPEC §4.12).
- `ReactionPrompt ReactionPrompt` (created in code, added under `Root`), `Task<IReadOnlyList<PendingReaction>>
  AskReactionsAsync(ReactionGroup)` — hides the action bar and asks every reaction of the moment at once (Rulebook §6.1),
  each with its icon (the spell's, or `ActionBar.OpportunityAttackIcon`); completes with the offers taken.

### `ActionBar.cs` — `partial class ActionBar : PanelContainer` (scene `ActionBar.tscn`)
**Click only** (PROJECT_SPEC §5): no number keys; Space stays the End Turn shortcut.
- Signals: `AbilitySelected(int index)` (index into `Unit.Abilities`), `ReactionToggled(string key)`, `InventoryPressed()` (bag button; same as I), `EndTurnPressed()`
- `[Export] HBoxContainer AbilityButtons`, `[Export] HBoxContainer Status`, `[Export] HBoxContainer ReactionButtons` (left of the bag),
  `[Export] Texture2D? OpportunityAttackIcon` (`assets/placeholder/ui/opportunity_attack.png`), `[Export] Button InventoryButton`, `[Export] Button EndTurnButton`;
  status icons `UnarmedIcon` (fist, in the weapon spot), `ActionReadyIcon` / `ActionSpentIcon` (green / black ball), `ActionRestoredIcon` (gold ball: a Haste token, Rulebook §10),
  `CatalystIcon` / `SolventIcon` / `PrecipitateIcon` (orange crystal, clear flask, dish of white crystals; Rulebook §9.8 — in
  the status row and spell costs),
  `ReactionReadyIcon` / `ReactionSpentIcon` (violet / black diamond), `MoveIcon` (feet), `ManaIcon` (drop), `KineticIcon`
  (spark), `HeatIcon` (thermometer with fire; Rulebook §9.5), and the school buttons `ThermalIcon` (plain thermometer), `ElectricIcon` (blue bolt), `AtmosphereIcon` (water drop and air), `GravityIcon` (purple orb),
  `WavesIcon` (sun and crescent),
  `ChemistryIcon` (flask), `TransmutationIcon` (teal and magenta circle)
  — `assets/placeholder/ui/`
- `void ShowTurn(TurnStatus status, IReadOnlyList<ActionGroup> groups, IReadOnlyList<ReactionIcon> reactions)` — the
  reactions button left of the bag (the reaction diamond, dark when spent; hidden when the unit has none) opens a
  top-level popup just above it with the reactions stacked vertically, one icon toggle each (pressed = on: asked; red
  and dim = off: declined without asking; dim = on but not usable now); the popup stays open across rebuilds until the
  button is clicked again, and hides with the bar; status: the right-hand weapon's icon (64 px; the fist when unarmed), then two
  stacked rows: action ball · bonus triangle · feet `0/6` (no reaction diamond: a reaction is never spent on one's own turn; it
  shows on the turn-order portraits and the reactions button), and mana `10/10` · kinetic `5/10` · thermometer `0/6`, `+1/6`, `-1/6` (value against the limit on its side; each with a tooltip); then one titled column per non-empty group
  (Weapon | Kinetic | Thermal | Electric | Atmosphere | Gravity | Waves | Chemistry | Transmutation): Weapon's buttons sit in the bar; each school (a group
  with an `Icon`: kinetic spark, purple orb (Gravity), plain thermometer, sun, flask…; a group without one shows its initial) is one button that opens a top-level popup above it with the school's spells one row per tier (Rulebook §9.1): the tier's label (I–V,
  A‑I–A‑III; hover "Tier …"), then its 3 spells, a reaction's slot left empty, lowest tier on top (spells without a
  tier: a grid of up to 4 per row) — like the reactions popup: pressed while open, open across rebuilds until clicked again, hidden with the bar;
  one popup (a school or the reactions) open at a time; `void SetSelected(int? index)`, `void SetInteractive(bool interactive)` (false hides the
  whole bar: AI turns, while presenting, end of battle). Before End Turn, a bag icon button opens the inventory (`assets/placeholder/ui/inventory.png`); End Turn is an hourglass
  icon button (`assets/placeholder/ui/end_turn.png`).
- `sealed record TurnStatus(Texture2D? WeaponIcon, string WeaponTooltip, int Tokens, int TokensPerTurn, bool HasReaction, int MovePoints, int Stride, ResourcePool Mana, ResourcePool? Kinetic, ResourcePool? Heat, IReadOnlyList<ComponentStatus>? Components = null, int Restored = 0)` — the status row (`Kinetic` / `Heat` / `Components` null and not shown for a unit without that pool, Rulebook §9.2; `sealed record ComponentStatus(string Name, string Short, ResourcePool Pool)` — `Ca` / `So` / `Pr`): one pip per token (ready / gold for the `Restored` ones / spent), each component as its icon + `value/max`, the reaction, the current Stride's points of one token's worth.
- `sealed record ActionGroup(string Title, IReadOnlyList<ActionButton> Actions, Texture2D? Icon = null)` — `Icon` set = a
  school popup button (`PlayerTurnController` passes `KineticIcon` / `ThermalIcon` / `ElectricIcon` / `AtmosphereIcon` /
  `GravityIcon` / `WavesIcon` / `ChemistryIcon` / `TransmutationIcon`); null = buttons inline.
- `sealed record ReactionIcon(string Key, string Name, CostLine Cost, Texture2D? Icon, bool On, bool Usable, string Tooltip, bool IsOpportunityAttack = false)`
- `sealed record ActionButton(int AbilityIndex, string Label, CostLine Cost, bool Enabled, string Tooltip, Texture2D? Icon = null, Texture2D? AmmunitionIcon = null, int Tier = 0)` (`Tier`: the spell's tier row in its school popup; 0 = none) —
  a disabled button's `Tooltip` says why first. Buttons are square icons (pixel-art scaled with nearest filtering; the
  name as text when `Icon` is null).
- **Standard ability tooltip** (action buttons and reaction toggles): first line = name, then the turn resource's icon
  (action ball / bonus triangle / reaction diamond), then mana icon + amount, then other resources (kinetic spark +
  amount, `4+` when the spell spends all; loaded ammunition sprite + 1, or `arrow 1` as text when none is loaded);
  then the Heat paid (thermometer with fire + `4`); unneeded resources are left out. Below it
  the description (no name, no cost text).

### `CostLine.cs` — `sealed record CostLine(AbilityCost Turn, int Tokens = 0, int Mana = 0, int Kinetic = 0, bool KineticAtLeast = false, AmmoType? Ammunition = null, int Heat = 0, int Hp = 0, int Charged = 0, int Catalyst = 0, int Solvent = 0, int Precipitate = 0)`
`Charged`: the
Charged an Electric or Waves spell draws (Rulebook §9.7; `charged 1`) and the components a Chemistry spell spends (`Ca 1`, `So 1`, `Pr 1`;
Rulebook §9.8). `For(ability, caster, state)` shows a `DiscountedCost`'s form that applies now (Refine near heat) and
`Unit.TokenCost(ability, state)` (Crystallize near cold).
`Hp`: casting with HP (Rulebook §9.3) — shown as a red "N HP" on the button instead of the Mana.
What using an ability takes, in the cost line's order. `static For(AbilityDefinition, Unit caster, IReadOnlyBattleState?
state = null)` — what it would pay now when affordable (a Draw needs the state), otherwise the spell's listed amounts.

### `TooltipButton.cs` — `partial class TooltipButton : Button`
`Func<Control>? TooltipContent` — built on hover as the tooltip (`_MakeCustomTooltip`); null = plain `TooltipText`
(which must stay non-empty for any tooltip to show).

### `LootPanel.cs` — `partial class LootPanel : PanelContainer` (code-only)
The after-victory loot window (Rulebook §8.6, §18): one row per drop (icon, item, quantity, who dropped it, Take), a
"Give to" picker of the living heroes (the leader first; the pick is kept while it stays open), Take all, Close (L).
- `static LootPanel Create()` (hidden), `bool IsOpen`, `void ShowDrops(IReadOnlyBattleState state, UnitId leader,
  Func<string, Texture2D?> spriteFor)` (centered; closes when nothing is left), `void Close()`.
- Events `CollectRequested(int drop, UnitId hero)`, `CollectAllRequested(IReadOnlyList<int> drops, UnitId hero)` — it
  only asks; `ExplorationController` sends the `CollectDropCommand`s.

### `ShopPanel.cs` — `partial class ShopPanel : PanelContainer` (code-only)
Talking to a vendor (Rulebook §8.7): the vendor's name and greeting (`UnitDefinition.Greeting`, else a default line) with
"Show me your wares" / "Goodbye"; then the wares — a "Buyer (pays and receives)" picker of the living heroes with their
gold (the leader first) and one row per offer (icon, item — `×N` for a bundle —, stock or "sold out", price, Buy — disabled with the reason
when sold out or too poor) in a fixed-height list that scrolls. The window keeps one size. Close (Esc).
- `static ShopPanel Create()` (hidden), `bool IsOpen`, `UnitId? Vendor`, `void ShowGreeting(IReadOnlyBattleState state,
  UnitId vendor, UnitId leader, Func<string, Texture2D?> spriteFor)`, `void Refresh()` (after a purchase; keeps the
  buyer), `void Close()`.
- Event `BuyRequested(UnitId buyer, UnitId vendor, string itemId)` — it only asks; `ExplorationController` sends the
  `BuyItemCommand`.

### `AidMenu.cs` — `partial class AidMenu : PopupMenu` (code-only)
The menu opened at the mouse by clicking a fallen ally (Rulebook §3.3): Stabilize / Administer on a Downed ally in combat
(`PlayerTurnController`), each standing hero's Rousing Draught on an Unconscious one while exploring
(`ExplorationController`). `static AidMenu Create()`, `void Open(string title, IReadOnlyList<Option> options)`;
`sealed record Option(string Label, bool Enabled, string Tooltip, Action Chosen)` — a disabled entry's tooltip says why.
`static ComponentOptions(unit, itemId, choose)` — equipping gear with `ComponentMax` (Alembic Bracers) on a unit with the
components: one option per component (Catalyst, Solvent, Precipitate; the last choice marked), each running `choose`'s
action; null when no choice is asked (the controllers then equip at once).

### `CheatConsole.cs` — `partial class CheatConsole : PanelContainer` (code-only, PROJECT_SPEC §4.12)
The debug cheat prompt at the top left: title, target line, scrolling output, text field. `static CheatConsole Create()`
(hidden), `bool IsOpen`, `void Open(string target)` (focuses the field), `SetTarget`, `Close()`, `Print(text)`,
`ClearOutput()`, `event Action<string> Submitted` (a trimmed, non-empty line). Up / Down walk the lines sent before;
Esc closes (F2 too, through `BattleController`).

### `NoticePanel.cs` — `partial class NoticePanel : PanelContainer` (code-only)
A short message in a centered window with OK: what a sign says, or "Campaign complete" (Rulebook §18). `static NoticePanel
Create()` (hidden), `bool IsOpen`, `void ShowText(string title, string text)`, `void Close()` (OK; Esc through
`ExplorationController`). It never pauses the world clock.

### `SaveLoadPanel.cs` — `partial class SaveLoadPanel : PanelContainer` (code-only; PROJECT_SPEC §4.11), `sealed record SlotRow(string Slot, string Title, string Description, bool Enabled)`
The save / load window: `static Create()` (hidden), `bool IsOpen`, `void Open(title, action, rows, Func<string, string?>
choose)` — one row per slot (name, what it holds, a button labelled `action`, disabled unless `Enabled`); a button
calls `choose(slot)`: null closes the window, otherwise its text shows in it. Esc or Close hides it.

### `TradePanel.cs` — `partial class TradePanel : PanelContainer` (code-only)
Trading between heroes outside combat (Rulebook §8.1), opened with T: From / To pickers (the leader gives, the next
hero receives), the giver's gold with an amount and Give gold, then one row per bag stack (icon, item ×quantity,
Give 1, Give all for stacks) in a fixed-height list that scrolls. Buttons are disabled while From and To are the same hero. A hint says equipped items
must be put away first. Close (T).
- `static TradePanel Create()` (hidden), `bool IsOpen`, `void ShowTrade(IReadOnlyBattleState state, UnitId leader,
  Func<string, Texture2D?> spriteFor)`, `void Refresh()` (after a hand-over; keeps the picks), `void Close()`.
- Events `GiveItemRequested(UnitId from, UnitId to, string itemId, int quantity)`, `GiveGoldRequested(UnitId from,
  UnitId to, int amount)` — `ExplorationController` sends the commands.

### `ReactionPrompt.cs` — `partial class ReactionPrompt : PanelContainer` (code-only)
The reaction question, below the screen center: the timing window and who may react, what happened (with the
window's hint: `ReactionText.WindowHint`), then one column per hero with a radio
choice of its reactions (icon + `ReactionText.Use`) and "None" (default); with `OneEachAbility` a spell picked by one
hero is greyed out for the others; Confirm answers. Click only.
- `static ReactionPrompt Create()` (hidden), `bool IsAsking`, `Task<IReadOnlyList<PendingReaction>> AskAsync(string title,
  string trigger, ReactionGroup group, Func<UnitId, string> nameOf, Func<PendingReaction, string> labelOf,
  Func<PendingReaction, Texture2D?> iconOf)` — the offers picked, in group order (empty = nobody reacts).

### `ReactionText.cs` — static class `ReactionText`
Prompt text for a `ReactionGroup` — `Title` (`Before effects · Arcwright and Emberwarden can react`), `Trigger` (the first offer's; a walk leaving
several reaches: `Ash-Kin Marauder is leaving the reach of Vanguard and Arcwright.`) — and for a `PendingReaction`: `Title` (`Before the roll · Vanguard can react`), `Trigger` (`Ash-Kin Marauder is leaving Vanguard's reach.`,
`Ash-Kin Skirmisher's shot would land on Emberwarden (14 vs Defense 13).`, `Ash-Kin Marauder's blow is about to deal 7 to Vanguard.`), `Use`
(`Opportunity attack (Slash, hit 65% · graze 20%)`, `Deflect: 1 Mana + 2 Kinetic → +4 Defense against it, recalculated (a natural 20 becomes a Hit)`).
`Window(ReactionTrigger)` — Rulebook §6.1, §6.2: `Opportunity attack`, `Before the roll` (Jolt),
`Before effects` (the rest); `WindowHint(ReactionTrigger)` — `The d20 hasn't been rolled yet.` / `The outcome is known; no
damage, condition or movement has applied yet.` (empty for opportunity attacks).

### `TargetTooltip.cs` — `partial class TargetTooltip : PanelContainer` (scene `TargetTooltip.tscn`)
Follows the mouse (below-right; flipped to the other side of the cursor and clamped where it would leave the screen); ignores mouse input.
- `[Export] Label TextLabel`, `[Export] Vector2 MouseOffset`
- `void ShowText(string text)` (empty hides), `void HideText()`

### `StatIconRow.cs` — `partial class StatIconRow : HBoxContainer`
Icon + number pairs (28 px icons, nearest filter). Used by `UnitPanel`. The row ignores the mouse; each pair takes it
for its tooltip (`TooltipText.For…Icon`: what it is, an attribute also what it does). A refresh updates the pairs in
place (unused ones hidden), never frees the one under the mouse — that would hand the hover to the board.
- `void ShowVitals(Unit)` — `stat_hp` (`hp/max`), `stat_defense` (`CurrentDefense`), `move` (Stride)
- `void ShowAttributes(Unit)` — `attr_might`, `attr_finesse`, `attr_intellect`, `attr_resilience` with the values
- `void ShowResistances(Unit)` — per damage type a steel shield with its Resistance, or a cracked red shield with its
  Vulnerability (the amount added, in red); resistances first, then by type; hidden when none (Rulebook §2.3)
- `static string ResistanceIcon(DamageType, int value)` — `resist_physical`, `vuln_chemical`, … (files in `assets/placeholder/ui/`)

### `TurnOrderBar.cs` — `partial class TurnOrderBar : PanelContainer` (scene `TurnOrderBar.tscn`)
The combat's initiative order, top center, as `TurnPortrait`s: ally frames blue, enemy frames red, the acting unit's
frame gold and `ActiveScale` larger. Combat only — the heroes are always on the left in `PartyPanel`.
- `[Export] HBoxContainer Row`, `Color PlayerColor`, `Color EnemyColor`, `Color ActiveColor`, `float PortraitSize` (48), `float ActiveScale` (1.25)
- `event Action<UnitId> PortraitInspected` — right click on a portrait (`Hud` opens its unit sheet).
- A defeated unit's portrait leaves on `UnitDefeated`, an Unconscious hero's on `UnitUnconscious`; a Downed hero keeps its place (Rulebook §3.3).
- `event Action<UnitId> PortraitClicked` — left click on a portrait (`BattleController` centers the camera on it).
- `void Initialize(IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, Texture2D?> portraits)`
- `void OnBattleEvent(IBattleEvent battleEvent)` — builds on `BattleStarted` and `CombatJoined` (the acting frame kept),
  clears on `ExplorationStarted`, highlights on `TurnStarted`, HP from `DamageDealt` / `UnitHealed` (`HpAfter`),
  reaction diamond dark on `OpportunityAttackMade` (attacker) and `ReactionUsed` (reactor) and on again at its
  `TurnStarted`, removes on `UnitDefeated`. Hidden until `BattleStarted` (no empty bar while initiative is rolled),
  while exploring and once no entries are left.

### `PartyPanel.cs` — `partial class PartyPanel : PanelContainer` (code-only; Rulebook §18)
The party on the left edge, always shown (exploring and in combat): a narrow column of `TurnPortrait`s, one per hero
(placement order; 56 px, HP below, no names — the unit sheet has them; reaction diamond only while it fights). The
frame tells the state (`TurnPortrait.SetFactionColor`): gold for the selected hero — the one passed to `SetSelected`,
else the hero whose combat turn it is — red in a combat, violet sneaking, blue otherwise; a hero not standing (Downed or Unconscious, Rulebook §3.3) dimmed. Below
the portraits the chain and formation buttons side by side (`PartyIcons`).
- `static PartyPanel Create()` (top-left, 16 px in), `void Initialize(IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, Texture2D?> portraits)`.
- `void SetSelected(UnitId? hero)`, `void Refresh()` (HP, frame colors, dimming from the state; `Hud.RefreshUnitInfo` calls it).
- `void SetPartyControls(bool enabled, bool linked, PartyFormation formation)` — shows the buttons (exploration
  encounters; hidden until the first call): chain linked / broken, formation line / 2×2, each with a tooltip; disabled
  during a combat, the formation also while unlinked.
- `void OnBattleEvent(IBattleEvent battleEvent)` — HP from `DamageDealt` / `UnitHealed`; a refresh on `UnitDefeated`,
  `TurnStarted`, `BattleStarted`, `CombatStarted`, `CombatJoined`, `ExplorationStarted`, `SneakChanged`.
- Events: `PortraitClicked(UnitId)` (left click on a portrait; `ExplorationController` acts), `PortraitInspected(UnitId)` (right click; `Hud` opens the unit sheet),
  `ChainToggled()`, `FormationToggled()`.

### `PartyIcons.cs` — static class `PartyIcons` (Rulebook §18)
The party buttons' 20×20 icons, drawn in code once and kept: `Texture2D Chain` (two linked links), `BrokenChain` (two
links apart), `Line` (four blocks in a row), `Box` (four blocks in a square).

### `TurnPortrait.cs` — `partial class TurnPortrait : PanelContainer` (code-only)
- `static TurnPortrait Create(UnitId id, string name, Texture2D? picture, int hp, int maxHp, Color factionColor)` — picture in a
  faction-colored frame, `hp/max` below; no picture → the name's initials on a dark faction-tinted square.
- `UnitId Id`, `void SetHealth(int hp)`, `void SetReaction(bool ready)` (the reaction diamond, `reaction_ready.png` / `reaction_spent.png`, over the picture's
  top-right corner), `void SetReactionVisible(bool visible)`, `void SetFactionColor(Color color)` (the frame's base color, from the next `SetActive`), `void SetActive(bool active, float side, Color activeColor)` (picture size; gold, thicker frame when active).

### `UnitPanel.cs` — `partial class UnitPanel : PanelContainer` (scene `UnitPanel.tscn`)
The unit sheet: a right-clicked unit's full information in a window in the middle of the screen (`Hud.InspectUnit`).
Takes the mouse (clicks on it never reach the board); ✕ or Esc (`_Input`, consumed) closes it, as does a right click
on empty ground (`Hud.InspectCell`).
- `[Export] VBoxContainer Bars` (three `ResourceBar`s created in `_Ready`; also the header — portrait, title, ✕ — and
  three `StatIconRow`s above the bars, a wrapped details label after them)
- `UnitId? Shown` — the unit shown while open.
- `void ShowUnit(Unit unit, bool isActive, Texture2D? portrait)` — portrait (hidden when null); name, faction and
  `TooltipText.ForDowned`, then `TooltipText.ForExperience` (a hero's level and XP, an enemy's worth); one icon row with HP, current Defense (one value) and Stride (with Finesse and gear); attribute icons; Resistance /
  Vulnerability icons (when any); Mana (hidden when max 0), Kinetic and Heat bars (each hidden without its pool, Rulebook §9.2); tokens and Stride points
  left (acting unit only), reaction ready or spent; equipment by slot (`TooltipText.ForSlot`, `×N` for stacks); weapon and
  innate abilities (no spells, no aid); known spells (a hero's: the tiers its level teaches, Rulebook §9.1); conditions with descriptions. Centered on the screen.
- `void Close()`.

### `ResourceBar.cs` — `partial class ResourceBar : Control` (code-only)
- `void SetPool(string title, ResourcePool pool, Color fill)` — label, bar (filling from the left) and number.

### `CombatLog.cs` — `partial class CombatLog : PanelContainer` (scene `CombatLog.tscn`)
- `[Export] RichTextLabel Lines`, `[Export] int MaxLines`, `[Export] float ResizeBand` (8), `[Export] Vector2 MinResize` (220×120)
- Resizable: drag the left edge (width), top edge (height) or top-left corner (both) — the grab band is the panel's
  margin, with a resize cursor; right and bottom stay anchored; kept on screen and above `MinResize`.
- `void Append(string line)` — plain text; trims oldest lines.

### `CombatLogText.cs` — static class `CombatLogText`
- `string? Describe(IBattleEvent battleEvent, IReadOnlyBattleState state)` — one line per event, in Rulebook terms (`d20 11 + 3 = 14 vs Defense 13 (11 + 2): Hit`,
  outcomes `Critical!` / `Hit` / `Graze (half damage, no condition)` / `Miss`; `Vanguard strides (4 movement)`;
  spells: `Emberwarden casts Fire Bolt`, `d20 14 vs Defense 12: Hit`, `Emberwarden spends 2 Mana`, `Emberwarden spends 1 Heat`, `Emberwarden gains 3 Heat (5)`,
  forced movement (shove, pull or slide) `Ash-Kin Marauder is moved 1 cell, collides with an obstacle`);
  conditions: `Ash-Kin Marauder is Scorched for 2 turns (…)`, `Ash-Kin Marauder is Overheated for 2 turns (…)`, `Ash-Kin Marauder is no longer Overheated`;
  items: `Emberwarden equips Dagger`, `Emberwarden loads Thermite Arrow`, `Emberwarden puts away Recurve Bow`, `  Thermite Arrow (9 left)`,
  `  Vanguard's Javelin is gone`; `Ash-Kin Marauder makes an opportunity attack on Emberwarden`; reactions: `Alchemist reacts: Reactive Salve (Emberwarden)`,
  `  Vanguard deflects the projectile (+4 Defense, recalculated)`, `  Vanguard absorbs 4 of 7` (Braced), `  The shot ricochets from Ash-Kin Marauder to Crag Hound`, `  Vanguard gains 2 movement points (6 left)`;
  null for `TurnEnded` and for walking gains / turn-end decay / round-end ambient changes.

### `DiceTray.cs` — `partial class DiceTray : Control, IEventPresenter<DiceRolled>` (node `Root/DiceTray` in `Hud.tscn`)
The dice HUD, screen center. Presents each `DiceRolled` as a `DiceCard` — tumble `RollSeconds`, land, hold `HoldSeconds` —
and the event player waits (the board pauses). Initiative cards don't wait one by one: each starts tumbling at once and the
last roller announced by `InitiativeRolling` (battle start, combat start, enemies joining; `Units[^1]` without one) lands them all together, with one hold. Cards of one action line up left to right (to hit → damage); the row clears
when an action starts (`AbilityUsed`, `ItemUsed`, `UnitMoved`, `TurnStarted`, equip/unequip, battle start/end) or fades
`LingerSeconds` after the last card. Space during the tumble skips to the result (input consumed). `Advance`:
`Automatic` (default) — moves on after `HoldSeconds`; `WaitForKey` — each landed card shows "Space ▸" and waits for Space.
Headless runs never wait for a key.
- `[Export] DiceAdvance Advance`, `[Export] double RollSeconds` (0.6), `HoldSeconds` (0.8), `LingerSeconds` (1.2); `[Export] int HiddenPurposes` (flags, bit =
  `RollPurpose`); `[Export] Dictionary<int, Texture2D> DieTextures` (die art by sides; missing → placeholder shape)
- `void Initialize(IReadOnlyBattleState state)`, `bool Shows(RollPurpose)`, `void OnBattleEvent(IBattleEvent)`, `Task PresentAsync(DiceRolled)`

### `DiceCard.cs` — `partial class DiceCard : PanelContainer` (code-only)
- `static DiceCard Create(DiceRolled roll, string subtitle, Func<int, Texture2D?> textureFor)` — title, subtitle, one `DieView`
  per die, then modifier + total and the verdict (hidden until landed).
- `void StartRolling()`, `void Land()` — natural 20 gold, natural 1 red; HIT green, MISS red, CRITICAL! gold.
- `void ShowHint(string)` / `void HideHint()` — small line under the card ("Space ▸").

### `DiceAdvance.cs` — `enum DiceAdvance` — `Automatic`, `WaitForKey`.

### `DieView.cs` — `partial class DieView : Control` (code-only)
- `static DieView Create(DieResult die, Texture2D? texture)`, `void StartRolling()` (random faces + wobble), `void Land()` (bounce),
  `void SetHighlight(Color)`. Placeholder shapes: d4 triangle, d6 square, d8 diamond (with a middle facet line), d10 kite, d12 pentagon, d20 hexagon (inner triangle),
  others octagon; a texture replaces the shape (the number is drawn on top).

### `DiceRollText.cs` — static class `DiceRollText`
- `Title(DiceRolled)` (`Initiative`, `Against Defense 14`, `Damage (fire)`, `Collision damage`, `Overload damage`, `Healing`, `Mana`, `Absorbed`),
  `Subtitle(DiceRolled, Func<UnitId, string> name)` (`Emberwarden → Ash-Kin Marauder`), `Modifier(int)` (`+3`, `−1`, empty), `Total(int)` (`= 14`),
  `Outcome(RollCheck?)` (`CRITICAL!`, `HIT`, `MISS`, empty).

### `EndScreen.cs` — `partial class EndScreen : Control` (scene `EndScreen.tscn`)
- Signals: `RestartRequested()`, `MainMenuRequested()`
- `[Export] Label TitleLabel`, `Label DetailLabel`, `Button RestartButton`, `Button MainMenuButton`
- `void ShowResult(bool victory, int round)` — full-screen dimmed overlay; blocks board input.

### `InventoryPanel.cs` — `partial class InventoryPanel : PanelContainer` (scene `InventoryPanel.tscn`)
The acting hero's inventory (Rulebook §8), opened with I during the player's own turn only. Opaque panel (its own
`StyleBoxFlat`); anchored top-left in `Hud.tscn` and shrunk to its contents each time it is shown (moving it never
stretches it); first shown left of center, vertically centered; dragging the title bar moves it, kept inside the screen;
it reopens where it was left.
- Signals: `ItemSelected(string itemId)` (equip a bag item), `ItemUsed(string itemId)` (double-click on a consumable),
  `SlotSelected(int slot)` (put away; an `EquipmentSlot`),
  `CloseRequested()`
- `[Export] Label TitleLabel`, `HBoxContainer Content`, `Button CloseButton`; `bool IsOpen`
- `void ShowInventory(Unit unit, Func<string, Texture2D?> spriteFor)` — the title shows the hero's gold; left: body slots as a figure (Head, Neck,
  Ring 1, Chest, Ring 2, Hands, Feet), then Right hand, Left hand ("blocked" under a two-handed weapon)
  and Ammunition; right: the bag with icons and quantities. Item tooltips; hovering a bag item tints the slots it fits.
  `void Close()`

### `TooltipText.cs` — static class `TooltipText`
- `ForAbility(AbilityDefinition, bool withName = true)` — `Hurl: ranged 2–6, 1d6 + Might (thrown, weapon lost)`;
  `withName: false` (under a cost line) `Ranged 2–6, …`. Aid abilities (Stabilize, Administer): their description.
- The unit sheet's icon tooltips: `ForHealthIcon(Unit)`, `ForDefenseIcon(Unit)` (hit and graze totals; base when
  conditions change it), `ForStrideIcon(Unit)`, `ForAttributeIcon(string attribute, int value)` (what Might, Finesse,
  Intellect or Resilience does, Rulebook §3.1; throws on another name), `ForResistanceIcon(DamageType, int value)`
  (`Physical Resistance 3` / `Chemical Vulnerability 3` and what it does).
- `ForUnit(Unit)` (the hover text: the name only — with `ForDowned(Unit)`; a vendor adds "Vendor · click to talk", an object its HP; the rest is the unit sheet), `ForDowned(Unit)` (after the name: ` · Downed, Bleeding 2`, ` · Downed, stabilized (Bleeding 2)`, ` · Unconscious`), `ForExperience(Unit)` (Rulebook §3.4: a hero's `Level 2 · 450 / 900 XP`, an enemy's `Worth 75 XP`, else empty),
  `ForConditions(Unit)` (`Overheated (2 turns): …`, `Corruption ×2 (until combat ends): …`), `ForDuration(ActiveCondition)`, `ForHeat(ResourcePool)` (`Heat 3/9` and what spends and gains it, Rulebook §9.5),
  `ForTemperature(Unit)` (its marks: `Scorched, Wet`), `ForHeating(Unit)` / `ForChilling(Unit)` (what such an effect would
  do now: `Scorched`, `ends Chilled`, `overload: 1d4 Fire, Overheated`; Rulebook §9.6), `ForMove(int cost, int remaining)`,
  `ForAttack(Unit target, AbilityPreview, string onHit = "", AbilityDefinition? ability = null)` (Hit and Graze chances or
  "No roll", damage, the conditions a Hit gives, spell cost after its token pips, the target's temperature marks and what
  a heating or chilling effect would do to it, ammunition on-hit line), `ForTemperatureGiven(SpellDefinition, Unit target, bool rolled)`
  (`On a Hit: heating → overload: 1d4 Fire, Overheated`),
  `ForTokens(int)` (`◆◆`), `ForConditionsGiven(SpellDefinition, bool rolled)` (`On a Hit: Pinned (a Graze gives none)` /
  `Gives Hardened`), `ForCell(AbilityDefinition, ValidationReason, CostPlan?)` (a cell spell without an area: its name
  + cost, or the reason), `ForTerrain(IReadOnlyBattleState, GridPos)` (one line per ground state
  or area effect on the cell, Rulebook §4.9: `Steam (2 round ends): blocks ranged lines through it; Blind inside`), `ForWeapon(Unit)` (`Recurve Bow · Arrow ×20`), `ForAmmunition(Unit)`,
  `ForOnHit(AmmunitionDefinition?, Unit target)` (`On a Hit: heating → Scorched`), `ForItem(ItemDefinition, int quantity)`, `ForGear(GearBonuses)` (`While worn: +6 Defense · −1 Stride`),
  `ForSlot(EquipmentSlot)`, `ForOpportunityAttacks(IEnumerable<Unit>)` (`Provokes an opportunity attack from Ash-Kin Marauder`),
  `ForReason(ValidationReason)` (throws on unknown values; "Not enough resources", "No ammunition", "Needs a melee
  weapon", …).
- Spells: `ForSpell(AbilityDefinition)` (description below the cost line: school · delivery, range, roll, effects,
  "Spends all your kinetic (at least 3)", ammunition, target condition; no name or cost; `ForAbility`
  delegates to it), `ForCost(CostPlan)` (Mana first: "2 Mana", "1 Mana + 4 Kinetic", "2 HP (not enough Mana: +1 Corruption)", or the refusal), `ForTrigger(SpellDefinition)` (when a
  reaction spell is offered), `ConditionName(string id)` (`overheated` → `Overheated`), `ForPicking(picked, max)` (the pick step of Flashpoint), `ForCloudPicking(picked)` (Wind's), `ForUnitPicking(picked)` (Levitate's and Drop's unit pick), `ForChargePicking()` (a Draw's Charged pick, §9.7), `ForChain(caster, jumps, state)` (`Then may jump to: Ash-Kin Marauder,
  Crag Hound`), `ForArea(SpellArea)` (`radius 1 around the cell`, `cone of
  radius 3 toward the cell`), `ForArea(Unit caster, AbilityDefinition spell, AreaPreview, IReadOnlyBattleState)` (`Flashpoint reaches 2:`, then one line
  per unit — `Ash-Kin Marauder: Hit 55% · Graze 20%`, `Vanguard (ally!): …`, `Stone Wall (object): no roll` —, `5–14 dmg
  (Graze: half)`, the conditions a Hit gives, `Gain up to 4 Heat (one per unit Hit)`), `ForPoolChange(PoolChange)`.

## Notes
- Ability/End Turn/inventory buttons use `FocusMode = None` so Space always means End Turn.
- Opaque HUD: the project theme `content/themes/hud_theme.tres` (`gui/theme/custom`) gives `Panel`, `PanelContainer`,
  `PopupMenu`, `PopupPanel` and the built-in hover tooltips (`TooltipPanel`) solid backgrounds; panels with their own
  style (party panel, turn portraits, dice cards, inventory) are solid too. Only `CombatLog.tscn` overrides it with a
  translucent panel, so the board shows through the log.
- Text filtering: the project draws with nearest filtering (pixel art). `Hud.tscn`'s `Root` and `Tooltip` (and the main
  menu) use linear instead, so text drawn at a non-whole scale (a window other than 1920×1080) doesn't lose rows of
  pixels such as the tails of g, y, p. Pixel-art pictures set `TextureFilter = Nearest` themselves so they stay sharp:
  portraits (`TurnPortrait`), action bar icons and icon buttons, party panel buttons, reaction options, and the item
  icons of the loot, shop and trade lists. Buttons with text and an icon (inventory rows) stay linear for the text.
- Inside a `Control`, `TooltipText` means the control's own property — write `Crpg.Game.UI.TooltipText` there.
- Layout: party panel top-left (portraits and party buttons; the inventory opens right of it), combat turn order top-center, unit sheet centered (right click), log right, action bar bottom-center, dice tray center, end screen on top.
- `CombatLogText` logs each initiative `DiceRolled` (`Initiative · Emberwarden: d20 14 + 3 = 17`) and each damage roll
  (damage, collision, overload) under its outcome line's action (`  Damage (fire): 2d6 (3, 4) + 2 = 9`, `(minimum)` when the
  minimum damage on hit raised it), then `BattleStarted` as
  `Turn order: …`; other `DiceRolled` (attack, healing, mana, absorb) give null (their outcome lines carry the numbers).
