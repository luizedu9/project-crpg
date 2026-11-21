# game/UI

**Purpose:** Battle HUD: action bar, hover tooltip, turn order bar, unit panel, combat log, end screen.
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Units`, Godot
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
- Signals: `AbilitySelected(int index)`, `EndTurnPressed()`
- `[Export] HBoxContainer AbilityButtons`, `[Export] Label StatusLabel`, `[Export] Button EndTurnButton`
- `void ShowTurn(string status, IReadOnlyList<(string Label, bool Enabled)> abilities)`, `void SetSelected(int? index)`, `void SetInteractive(bool interactive)`

### `TargetTooltip.cs` — `partial class TargetTooltip : PanelContainer` (scene `TargetTooltip.tscn`)
Follows the mouse; ignores mouse input.
- `[Export] Label TextLabel`, `[Export] Vector2 MouseOffset`
- `void ShowText(string text)` (empty hides), `void HideText()`

### `TurnOrderBar.cs` — `partial class TurnOrderBar : PanelContainer` (scene `TurnOrderBar.tscn`)
- `[Export] HBoxContainer Row`, `Color PlayerColor`, `Color EnemyColor`, `float InactiveAlpha`
- `void Initialize(IReadOnlyBattleState state)`
- `void OnBattleEvent(IBattleEvent battleEvent)` — builds on `BattleStarted`, highlights on `TurnStarted`, removes on `UnitDefeated`.

### `UnitPanel.cs` — `partial class UnitPanel : PanelContainer` (scene `UnitPanel.tscn`)
- `[Export] Label Stats`
- `void ShowUnit(Unit? unit)` — name, faction, HP, AC, speed, move/action left, abilities; null hides.

### `CombatLog.cs` — `partial class CombatLog : PanelContainer` (scene `CombatLog.tscn`)
- `[Export] RichTextLabel Lines`, `[Export] int MaxLines`
- `void Append(string line)` — plain text; trims oldest lines.

### `CombatLogText.cs` — static class `CombatLogText`
- `string? Describe(IBattleEvent battleEvent, IReadOnlyBattleState state)` — one line per event (`d20 15 + 5 = 20 vs AC 12: hit`); null for `TurnEnded`.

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
- `ForUnit(Unit)`, `ForMove(int cost, int remaining)`, `ForAttack(Unit target, AbilityPreview)`, `ForResources(Unit)`,
  `ForReason(ValidationReason)` (throws on unknown values).

## Notes
- Ability/End Turn/inventory buttons use `FocusMode = None` so Space always means End Turn.
- Inside a `Control`, `TooltipText` means the control's own property — write `Crpg.Game.UI.TooltipText` there.
- Layout: unit panel top-left, turn order top-center, log right, action bar bottom-center, end screen on top.
