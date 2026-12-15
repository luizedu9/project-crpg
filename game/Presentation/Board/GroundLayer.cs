using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>
/// Placeholder visuals for ground states and area effects (Rulebook §4.9), drawn by code over the terrain and under the
/// highlights: water (blue with ripples), ice (pale cyan with cracks), oil (dark sheen), burning
/// (flickering orange), steam (white puffs), Toxic Clouds (green puffs), darkness (a dark veil). Shows what it is given (the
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
    private IReadOnlyBattleState? _state;

    /// <summary>Water fill.</summary>
    [Export] public Color WaterColor { get; set; } = new(0.137f, 0.471f, 0.863f, 0.45f);

    /// <summary>Ripple line color.</summary>
    [Export] public Color RippleColor { get; set; } = new(0.816f, 0.855f, 0.973f, 0.35f);

    /// <summary>Ice fill.</summary>
    [Export] public Color IceColor { get; set; } = new(0.78f, 0.945f, 0.945f, 0.6f);

    /// <summary>Oil sheen.</summary>
    [Export] public Color OilColor { get; set; } = new(0.059f, 0.098f, 0.176f, 0.6f);

    /// <summary>Fire.</summary>
    [Export] public Color FireColor { get; set; } = new(1f, 0.498f, 0f, 0.6f);

    /// <summary>Steam puff color.</summary>
    [Export] public Color SteamColor { get; set; } = new(0.933f, 0.933f, 0.933f, 0.7f);

    /// <summary>Toxic Cloud puff color (sickly green).</summary>
    [Export] public Color ToxicCloudColor { get; set; } = new(0.451f, 0.784f, 0.02f, 0.6f);

    /// <summary>Darkness veil.</summary>
    [Export] public Color DarknessColor { get; set; } = new(0.067f, 0.067f, 0.067f, 0.65f);

    /// <summary>Electrified cell sparks (Electrify, Rulebook §14).</summary>
    [Export] public Color ElectrifiedColor { get; set; } = new(0.49f, 0.843f, 0.941f, 0.85f);

    /// <summary>Ball Lightning orb (Rulebook §14).</summary>
    [Export] public Color OrbColor { get; set; } = new(0.816f, 0.855f, 0.973f, 0.9f);

    /// <summary>
    /// Warp Field (Rulebook §11): a dark violet tint with a bent line; its side's colour (allies' or enemies') tints the
    /// bend.
    /// </summary>
    [Export] public Color WarpColor { get; set; } = new(0.353f, 0.094f, 0.482f, 0.35f);

    /// <summary>The bend of a Warp Field of the player's side.</summary>
    [Export] public Color WarpAllyColor { get; set; } = new(0.565f, 0.69f, 1f, 0.7f);

    /// <summary>The bend of a Warp Field of the enemy side.</summary>
    [Export] public Color WarpEnemyColor { get; set; } = new(1f, 0.506f, 0.506f, 0.7f);

    /// <summary>A Gravity Well: violet rings.</summary>
    [Export] public Color WellColor { get; set; } = new(0.561f, 0.341f, 0.78f, 0.5f);

    /// <summary>Cyclone (Rulebook §13): pale grey arcs spinning around its centre.</summary>
    [Export] public Color CycloneColor { get; set; } = new(0.8f, 0.8f, 0.8f, 0.55f);

    /// <summary>A weather zone's centre (Rulebook §13): the eye Wind must blow, a ring and a dot in the zone's colour.</summary>
    [Export] public float CentreAlpha { get; set; } = 0.9f;

    /// <summary>Heat Wave: a shimmering orange tint.</summary>
    [Export] public Color HeatWaveColor { get; set; } = new(1f, 0.498f, 0f, 0.25f);

    /// <summary>Tempest: dark grey swirls.</summary>
    [Export] public Color TempestColor { get; set; } = new(0.341f, 0.451f, 0.561f, 0.45f);

    /// <summary>Hush (Rulebook §15): a pale violet tint with slowly fading rings.</summary>
    [Export] public Color HushColor { get; set; } = new(0.745f, 0.725f, 0.98f, 0.4f);

    /// <summary>Slipstream (Rulebook §13): a pale airy tint with gusts streaming across.</summary>
    [Export] public Color SlipstreamColor { get; set; } = new(0.78f, 0.945f, 0.945f, 0.35f);

    /// <summary>Uses <paramref name="layout"/> to place cells.</summary>
    public void Initialize(GridLayout layout) => _layout = layout;

    /// <summary>
    /// Shows exactly the ground states and area effects of <paramref name="state"/>, and from then on the centres of its
    /// weather zones (on cells this layer shows that zone on).
    /// </summary>
    public void SetAll(IReadOnlyBattleState state)
    {
        _state = state;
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

        foreach (var cell in _ground[GroundState.Oil])
        {
            var center = _layout.CellCenter(cell);
            DrawRect(new Rect2(center - (size / 2f), size), OilColor);
            var shine = new Color(0.561f, 0.341f, 0.78f, 0.25f + (0.1f * Mathf.Sin((_time * 2f) + cell.X)));
            DrawCircle(center + new Vector2(size.X * 0.15f, -size.Y * 0.15f), size.X * 0.12f, shine);
        }

        foreach (var cell in _ground[GroundState.Burning])
        {
            var center = _layout.CellCenter(cell);
            var flicker = 0.75f + (0.25f * Mathf.Sin((_time * 9f) + (cell.X * 3) + cell.Y));
            DrawRect(new Rect2(center - (size / 2f), size), FireColor with { A = FireColor.A * flicker });
            DrawCircle(center + new Vector2(0, size.Y * 0.1f), size.X * 0.2f * flicker, new Color(1f, 0.835f, 0.063f, 0.7f));
        }

        Puffs(_effects[AreaEffect.Steam], SteamColor, 0.4f);
        Puffs(_effects[AreaEffect.ToxicCloud], ToxicCloudColor, 0.3f);
        foreach (var cell in _effects[AreaEffect.Darkness])
        {
            var center = _layout.CellCenter(cell);
            DrawRect(new Rect2(center - (size / 2f), size), DarknessColor);
        }

        foreach (var cell in _effects[AreaEffect.Electrified])
        {
            // a zigzag that flickers across the cell
            var center = _layout.CellCenter(cell);
            var phase = Mathf.Sin((_time * 12f) + (cell.X * 5) + (cell.Y * 3));
            var a = center + new Vector2(-size.X * 0.35f, -size.Y * 0.2f * phase);
            var b = center + new Vector2(-size.X * 0.1f, size.Y * 0.2f * phase);
            var c = center + new Vector2(size.X * 0.1f, -size.Y * 0.2f * phase);
            var d = center + new Vector2(size.X * 0.35f, size.Y * 0.2f * phase);
            DrawPolyline([a, b, c, d], ElectrifiedColor with { A = ElectrifiedColor.A * (0.5f + (0.5f * Mathf.Abs(phase))) }, 1.5f);
        }

        foreach (var cell in _effects[AreaEffect.WarpField])
        {
            // a tint and an arc that bends back and forth, like a shot curving through it
            var center = _layout.CellCenter(cell);
            DrawRect(new Rect2(center - (size / 2f), size), WarpColor);
            var bend = Mathf.Sin((_time * 1.5f) + (cell.X * 0.7f) + (cell.Y * 0.4f));
            var color = _state is not null && Warp.Side(_state, cell) is Faction.Enemy ? WarpEnemyColor : WarpAllyColor;
            DrawArc(center + new Vector2(0f, size.Y * 0.6f * bend), size.X * 0.45f, -Mathf.Pi * 0.8f, -Mathf.Pi * 0.2f, 8,
                color, 1.5f);
        }

        foreach (var cell in _effects[AreaEffect.GravityWell])
        {
            var center = _layout.CellCenter(cell);
            var shrink = 1f - (((_time * 0.8f) + (cell.X * 0.13f)) % 1f);
            DrawArc(center, size.X * 0.4f * shrink, 0, Mathf.Tau, 16, WellColor, 1.5f);
        }

        foreach (var cell in _effects[AreaEffect.HeatWave])
        {
            var center = _layout.CellCenter(cell);
            var shimmer = 0.6f + (0.4f * Mathf.Sin((_time * 3f) + cell.X + (cell.Y * 0.7f)));
            DrawRect(new Rect2(center - (size / 2f), size), HeatWaveColor with { A = HeatWaveColor.A * shimmer });
        }

        foreach (var cell in _effects[AreaEffect.Cyclone])
        {
            // two arcs spinning the other way round from Tempest's
            var center = _layout.CellCenter(cell);
            var spin = -((_time * 5f) + (cell.X * 0.5f) + (cell.Y * 0.5f));
            DrawRect(new Rect2(center - (size / 2f), size), CycloneColor with { A = CycloneColor.A * 0.3f });
            DrawArc(center, size.X * 0.35f, spin, spin + 1.6f, 8, CycloneColor, 1.5f);
            DrawArc(center, size.X * 0.2f, spin + Mathf.Pi, spin + Mathf.Pi + 1.6f, 8, CycloneColor, 1.5f);
        }

        foreach (var cell in _effects[AreaEffect.Tempest])
        {
            var center = _layout.CellCenter(cell);
            var spin = (_time * 4f) + cell.X + cell.Y;
            DrawRect(new Rect2(center - (size / 2f), size), TempestColor with { A = TempestColor.A * 0.5f });
            DrawArc(center, size.X * 0.3f, spin, spin + 2f, 8, TempestColor, 1.5f);
        }

        foreach (var cell in _effects[AreaEffect.Slipstream])
        {
            // a faint tint and one gust streaming across the cell
            var center = _layout.CellCenter(cell);
            var gust = ((_time * 1.2f) + (cell.X * 0.29f) + (cell.Y * 0.41f)) % 1f;
            DrawRect(new Rect2(center - (size / 2f), size), SlipstreamColor with { A = SlipstreamColor.A * 0.4f });
            var from = center + new Vector2(size.X * (-0.45f + (0.6f * gust)), size.Y * 0.1f);
            DrawLine(from, from + new Vector2(size.X * 0.3f, -size.Y * 0.05f), SlipstreamColor with
            {
                A = SlipstreamColor.A * 2f * (1f - gust),
            }, 1.5f);
        }

        foreach (var cell in _effects[AreaEffect.Hush])
        {
            var center = _layout.CellCenter(cell);
            var ring = ((_time * 0.5f) + (cell.X * 0.23f) + (cell.Y * 0.37f)) % 1f;
            DrawRect(new Rect2(center - (size / 2f), size), HushColor with { A = HushColor.A * 0.4f });
            DrawArc(center, size.X * (0.1f + (0.3f * ring)), 0f, Mathf.Tau, 16, HushColor with
            {
                A = HushColor.A * (1f - ring),
            }, 1.5f);
        }

        foreach (var cell in _effects[AreaEffect.BallLightning])
        {
            var center = _layout.CellCenter(cell);
            var pulse = 1f + (0.15f * Mathf.Sin(_time * 6f));
            DrawCircle(center, size.X * 0.22f * pulse, OrbColor with { A = 0.35f });
            DrawCircle(center, size.X * 0.12f * pulse, OrbColor);
        }

        if (_state is not null)
        {
            foreach (var (zone, centre) in WeatherCentre.All(_state).Where(z => _effects[z.Zone].Contains(z.Centre)))
            {
                var color = ZoneColor(zone) with { A = CentreAlpha };
                var center = _layout.CellCenter(centre);
                DrawArc(center, size.X * 0.3f, 0f, Mathf.Tau, 20, color, 2f);
                DrawCircle(center, size.X * 0.07f, color);
            }
        }
    }

    private Color ZoneColor(AreaEffect zone) => zone switch
    {
        AreaEffect.Cyclone => CycloneColor,
        AreaEffect.HeatWave => HeatWaveColor,
        AreaEffect.Tempest => TempestColor,
        AreaEffect.Hush => HushColor,
        _ => SlipstreamColor,
    };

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
