# game/UI

**Purpose:** HUD scenes. M4: action bar and hover tooltip; M5 adds turn order bar, unit panel, combat log, end screen.
**Depends on:** `Crpg.Core.Battle`, `Crpg.Core.Units`, Godot
**Used by:** `game/Battle`
**Rules:** Godot 4 API only. Layout with containers/anchors (no absolute positions). UI → controller via signals.
Shows values computed by Core; never computes rules.

## Files

### `Hud.cs` — `partial class Hud : CanvasLayer` (scene `Hud.tscn`)
- `[Export] ActionBar ActionBar`, `[Export] TargetTooltip Tooltip`

### `ActionBar.cs` — `partial class ActionBar : PanelContainer` (scene `ActionBar.tscn`)
- Signals: `AbilitySelected(int index)`, `EndTurnPressed()`
- `[Export] HBoxContainer AbilityButtons`, `[Export] Label StatusLabel`, `[Export] Button EndTurnButton`
- `void ShowTurn(string status, IReadOnlyList<(string Label, bool Enabled)> abilities)` — rebuilds buttons ("1  Slash", …).
- `void SetSelected(int? index)`, `void SetInteractive(bool interactive)`

### `TargetTooltip.cs` — `partial class TargetTooltip : PanelContainer` (scene `TargetTooltip.tscn`)
Follows the mouse; ignores mouse input.
- `[Export] Label TextLabel`, `[Export] Vector2 MouseOffset`
- `void ShowText(string text)` (empty hides), `void HideText()`

### `TooltipText.cs` — static class `TooltipText`
- `string ForUnit(Unit unit)` — name, HP, AC.
- `string ForMove(int cost, int remaining)` — `Move 4 / 6`.
- `string ForAttack(Unit target, AbilityPreview preview)` — `Hit 70% · 4–9 dmg`, or the refusal reason.
- `string ForResources(Unit unit)` — action bar status.
- `string ForReason(ValidationReason reason)` — text for every reason; throws on unknown values.

## Notes
Buttons use `FocusMode = None` so Space always means End Turn instead of re-pressing a focused button.
