using Crpg.Core.Grid;
using Crpg.Game.Presentation.Board;
using Godot;

namespace Crpg.Game.Input;

/// <summary>
/// Turns raw mouse/keyboard input into intent signals (PROJECT_SPEC §5 controls; abilities are chosen by clicking the action bar only). Knows cells, not rules: the battle side
/// decides what an intent means. Uses <c>_UnhandledInput</c>, so clicks on HUD controls never reach the board.
/// </summary>
public partial class BattleInput : Node2D
{
    private GridLayout? _layout;

    /// <summary>
    /// The mouse moved to another cell (or the camera moved under it), or onto / off a HUD control; read
    /// <see cref="HoveredCell"/> (the argument is <c>(-1, -1)</c> while over the HUD).
    /// </summary>
    [Signal] public delegate void CellHoveredEventHandler(Vector2I cell);

    /// <summary>Left click on a cell.</summary>
    [Signal] public delegate void CellClickedEventHandler(Vector2I cell);

    /// <summary>Esc, or a right click that <see cref="Inspect"/> did not take.</summary>
    [Signal] public delegate void CancelRequestedEventHandler();

    /// <summary>Space pressed.</summary>
    [Signal] public delegate void EndTurnRequestedEventHandler();

    /// <summary>Tab pressed (exploration: the next party member leads).</summary>
    [Signal] public delegate void LeaderCycleRequestedEventHandler();

    /// <summary>I pressed (open/close the inventory).</summary>
    [Signal] public delegate void InventoryToggledEventHandler();

    /// <summary>L pressed (exploration: open/close the loot window, Rulebook §8.6).</summary>
    [Signal] public delegate void LootToggledEventHandler();

    /// <summary>T pressed (exploration: open/close the trade window, Rulebook §8.1).</summary>
    [Signal] public delegate void TradeToggledEventHandler();

    /// <summary>C pressed (outside combat: enter / leave stealth, Rulebook §18).</summary>
    [Signal] public delegate void StealthToggledEventHandler();

    /// <summary>
    /// Cell currently under the mouse; null before <see cref="Initialize"/> and while the mouse is over a HUD control
    /// (a panel, button or popup that takes the mouse), so nothing behind the HUD is previewed.
    /// </summary>
    public GridPos? HoveredCell { get; private set; }

    /// <summary>
    /// Asked first on a right click with the cell under the mouse (the HUD opens a unit's sheet); returning true takes
    /// the click, false (or null) makes it a cancel.
    /// </summary>
    public Func<GridPos, bool>? Inspect { get; set; }

    /// <summary>Converts a signal cell back to a <see cref="GridPos"/>.</summary>
    public static GridPos ToGridPos(Vector2I cell) => new(cell.X, cell.Y);

    /// <summary>Starts tracking the mouse with <paramref name="layout"/>.</summary>
    public void Initialize(GridLayout layout) => _layout = layout;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (_layout is null)
        {
            return;
        }

        GridPos? cell = IsOverHud() ? null : _layout.WorldToCell(GetGlobalMousePosition());
        if (cell != HoveredCell)
        {
            HoveredCell = cell;
            EmitSignal(SignalName.CellHovered, cell is { } c ? new Vector2I(c.X, c.Y) : new Vector2I(-1, -1));
        }
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_layout is null || !TryEmit(@event))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    /// <summary>
    /// True while a HUD control that takes the mouse is under it. Full-screen layers (the HUD root, the dice tray, the
    /// hover tooltip) ignore the mouse, so only real panels and buttons count.
    /// </summary>
    private bool IsOverHud() => GetViewport().GuiGetHoveredControl() is not null;

    private bool TryEmit(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
                var cell = _layout!.WorldToCell(GetGlobalMousePosition());
                EmitSignal(SignalName.CellClicked, new Vector2I(cell.X, cell.Y));
                return true;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
                if (Inspect?.Invoke(_layout!.WorldToCell(GetGlobalMousePosition())) != true)
                {
                    EmitSignal(SignalName.CancelRequested);
                }

                return true;
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }:
                EmitSignal(SignalName.CancelRequested);
                return true;
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space }:
                EmitSignal(SignalName.EndTurnRequested);
                return true;
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Tab }:
                EmitSignal(SignalName.LeaderCycleRequested);
                return true;
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.I }:
                EmitSignal(SignalName.InventoryToggled);
                return true;
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.L }:
                EmitSignal(SignalName.LootToggled);
                return true;
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.T }:
                EmitSignal(SignalName.TradeToggled);
                return true;
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.C }:
                EmitSignal(SignalName.StealthToggled);
                return true;
            default:
                return false;
        }
    }
}
