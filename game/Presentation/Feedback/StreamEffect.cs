using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// Motes flow along wavy paths from the caster to the target (or back with <see cref="Reverse"/>), then flash where they
/// arrive. When caster and target are the same cell, the motes gather in from all around it.
/// </summary>
public partial class StreamEffect : SpellEffect
{
    private readonly List<Mote> _motes = [];
    private Vector2 _end;
    private float _flash;

    /// <summary>Number of motes.</summary>
    [Export] public int Count { get; set; } = 14;

    /// <summary>Seconds a mote takes to arrive.</summary>
    [Export] public float TravelSeconds { get; set; } = 0.35f;

    /// <summary>Seconds over which the motes set off.</summary>
    [Export] public float SpreadSeconds { get; set; } = 0.2f;

    /// <summary>Sideways wobble in pixels.</summary>
    [Export] public float Wobble { get; set; } = 10f;

    /// <summary>Flow from the target to the caster instead.</summary>
    [Export] public bool Reverse { get; set; }

    /// <summary>Mote size in pixels.</summary>
    [Export] public float MoteSize { get; set; } = 2.5f;

    /// <summary>Height of the arc the motes follow (droplets thrown over).</summary>
    [Export] public float ArcHeight { get; set; }

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        var (start, end) = Reverse ? (to, from) : (from, to);
        _end = end;
        var gather = start.DistanceTo(end) < 4f;
        for (var i = 0; i < Count; i++)
        {
            var origin = gather ? end + (AnyDirection() * CellSize * Random.RandfRange(0.7f, 1.2f)) : start;
            _motes.Add(new Mote(origin, Random.RandfRange(0f, SpreadSeconds), Random.RandfRange(-Wobble, Wobble),
                Random.RandfRange(1.5f, 3.5f), Random.Randf() < 0.35f));
        }

        await WaitAsync(TravelSeconds + (SpreadSeconds * 0.6f));
        var flash = CreateTween();
        flash.TweenMethod(Callable.From<float>(f => _flash = f), 1f, 0f, 0.3f);
        for (var i = 0; i < 8; i++)
        {
            var direction = AnyDirection();
            Sparks.Add(_end, direction * Random.RandfRange(30f, 80f), 0.35f, 2f, AccentColor, 0f, 3f);
        }

        FinishLater(SpreadSeconds);
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        foreach (var m in _motes)
        {
            var t = (Elapsed - m.Delay) / TravelSeconds;
            if (t is < 0f or > 1f)
            {
                continue;
            }

            var eased = t * t * (3f - (2f * t));
            var d = _end - m.Origin;
            var normal = d.LengthSquared() > 0.1f ? d.Orthogonal().Normalized() : Vector2.Up;
            var at = m.Origin.Lerp(_end, eased) + (normal * m.Offset * Mathf.Sin(t * Mathf.Pi * m.Turns))
                + new Vector2(0, -ArcHeight * 4f * t * (1f - t));
            var color = m.Accent ? Accent(1f) : Main(1f);
            DrawCircle(at, MoteSize * 2f, color with { A = color.A * 0.25f });
            DrawCircle(at, MoteSize, color);
        }

        if (_flash > 0f)
        {
            DrawCircle(_end, 18f * (1.2f - _flash), Main(0.35f * _flash));
            DrawArc(_end, 22f * (1.2f - _flash), 0, Mathf.Tau, 24, Accent(_flash), 2f, antialiased: true);
        }
    }

    private readonly record struct Mote(Vector2 Origin, float Delay, float Offset, float Turns, bool Accent);
}
