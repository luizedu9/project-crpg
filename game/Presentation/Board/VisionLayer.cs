using Crpg.Core.Grid;
using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>
/// The vision cones of the enemies outside combat (EXPLORATION_SPEC §1.3): translucent cells drawn by code over the
/// terrain, under the highlights. Computes nothing; the battle side gives the cells.
/// </summary>
public partial class VisionLayer : Node2D
{
    private readonly List<GridPos> _cells = [];
    private GridLayout? _layout;

    /// <summary>Fill of a seen cell.</summary>
    [Export] public Color ConeColor { get; set; } = new(1f, 0.85f, 0.35f, 0.16f);

    /// <summary>Uses <paramref name="layout"/> for cell rectangles.</summary>
    public void Initialize(GridLayout layout) => _layout = layout;

    /// <summary>Shows exactly <paramref name="cells"/> (cells seen by several enemies are drawn once).</summary>
    public void SetCones(IEnumerable<GridPos> cells)
    {
        _cells.Clear();
        _cells.AddRange(cells.Distinct());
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
        foreach (var cell in _cells)
        {
            DrawRect(new Rect2(_layout.CellCenter(cell) - (size / 2f), size), ConeColor);
        }
    }
}
