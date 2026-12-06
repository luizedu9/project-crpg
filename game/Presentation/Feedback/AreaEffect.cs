using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>How the particles of an <see cref="AreaEffect"/> move.</summary>
public enum AreaMotion
{
    /// <summary>Motes circle the centre (fields, auras).</summary>
    Orbit,

    /// <summary>Motes rise from the ground (light, steam, toxic clouds).</summary>
    Rise,

    /// <summary>Motes fall onto the area (pressure, rain, impacts).</summary>
    Fall,

    /// <summary>Motes spiral into the centre (gravity, darkness drawn in).</summary>
    Inward,

    /// <summary>Everything flies out of the centre (explosions, shockwaves).</summary>
    Burst,

    /// <summary>Little lightning arcs flicker across the area.</summary>
    Arcs,
}

/// <summary>
/// An area spell around the caster or the target: lights every cell within <see cref="Radius"/> (Rulebook §4.2 distance),
/// sends a ring across it and fills it with moving particles for <see cref="Seconds"/>. Radius 0 is the centre cell only;
/// −1 draws no cells (a burst on the unit).
/// </summary>
public partial class AreaEffect : SpellEffect
{
    private Vector2 _center;
    private float _ring;
    private float _fill;
    private float _spawn;
    private readonly List<(Vector2 A, Vector2 B, Vector2 C)> _arcs = [];

    /// <summary>Centre on the target cell (true) or on the caster (false).</summary>
    [Export] public bool AtTarget { get; set; } = true;

    /// <summary>Radius in cells (Rulebook distance); −1 for no cells.</summary>
    [Export] public int Radius { get; set; } = 1;

    /// <summary>Particle motion.</summary>
    [Export] public AreaMotion Particles { get; set; } = AreaMotion.Rise;

    /// <summary>Particles per second while the effect is visible.</summary>
    [Export] public float Rate { get; set; } = 40f;

    /// <summary>Seconds from the start until the fade.</summary>
    [Export] public float Seconds { get; set; } = 0.9f;

    /// <summary>Opacity of the cell fill at its peak.</summary>
    [Export] public float FillAlpha { get; set; } = 0.25f;

    /// <summary>Seconds into the effect when the hit lands (damage numbers show).</summary>
    [Export] public float ImpactSeconds { get; set; } = 0.25f;

    /// <summary>Particle size in pixels.</summary>
    [Export] public float ParticleSize { get; set; } = 2.5f;

    /// <summary>Little lightning arcs flicker across the area as well (whatever the particle motion).</summary>
    [Export] public bool ArcSparks { get; set; }

    private float Reach => (Math.Max(Radius, 0) + 0.5f) * CellSize;

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        _center = AtTarget ? to : from;
        var tween = CreateTween().SetParallel();
        var inward = Particles == AreaMotion.Inward;
        tween.TweenMethod(Callable.From<float>(r => _ring = r), inward ? Reach : 6f, inward ? 6f : Reach, Math.Min(0.35f, Seconds * 0.5f))
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        tween.TweenMethod(Callable.From<float>(f => _fill = f), 0f, 1f, 0.2f);
        if (Particles == AreaMotion.Burst)
        {
            for (var i = 0; i < Rate * 0.6f; i++)
            {
                var direction = AnyDirection();
                Sparks.Add(
                    _center + (direction * 4f), direction * Random.RandfRange(60f, Reach * 3f), Random.RandfRange(0.3f, 0.6f),
                    Random.RandfRange(ParticleSize * 0.6f, ParticleSize * 1.4f), i % 3 == 0 ? AccentColor : Color, 0f, 4f,
                    streak: true);
            }
        }

        FinishLater(Math.Max(0f, Seconds - FadeSeconds));
        await WaitAsync(ImpactSeconds);
    }

    /// <inheritdoc />
    protected override void Tick(float delta)
    {
        if (Elapsed > Seconds || Particles == AreaMotion.Burst)
        {
            return;
        }

        _spawn += Rate * delta;
        for (; _spawn >= 1f; _spawn--)
        {
            Spawn();
        }

        if ((Particles == AreaMotion.Arcs || ArcSparks) && Random.Randf() < delta * 14f)
        {
            if (_arcs.Count > 5)
            {
                _arcs.RemoveAt(0);
            }

            var a = Around(_center, Reach * 0.9f);
            var b = a + (AnyDirection() * Random.RandfRange(10f, 22f));
            _arcs.Add((a, (a + b) / 2 + (AnyDirection() * 5f), b));
        }
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        var pulse = 0.75f + (0.25f * Mathf.Sin(Elapsed * 9f));
        if (Radius >= 0)
        {
            DrawArea(_center, Radius, Main(FillAlpha * _fill * pulse), Accent(0.55f * _fill));
        }

        DrawArc(_center, _ring, 0, Mathf.Tau, 48, Accent(0.85f), 3f, antialiased: true);
        DrawArc(_center, _ring * 0.8f, 0, Mathf.Tau, 48, Main(0.5f), 2f, antialiased: true);
        foreach (var (a, b, c) in _arcs)
        {
            DrawPolyline([a, b, c], Accent(0.9f), 1.5f, antialiased: true);
        }
    }

    private void Spawn()
    {
        var color = Random.Randf() < 0.3f ? AccentColor : Color;
        var size = Random.RandfRange(ParticleSize * 0.6f, ParticleSize * 1.3f);
        switch (Particles)
        {
            case AreaMotion.Orbit:
            {
                var r = Random.RandfRange(8f, Reach);
                var angle = Random.RandfRange(0, Mathf.Tau);
                var at = _center + (Vector2.Right.Rotated(angle) * r);
                var tangent = Vector2.Right.Rotated(angle + (Mathf.Pi / 2)) * Random.RandfRange(60f, 120f);
                Sparks.Add(at, tangent, Random.RandfRange(0.3f, 0.6f), size, color, 0f, 0f, streak: true);
                break;
            }

            case AreaMotion.Rise:
                Sparks.Add(Around(_center, Reach) + new Vector2(0, 8), new Vector2(Random.RandfRange(-8, 8), Random.RandfRange(-60, -25)),
                    Random.RandfRange(0.5f, 0.9f), size, color, -20f);
                break;
            case AreaMotion.Fall:
            {
                var ground = Around(_center, Reach * 0.9f);
                Sparks.Add(ground + new Vector2(0, -60), new Vector2(0, 260f), 0.23f, size, color, 300f, 0f, streak: true);
                break;
            }

            case AreaMotion.Inward:
            {
                var direction = AnyDirection();
                var at = _center + (direction * Reach * Random.RandfRange(0.8f, 1.05f));
                var velocity = ((_center - at) * 1.6f) + (direction.Orthogonal() * 70f);
                Sparks.Add(at, velocity, 0.55f, size, color, 0f, 0.5f, streak: true);
                break;
            }

            case AreaMotion.Arcs:
                Sparks.Add(Around(_center, Reach), AnyDirection() * 20f, Random.RandfRange(0.15f, 0.3f), size, color);
                break;
        }
    }
}
