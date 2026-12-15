using Crpg.Core.Grid;
using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>
/// The open exits of a campaign map (Rulebook §18): a softly pulsing golden glow with a bright rim on each exit cell, so
/// the way on reads from afar. Computes nothing; the battle side gives the cells.
/// </summary>
public partial class ExitLayer : Node2D
{
    private HashSet<GridPos> _cells = [];
    private GridLayout? _layout;
    private float _time;

    /// <summary>The glow's colour (its alpha pulses).</summary>
    [Export] public Color GlowColor { get; set; } = new(1f, 0.835f, 0.063f, 0.32f);

    /// <summary>The rim's colour.</summary>
    [Export] public Color RimColor { get; set; } = new(1f, 0.918f, 0.29f, 0.9f);

    /// <summary>Seconds per pulse.</summary>
    [Export] public float PulseSeconds { get; set; } = 1.6f;

    /// <summary>Uses <paramref name="layout"/> for cell rectangles.</summary>
    public void Initialize(GridLayout layout) => _layout = layout;

    /// <summary>Glows exactly <paramref name="cells"/>; empty hides them all.</summary>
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
    public override void _Process(double delta)
    {
        if (_cells.Count == 0)
        {
            return;
        }

        _time += (float)delta;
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
        var pulse = 0.55f + (0.45f * Mathf.Sin(_time / PulseSeconds * Mathf.Tau));
        foreach (var cell in _cells)
        {
            var rect = new Rect2(_layout.CellCenter(cell) - (size / 2), size);
            DrawRect(rect, GlowColor with { A = GlowColor.A * pulse });
            DrawRect(rect.Grow(-3), RimColor with { A = RimColor.A * (0.5f + (0.5f * pulse)) }, filled: false, width: 2f);
        }
    }
}
