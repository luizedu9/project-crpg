using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// Rings that roll across an area one after another: a shockwave, a sound blast (<see cref="Dashed"/> rings, like sound
/// marks), a field pulling in (<see cref="Inward"/>). Lights the cells within <see cref="Radius"/> around the caster or
/// the target, and can throw dust along the ground (<see cref="Dust"/>).
/// </summary>
public partial class PulseEffect : SpellEffect
{
    private readonly List<float> _rings = [];
    private Vector2 _center;
    private float _fill;

    /// <summary>Centre on the target cell (true) or on the caster (false).</summary>
    [Export] public bool AtTarget { get; set; } = true;

    /// <summary>Radius in cells (Rulebook distance); −1 lights no cells and keeps the rings to one cell.</summary>
    [Export] public int Radius { get; set; } = 1;

    /// <summary>How many rings roll out.</summary>
    [Export] public int Rings { get; set; } = 3;

    /// <summary>Seconds between two rings.</summary>
    [Export] public float Interval { get; set; } = 0.12f;

    /// <summary>Seconds for one ring to cross the area.</summary>
    [Export] public float RingSeconds { get; set; } = 0.45f;

    /// <summary>Rings close in on the centre instead of spreading out.</summary>
    [Export] public bool Inward { get; set; }

    /// <summary>Rings drawn as broken arcs (sound).</summary>
    [Export] public bool Dashed { get; set; }

    /// <summary>Rings lie flat on the ground (shockwaves) rather than standing round the area (sound, fields).</summary>
    [Export] public bool Ground { get; set; }

    /// <summary>Dust and grit kicked out along the ground.</summary>
    [Export] public bool Dust { get; set; }

    /// <summary>Opacity of the cell fill at its peak.</summary>
    [Export] public float FillAlpha { get; set; } = 0.18f;

    /// <summary>Ring line width.</summary>
    [Export] public float Width { get; set; } = 3f;

    private float Reach => (Math.Max(Radius, 0) + 0.5f) * CellSize;

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        _center = AtTarget ? to : from;
        var tween = CreateTween().SetParallel();
        tween.TweenMethod(Callable.From<float>(f => _fill = f), 0f, 1f, 0.2f);
        for (var i = 0; i < Math.Max(1, Rings); i++)
        {
            _rings.Add(-1f);
            var index = i;
            tween.TweenMethod(Callable.From<float>(p => _rings[index] = p), 0f, 1f, RingSeconds).SetDelay(i * Interval)
                .SetEase(Inward ? Tween.EaseType.In : Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        }

        if (Dust)
        {
            var feet = _center + new Vector2(0, FeetOffset);
            for (var i = 0; i < 26; i++)
            {
                var direction = AnyDirection() * new Vector2(1f, 0.45f);
                Sparks.Add(feet + (direction * 10f), direction * Random.RandfRange(Reach * 0.8f, Reach * 1.8f), Random.RandfRange(0.4f, 0.7f),
                    Random.RandfRange(2f, 4f), i % 3 == 0 ? AccentColor : Color, 0f, 3f);
            }
        }

        var total = ((Math.Max(1, Rings) - 1) * Interval) + RingSeconds;
        FinishLater(Math.Max(0.1f, total - 0.15f));
        await WaitAsync(RingSeconds * 0.55f);
    }

    /// <inheritdoc />
    protected override void Tick(float delta)
    {
        if (!Inward || Elapsed > ((_rings.Count - 1) * Interval) + RingSeconds || Random.Randf() > delta * 40f)
        {
            return;
        }

        var direction = AnyDirection();
        var at = _center + (direction * Reach);
        Sparks.Add(at, (_center - at) * 2.2f, 0.4f, 2.5f, Random.Randf() < 0.3f ? AccentColor : Color, 0f, 0f, streak: true);
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        if (Radius >= 0)
        {
            DrawArea(_center, Radius, Main(FillAlpha * _fill), Accent(0.35f * _fill));
        }

        var scale = Ground ? new Vector2(1f, 0.45f) : Vector2.One;
        var origin = Ground ? _center + new Vector2(0, FeetOffset) : _center;
        DrawSetTransform(origin, 0f, scale);
        foreach (var progress in _rings)
        {
            if (progress < 0f)
            {
                continue;
            }

            var radius = Inward ? Mathf.Lerp(Reach, 4f, progress) : Mathf.Lerp(6f, Reach, progress);
            var fade = Inward ? 0.3f + (0.7f * progress) : 1f - (progress * 0.8f);
            var width = Ground ? Width / 0.45f * 0.6f : Width;
            if (Dashed)
            {
                const int pieces = 10;
                for (var i = 0; i < pieces; i++)
                {
                    var start = (i * Mathf.Tau / pieces) + (progress * 0.6f);
                    DrawArc(Vector2.Zero, radius, start, start + (Mathf.Tau / pieces * 0.55f), 6, Accent(0.9f * fade), width, antialiased: true);
                }
            }
            else
            {
                DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 48, Accent(0.9f * fade), width, antialiased: true);
                DrawArc(Vector2.Zero, radius * 0.85f, 0, Mathf.Tau, 48, Main(0.5f * fade), width * 0.7f, antialiased: true);
            }
        }

        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
