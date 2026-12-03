# game/Input

**Purpose:** Turns mouse/keyboard input into intent signals and defines the targeting modes (PROJECT_SPEC §5).
**Depends on:** `Crpg.Core.Grid`, `game/Presentation/Board` (`GridLayout`), Godot
**Used by:** `game/Battle` (`PlayerTurnController`, `BattleController`)
**Rules:** Godot 4 API only. Knows cells, not rules — never builds or executes commands. Board input goes through
`_UnhandledInput`, so HUD controls consume their own clicks first.

## Files

### `BattleInput.cs` — `partial class BattleInput : Node2D`
- Signals: `CellHovered(Vector2I cell)`, `CellClicked(Vector2I cell)` (left click),
  `CancelRequested()` (Esc, or a right click `Inspect` did not take), `EndTurnRequested()` (Space), `InventoryToggled()` (I), `LootToggled()` (L; exploration, the loot window), `TradeToggled()` (T; exploration, the trade window), `StealthToggled()` (C; outside combat, the selected hero's stealth — the party's when linked), `LeaderCycleRequested()` (Tab; exploration).
- No ability hotkeys (PROJECT_SPEC §5): abilities and spells are chosen by clicking the action bar.
- `Func<GridPos, bool>? Inspect` — asked first on a right click with the cell under the mouse (`Hud.InspectCell`: a unit's
  sheet); true takes the click, false or null makes it `CancelRequested`.
- `GridPos? HoveredCell` — cell under the mouse (tracked every frame, so camera moves update it); null while the mouse
  is over a HUD control that takes the mouse (`Viewport.GuiGetHoveredControl`), so no path, area or "can't walk there"
  shows behind a panel. `CellHovered` then carries `(-1, -1)`.
- `void Initialize(GridLayout layout)` — starts tracking; nothing is emitted before this.
- `static GridPos ToGridPos(Vector2I cell)`

### `InputMode.cs` — `enum InputMode`
`Idle` (no movement left, nothing selected), `Move` (default while movement remains), `Targeting` (ability selected).

## Notes
Camera keys (WASD, wheel, middle drag) are handled by `Presentation/Board/BoardCamera`. Inside `Crpg.Game.*`,
write `Godot.Input` for Godot's input singleton — `Input` resolves to this namespace.
