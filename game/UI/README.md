# game/UI

**Purpose:** Battle HUD: action bar, hover tooltip, turn order bar, unit panel, combat log, end screen.
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Units`, `Crpg.Core.Magic`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Layout with containers/anchors (no absolute positions). UI → controller via signals.
Shows values computed by Core; never computes rules. Event-driven widgets update from events, not Core state.

## Files

### `Hud.cs` — `partial class Hud : CanvasLayer` (scene `Hud.tscn`)
- `[Export] ActionBar ActionBar`, `TargetTooltip Tooltip`, `TurnOrderBar TurnOrderBar`, `UnitPanel UnitPanel`, `CombatLog CombatLog`,
  `EndScreen EndScreen`, `InventoryPanel Inventory`
- `void Initialize(IReadOnlyBattleState state)` — name/stat lookups.
- `void OnBattleEvent(IBattleEvent battleEvent)` — subscribe to `EventPlayer.EventStarting`; feeds turn order bar and log.
- `void RefreshActiveUnit()` — unit panel shows the active unit (call after presenting).
- `void ShowResult(bool victory, int round)` — disables controls, shows the end screen.

### `ActionBar.cs` — `partial class ActionBar : PanelContainer` (scene `ActionBar.tscn`)
**Click only** (MAGIC_SPEC §9): no number keys; Space stays the End Turn shortcut.
- Signals: `AbilitySelected(int index)` (index into `Unit.Abilities`), `EndTurnPressed()`
- `[Export] HBoxContainer AbilityButtons`, `[Export] Label StatusLabel`, `[Export] Button EndTurnButton`
- `void ShowTurn(string status, IReadOnlyList<ActionGroup> groups)` — one titled column per non-empty group
  (Weapon | Kinetic | Thermal); `void SetSelected(int? index)`, `void SetInteractive(bool interactive)`
- `sealed record ActionGroup(string Title, IReadOnlyList<ActionButton> Actions)`
- `sealed record ActionButton(int AbilityIndex, string Label, string Detail, bool Enabled, string Tooltip)` — `Detail` is
  the damage/range line or the cost that would be paid now ("4 kin", "2 mana"); a disabled button's `Tooltip` says why.

### `TargetTooltip.cs` — `partial class TargetTooltip : PanelContainer` (scene `TargetTooltip.tscn`)
Follows the mouse; ignores mouse input.
- `[Export] Label TextLabel`, `[Export] Vector2 MouseOffset`
- `void ShowText(string text)` (empty hides), `void HideText()`

### `TurnOrderBar.cs` — `partial class TurnOrderBar : PanelContainer` (scene `TurnOrderBar.tscn`)
- `[Export] HBoxContainer Row`, `Color PlayerColor`, `Color EnemyColor`, `float InactiveAlpha`
- `void Initialize(IReadOnlyBattleState state)`
- `void OnBattleEvent(IBattleEvent battleEvent)` — builds on `BattleStarted`, highlights on `TurnStarted`, removes on `UnitDefeated`.

### `UnitPanel.cs` — `partial class UnitPanel : PanelContainer` (scene `UnitPanel.tscn`)
- `[Export] Label Stats`, `[Export] VBoxContainer Bars` (three `ResourceBar`s created in `_Ready`)
- `void ShowUnit(Unit? unit)` — name, faction, HP, AC (melee / ranged), speed, mass, attributes, move/action left, weapon, conditions; Mana (hidden when max 0),
  Kinetic and Thermal bars; null hides.

### `ResourceBar.cs` — `partial class ResourceBar : Control` (code-only)
- `void SetPool(string title, ResourcePool pool, Color fill)` — label, bar and number; a pool spanning zero (thermal) is
  centered: cold blue to the left, heat red to the right.

### `CombatLog.cs` — `partial class CombatLog : PanelContainer` (scene `CombatLog.tscn`)
- `[Export] RichTextLabel Lines`, `[Export] int MaxLines`
- `void Append(string line)` — plain text; trims oldest lines.

### `CombatLogText.cs` — static class `CombatLogText`
- `string? Describe(IBattleEvent battleEvent, IReadOnlyBattleState state)` — one line per event (`d20 11 + 3 = 14 vs AC 13 (11 + 2 ranged): hit`;
  spells: `Archer casts Fire Bolt`, `d20 14 vs AC 12: hit`, `Archer −2 heat (thermal -2)`, `Goblin is pushed 1 cell, hits an obstacle`);
  conditions: `Goblin's body overloads (thermal +5 → 0)`, `Goblin is Overheated for 2 turns (…)`, `Goblin is no longer Overheated`;
  null for `TurnEnded` and for walking gains / turn-end decay.

### `EndScreen.cs` — `partial class EndScreen : Control` (scene `EndScreen.tscn`)
- Signal: `RestartRequested()`
- `[Export] Label TitleLabel`, `Label DetailLabel`, `Button RestartButton`
- `void ShowResult(bool victory, int round)` — full-screen dimmed overlay; blocks board input.

### `InventoryPanel.cs` — `partial class InventoryPanel : PanelContainer` (scene `InventoryPanel.tscn`)
The acting hero's inventory (§3.12), opened with I during the player's own turn only.
- Signals: `WeaponSelected(string weaponId)`, `CloseRequested()`
- `[Export] Label TitleLabel`, `VBoxContainer Rows`, `Button CloseButton`; `bool IsOpen`
- `void ShowInventory(Unit unit, Func<string, Texture2D?> spriteFor)` — one row per carried weapon: sprite, name, abilities;
  the equipped one is marked and disabled. `void Close()`

### `TooltipText.cs` — static class `TooltipText`
- `ForAbility(AbilityDefinition)` — `Throw: ranged 1–6, +5, 1d6+3 (thrown, weapon lost)`.
- `ForUnit(Unit)` (with AC breakdown, attributes, thermal and conditions), `ForArmor(Unit)` (`AC 12 (melee 13 · ranged 14)`),
  `ForAttributes(Unit)` (`MIG 3 · FIN 3 · INT 0 · RES 2`), `ForConditions(Unit)` (`Overheated (2 turns): …`), `ForThermal(int)`, `ForMove(int cost, int remaining)`,
  `ForAttack(Unit target, AbilityPreview)` (hit chance or "No roll", damage, spell cost, target thermal), `ForResources(Unit)`,
  `ForReason(ValidationReason)` (throws on unknown values; "Not enough resources", "Too cold to give heat", "Too hot to give cold").
- Spells: `ForSpell(AbilityDefinition)` (full description; `ForAbility` delegates to it), `ForCost(CostPlan)` ("2 heat",
  "4 mana", or the refusal), `ForCostOptions(EnergyCost)` ("4 kinetic, otherwise 2 mana"), `ForPoolChange(PoolChange)`.

## Notes
- Ability/End Turn/inventory buttons use `FocusMode = None` so Space always means End Turn.
- Inside a `Control`, `TooltipText` means the control's own property — write `Crpg.Game.UI.TooltipText` there.
- Layout: unit panel top-left, turn order top-center, log right, action bar bottom-center, end screen on top.
