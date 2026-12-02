using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// A cone spell (Rulebook §4.7: 53° wide, <see cref="Length"/> cells long) from the caster toward the target: the
/// wedge lights up while streaks, droplets or shards rush out and, optionally, wave fronts roll across it.
/// </summary>
public partial class ConeEffect : SpellEffect
{
    private const float HalfAngle = 26.5f * Mathf.Pi / 180f;
    private Vector2 _origin;
    private float _angle;
    private float _front;
    private float _spawn;

    /// <summary>Cone length in cells.</summary>
    [Export] public int Length { get; set; } = 3;

    /// <summary>Particles per second while the cone is filling.</summary>
    [Export] public float Rate { get; set; } = 160f;

    /// <summary>Draw rolling wave fronts (water) across the wedge.</summary>
    [Export] public bool Waves { get; set; }

    /// <summary>Particles fly as streaks (wind, frost) instead of droplets.</summary>
    [Export] public bool Streaks { get; set; } = true;

    /// <summary>Particle size in pixels.</summary>
    [Export] public float ParticleSize { get; set; } = 2.5f;

    /// <summary>Seconds for the front to reach the cone's end (the hit lands then).</summary>
    [Export] public float TravelSeconds { get; set; } = 0.3f;

    private float Reach => (Length + 0.5f) * CellSize;

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        _origin = from;
        _angle = (to - from).LengthSquared() > 1f ? (to - from).Angle() : 0f;
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(f => _front = f), 0f, Reach, TravelSeconds).SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Quad);
        await ToSignal(tween, Tween.SignalName.Finished);
        FinishLater();
    }

    /// <inheritdoc />
    protected override void Tick(float delta)
    {
        if (Elapsed > TravelSeconds + 0.15f)
        {
            return;
        }

        _spawn += Rate * delta;
        for (; _spawn >= 1f; _spawn--)
        {
            var direction = Vector2.Right.Rotated(_angle + Random.RandfRange(-HalfAngle, HalfAngle));
            var speed = Reach / TravelSeconds * Random.RandfRange(0.7f, 1.1f);
            Sparks.Add(
                _origin + (direction * Random.RandfRange(4f, 14f)), direction * speed, Random.RandfRange(0.25f, 0.4f),
                Random.RandfRange(ParticleSize * 0.6f, ParticleSize * 1.3f), Random.Randf() < 0.35f ? AccentColor : Color,
                Streaks ? 0f : 80f, 1.5f, Streaks);
        }
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        var points = new List<Vector2> { _origin };
        const int steps = 14;
        for (var i = 0; i <= steps; i++)
        {
            points.Add(_origin + (Vector2.Right.Rotated(_angle - HalfAngle + (2 * HalfAngle * i / steps)) * Reach));
        }

        DrawColoredPolygon(points.ToArray(), Main(0.16f));
        DrawPolyline(points.Append(_origin).ToArray(), Accent(0.4f), 1.5f, antialiased: true);
        if (_front > 2f)
        {
            DrawArc(_origin, _front, _angle - HalfAngle, _angle + HalfAngle, 16, Accent(0.9f), 3f, antialiased: true);
        }

        if (Waves)
        {
            for (var k = 1; k <= 2; k++)
            {
                var r = _front - (k * 14f);
                if (r > 6f)
                {
                    DrawArc(_origin, r, _angle - HalfAngle, _angle + HalfAngle, 16, Main(0.8f / k), 4f / k, antialiased: true);
                }
            }
        }
    }
}
