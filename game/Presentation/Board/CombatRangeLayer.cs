using Crpg.Core.Grid;
using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>
/// Debug view of a running fight's combat range (PROJECT_SPEC §3.15.4): one area — the union of the outer fighters'
/// ranges — drawn as a faint red fill with a red border on its outside edges only. Computes nothing; the battle side gives
/// the cells.
/// </summary>
public partial class CombatRangeLayer : Node2D
{
    private static readonly (int Dx, int Dy)[] Sides = [(0, -1), (1, 0), (0, 1), (-1, 0)];
    private HashSet<GridPos> _cells = [];
    private GridLayout? _layout;

    /// <summary>Fill of a cell inside the range.</summary>
    [Export] public Color FillColor { get; set; } = new(1f, 0.15f, 0.1f, 0.08f);

    /// <summary>The area's border.</summary>
    [Export] public Color BorderColor { get; set; } = new(1f, 0.2f, 0.15f, 0.9f);

    /// <summary>Border width in pixels.</summary>
    [Export] public float BorderWidth { get; set; } = 3f;

    /// <summary>Uses <paramref name="layout"/> for cell rectangles.</summary>
    public void Initialize(GridLayout layout) => _layout = layout;

    /// <summary>Shows exactly <paramref name="cells"/> as one area; empty hides it.</summary>
    public void SetArea(IEnumerable<GridPos> cells)
    {
        _cells = [.. cells];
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
            var rect = new Rect2(_layout.CellCenter(cell) - (size / 2f), size);
            DrawRect(rect, FillColor);
            foreach (var (dx, dy) in Sides)
            {
                if (_cells.Contains(cell.Offset(dx, dy)))
                {
                    continue; // an inner edge: the area goes on there
                }

                var (from, to) = (dx, dy) switch
                {
                    (0, -1) => (rect.Position, rect.Position + new Vector2(size.X, 0)),
                    (1, 0) => (rect.Position + new Vector2(size.X, 0), rect.End),
                    (0, 1) => (rect.Position + new Vector2(0, size.Y), rect.End),
                    _ => (rect.Position, rect.Position + new Vector2(0, size.Y)),
                };
                DrawLine(from, to, BorderColor, BorderWidth);
            }
        }
    }
}
