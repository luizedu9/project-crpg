using Crpg.Core.Grid;
using Crpg.Game.Presentation.Board;
using Godot;

namespace Crpg.Game.Input;

/// <summary>
/// Turns raw mouse/keyboard input into intent signals (spec §4 controls). Knows cells, not rules: the battle side
/// decides what an intent means. Uses <c>_UnhandledInput</c>, so clicks on HUD controls never reach the board.
/// </summary>
public partial class BattleInput : Node2D
{
    private const int AbilityHotkeyCount = 9;
    private GridLayout? _layout;

    /// <summary>The mouse moved to another cell (or the camera moved under it).</summary>
    [Signal] public delegate void CellHoveredEventHandler(Vector2I cell);

    /// <summary>Left click on a cell.</summary>
    [Signal] public delegate void CellClickedEventHandler(Vector2I cell);

    /// <summary>Number key 1–9 pressed; <paramref name="index"/> is 0-based.</summary>
    [Signal] public delegate void AbilityHotkeyEventHandler(int index);

    /// <summary>Right click or Esc.</summary>
    [Signal] public delegate void CancelRequestedEventHandler();

    /// <summary>Space pressed.</summary>
    [Signal] public delegate void EndTurnRequestedEventHandler();

    /// <summary>I pressed (open/close the inventory).</summary>
    [Signal] public delegate void InventoryToggledEventHandler();

    /// <summary>Cell currently under the mouse; null before <see cref="Initialize"/>.</summary>
    public GridPos? HoveredCell { get; private set; }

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

        var cell = _layout.WorldToCell(GetGlobalMousePosition());
        if (cell != HoveredCell)
        {
            HoveredCell = cell;
            EmitSignal(SignalName.CellHovered, new Vector2I(cell.X, cell.Y));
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

    private bool TryEmit(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
                var cell = _layout!.WorldToCell(GetGlobalMousePosition());
                EmitSignal(SignalName.CellClicked, new Vector2I(cell.X, cell.Y));
                return true;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }:
                EmitSignal(SignalName.CancelRequested);
                return true;
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space }:
                EmitSignal(SignalName.EndTurnRequested);
                return true;
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.I }:
                EmitSignal(SignalName.InventoryToggled);
                return true;
            case InputEventKey { Pressed: true, Echo: false } key
                when key.Keycode >= Key.Key1 && key.Keycode < Key.Key1 + AbilityHotkeyCount:
                EmitSignal(SignalName.AbilityHotkey, (int)(key.Keycode - Key.Key1));
                return true;
            default:
                return false;
        }
    }
}
