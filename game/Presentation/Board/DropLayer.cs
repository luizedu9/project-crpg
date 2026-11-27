using Crpg.Core.Grid;
using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>
/// Placeholder markers for the drops on the ground (Rulebook §8.6): a small sack in the lower-right corner of each cell
/// that holds at least one. Computes nothing; the battle side gives the cells.
/// </summary>
public partial class DropLayer : Node2D
{
    private HashSet<GridPos> _cells = [];
    private GridLayout? _layout;

    /// <summary>The sack's fill.</summary>
    [Export] public Color SackColor { get; set; } = new(0.85f, 0.65f, 0.25f, 0.95f);

    /// <summary>The sack's outline and tie.</summary>
    [Export] public Color OutlineColor { get; set; } = new(0.25f, 0.15f, 0.05f, 1f);

    /// <summary>Uses <paramref name="layout"/> for cell rectangles.</summary>
    public void Initialize(GridLayout layout) => _layout = layout;

    /// <summary>Shows a marker on exactly <paramref name="cells"/>; empty hides them all.</summary>
    public void SetCells(IEnumerable<GridPos> cells)
    {
        var next = cells.ToHashSet();
        if (next.SetEquals(_cells))
        {
            return;
        }

        _cells = next;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (_layout is null)
        {
            return;
        }

        var size = _layout.CellSize;
        var radius = Mathf.Min(size.X, size.Y) * 0.14f;
        foreach (var cell in _cells)
        {
            var center = _layout.CellCenter(cell) + new Vector2(size.X * 0.28f, size.Y * 0.28f);
            DrawCircle(center, radius + 1.5f, OutlineColor);
            DrawCircle(center, radius, SackColor);
            DrawLine(center + new Vector2(-radius * 0.6f, -radius), center + new Vector2(radius * 0.6f, -radius),
                OutlineColor, 2f);
        }
    }
}
