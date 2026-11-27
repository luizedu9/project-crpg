using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>
/// Placeholder visuals for ground states and area effects (Rulebook §4.9), drawn by code over the terrain and under the
/// highlights: water (blue with ripples), ice (pale cyan with cracks), rubble (brown stones), oil (dark sheen), burning
/// (flickering orange), steam (white puffs), smoke (grey puffs), darkness (a dark veil). Shows what it is given (the
/// start state, then battle events); decides nothing.
/// </summary>
public partial class GroundLayer : Node2D
{
    private readonly Dictionary<GroundState, HashSet<GridPos>> _ground = Enum.GetValues<GroundState>()
        .ToDictionary(k => k, _ => new HashSet<GridPos>());

    private readonly Dictionary<AreaEffect, HashSet<GridPos>> _effects = Enum.GetValues<AreaEffect>()
        .ToDictionary(k => k, _ => new HashSet<GridPos>());

    private GridLayout? _layout;
    private float _time;

    /// <summary>Water fill.</summary>
    [Export] public Color WaterColor { get; set; } = new(0.2f, 0.45f, 0.85f, 0.45f);

    /// <summary>Ripple line color.</summary>
    [Export] public Color RippleColor { get; set; } = new(0.75f, 0.9f, 1f, 0.35f);

    /// <summary>Ice fill.</summary>
    [Export] public Color IceColor { get; set; } = new(0.75f, 0.92f, 1f, 0.6f);

    /// <summary>Rubble stones.</summary>
    [Export] public Color RubbleColor { get; set; } = new(0.45f, 0.36f, 0.28f, 0.85f);

    /// <summary>Oil sheen.</summary>
    [Export] public Color OilColor { get; set; } = new(0.12f, 0.08f, 0.16f, 0.6f);

    /// <summary>Fire.</summary>
    [Export] public Color FireColor { get; set; } = new(1f, 0.45f, 0.1f, 0.6f);

    /// <summary>Steam puff color.</summary>
    [Export] public Color SteamColor { get; set; } = new(0.92f, 0.94f, 0.96f, 0.7f);

    /// <summary>Smoke puff color.</summary>
    [Export] public Color SmokeColor { get; set; } = new(0.35f, 0.35f, 0.38f, 0.75f);

    /// <summary>Darkness veil.</summary>
    [Export] public Color DarknessColor { get; set; } = new(0.02f, 0.02f, 0.06f, 0.65f);

    /// <summary>Uses <paramref name="layout"/> to place cells.</summary>
    public void Initialize(GridLayout layout) => _layout = layout;

    /// <summary>Shows exactly the ground states and area effects of <paramref name="state"/>.</summary>
    public void SetAll(IReadOnlyBattleState state)
    {
        foreach (var (kind, cells) in _ground)
        {
            cells.Clear();
            cells.UnionWith(state.Ground.CellsWith(kind));
        }

        foreach (var (effect, cells) in _effects)
        {
            cells.Clear();
            cells.UnionWith(state.AreaEffects.CellsWith(effect));
        }

        QueueRedraw();
    }

    /// <summary>Applies a ground change: <paramref name="added"/> get <paramref name="kind"/>, <paramref name="removed"/> lose it.</summary>
    public void ChangeGround(GroundState kind, IEnumerable<GridPos> added, IEnumerable<GridPos> removed)
    {
        _ground[kind].ExceptWith(removed);
        _ground[kind].UnionWith(added);
        QueueRedraw();
    }

    /// <summary>Applies an area-effect change.</summary>
    public void ChangeEffect(AreaEffect effect, IEnumerable<GridPos> added, IEnumerable<GridPos> removed)
    {
        _effects[effect].ExceptWith(removed);
        _effects[effect].UnionWith(added);
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (_ground.Values.Any(c => c.Count > 0) || _effects.Values.Any(c => c.Count > 0))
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
        foreach (var cell in _ground[GroundState.Water])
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

        foreach (var cell in _ground[GroundState.Ice])
        {
            var center = _layout.CellCenter(cell);
            DrawRect(new Rect2(center - (size / 2f), size), IceColor);
            DrawLine(center - (size * 0.3f), center + new Vector2(size.X * 0.1f, 0), Colors.White, 1.5f);
            DrawLine(center + new Vector2(size.X * 0.1f, 0), center + new Vector2(size.X * 0.3f, size.Y * 0.25f), Colors.White, 1.5f);
        }

        foreach (var cell in _ground[GroundState.Rubble])
        {
            var center = _layout.CellCenter(cell);
            for (var i = 0; i < 5; i++)
            {
                var offset = new Vector2(((i * 37) % 7) - 3, ((i * 53) % 7) - 3) * size.X * 0.1f;
                DrawCircle(center + offset, size.X * (0.07f + (i % 2 * 0.03f)), RubbleColor);
            }
        }

        foreach (var cell in _ground[GroundState.Oil])
        {
            var center = _layout.CellCenter(cell);
            DrawRect(new Rect2(center - (size / 2f), size), OilColor);
            var shine = new Color(0.6f, 0.4f, 0.8f, 0.25f + (0.1f * Mathf.Sin((_time * 2f) + cell.X)));
            DrawCircle(center + new Vector2(size.X * 0.15f, -size.Y * 0.15f), size.X * 0.12f, shine);
        }

        foreach (var cell in _ground[GroundState.Burning])
        {
            var center = _layout.CellCenter(cell);
            var flicker = 0.75f + (0.25f * Mathf.Sin((_time * 9f) + (cell.X * 3) + cell.Y));
            DrawRect(new Rect2(center - (size / 2f), size), FireColor with { A = FireColor.A * flicker });
            DrawCircle(center + new Vector2(0, size.Y * 0.1f), size.X * 0.2f * flicker, new Color(1f, 0.85f, 0.3f, 0.7f));
        }

        Puffs(_effects[AreaEffect.Steam], SteamColor, 0.4f);
        Puffs(_effects[AreaEffect.Smoke], SmokeColor, 0.25f);
        foreach (var cell in _effects[AreaEffect.Darkness])
        {
            var center = _layout.CellCenter(cell);
            DrawRect(new Rect2(center - (size / 2f), size), DarknessColor);
        }
    }

    private void Puffs(IEnumerable<GridPos> cells, Color color, float speed)
    {
        var size = _layout!.CellSize;
        foreach (var cell in cells)
        {
            var center = _layout.CellCenter(cell);
            for (var i = 0; i < 5; i++)
            {
                var angle = (Mathf.Tau * i / 5f) + (_time * speed) + cell.X;
                var drift = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * size.X * 0.22f;
                DrawCircle(center + drift, size.X * 0.22f, color);
            }
        }
    }
}
