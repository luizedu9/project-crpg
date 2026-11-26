using Crpg.Core.Grid;
using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>
/// Water on the ground (Flow, Rulebook §4.9): a translucent blue tile with a slow ripple on every wet cell, and steam
/// (Rulebook §4.9) as drifting white puffs, drawn by code over the terrain and under the highlights. Shows what it is given
/// (the start state, then battle events); decides nothing.
/// </summary>
public partial class WaterLayer : Node2D
{
    private readonly HashSet<GridPos> _water = [];
    private readonly HashSet<GridPos> _steam = [];
    private GridLayout? _layout;
    private float _time;

    /// <summary>Water fill.</summary>
    [Export] public Color WaterColor { get; set; } = new(0.2f, 0.45f, 0.85f, 0.45f);

    /// <summary>Ripple line color.</summary>
    [Export] public Color RippleColor { get; set; } = new(0.75f, 0.9f, 1f, 0.35f);

    /// <summary>Steam puff color.</summary>
    [Export] public Color SteamColor { get; set; } = new(0.92f, 0.94f, 0.96f, 0.7f);

    /// <summary>Uses <paramref name="layout"/> to place cells.</summary>
    public void Initialize(GridLayout layout) => _layout = layout;

    /// <summary>Shows exactly <paramref name="cells"/> as wet.</summary>
    public void SetWater(IEnumerable<GridPos> cells)
    {
        _water.Clear();
        _water.UnionWith(cells);
        QueueRedraw();
    }

    /// <summary>Applies a water change: <paramref name="added"/> become wet, <paramref name="removed"/> dry.</summary>
    public void ChangeWater(IEnumerable<GridPos> added, IEnumerable<GridPos> removed)
    {
        _water.ExceptWith(removed);
        _water.UnionWith(added);
        QueueRedraw();
    }

    /// <summary>Applies a steam change: <paramref name="added"/> get steam, <paramref name="removed"/> clear.</summary>
    public void ChangeSteam(IEnumerable<GridPos> added, IEnumerable<GridPos> removed)
    {
        _steam.ExceptWith(removed);
        _steam.UnionWith(added);
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (_water.Count > 0 || _steam.Count > 0)
        {
            _time += (float)delta;
            QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (_layout is null)
        {
            return;
        }

        var size = _layout.CellSize;
        foreach (var cell in _water)
        {
            var center = _layout.CellCenter(cell);
            DrawRect(new Rect2(center - (size / 2f), size), WaterColor);
            var phase = (_time * 1.2f) + ((cell.X + cell.Y) * 0.7f);
            for (var i = 0; i < 2; i++)
            {
                var y = center.Y + ((i - 0.5f) * size.Y * 0.35f) + (Mathf.Sin(phase + i) * size.Y * 0.05f);
                var half = size.X * 0.28f;
                DrawLine(new Vector2(center.X - half, y), new Vector2(center.X + half, y), RippleColor, 2f, antialiased: true);
            }
        }

        foreach (var cell in _steam)
        {
            var center = _layout.CellCenter(cell);
            for (var i = 0; i < 5; i++)
            {
                var angle = (Mathf.Tau * i / 5f) + (_time * 0.4f) + cell.X;
                var drift = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * size.X * 0.22f;
                DrawCircle(center + drift, size.X * 0.22f, SteamColor);
            }
        }
    }
}
