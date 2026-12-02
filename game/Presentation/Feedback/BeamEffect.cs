using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// A line spell from the caster to the target: a straight beam (light) or a wavy whip or tendril (water, gravity) that
/// lashes out over <see cref="GrowSeconds"/>, holds, then fades; with <see cref="Retract"/> it pulls back to the caster.
/// </summary>
public partial class BeamEffect : SpellEffect
{
    private Vector2 _from;
    private Vector2 _to;
    private float _head;
    private float _tail;

    /// <summary>Core width in pixels (a glow three times as wide is drawn under it).</summary>
    [Export] public float Width { get; set; } = 4f;

    /// <summary>Sideways wave amplitude in pixels (0 = straight).</summary>
    [Export] public float Amplitude { get; set; }

    /// <summary>Waves along the full length.</summary>
    [Export] public float Waves { get; set; } = 2f;

    /// <summary>Seconds for the head to reach the target (the hit lands then).</summary>
    [Export] public float GrowSeconds { get; set; } = 0.15f;

    /// <summary>Seconds the full beam holds before fading or retracting.</summary>
    [Export] public float HoldSeconds { get; set; } = 0.2f;

    /// <summary>After the hit the line pulls back toward the caster (pulls).</summary>
    [Export] public bool Retract { get; set; }

    /// <summary>Droplets or sparks thrown at the target on impact.</summary>
    [Export] public int SplashParticles { get; set; } = 10;

    /// <summary>Splash particles fall (water) instead of floating.</summary>
    [Export] public bool HeavySplash { get; set; }

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        (_from, _to) = (from + new Vector2(0, -4), to);
        var grow = CreateTween();
        grow.TweenMethod(Callable.From<float>(h => _head = h), 0f, 1f, GrowSeconds).SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Cubic);
        await ToSignal(grow, Tween.SignalName.Finished);
        for (var i = 0; i < SplashParticles; i++)
        {
            var direction = AnyDirection();
            Sparks.Add(
                _to + (direction * 4f), (direction * Random.RandfRange(40f, 120f)) + (HeavySplash ? new Vector2(0, -90) : Vector2.Zero),
                Random.RandfRange(0.3f, 0.55f), Random.RandfRange(1.5f, 3f), i % 3 == 0 ? AccentColor : Color,
                HeavySplash ? 320f : 0f, 2f);
        }

        var after = CreateTween();
        after.TweenInterval(HoldSeconds);
        if (Retract)
        {
            after.TweenMethod(Callable.From<float>(h => _head = h), 1f, 0f, 0.2f);
        }
        else
        {
            after.TweenMethod(Callable.From<float>(t => _tail = t), 0f, 1f, 0.18f);
        }

        after.TweenInterval(0.3f);
        after.TweenCallback(Callable.From(QueueFree));
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        if (_head - _tail < 0.01f)
        {
            return;
        }

        const int steps = 24;
        var points = new Vector2[steps + 1];
        var normal = (_to - _from).Orthogonal().Normalized();
        for (var i = 0; i <= steps; i++)
        {
            var t = Mathf.Lerp(_tail, _head, (float)i / steps);
            var taper = Mathf.Sin(Mathf.Clamp(t, 0f, 1f) * Mathf.Pi);
            var wave = Amplitude * taper * Mathf.Sin((t * Waves * Mathf.Tau) - (Elapsed * 18f));
            points[i] = _from.Lerp(_to, t) + (normal * wave);
        }

        var flicker = 0.85f + (0.15f * Mathf.Sin(Elapsed * 40f));
        DrawPolyline(points, Main(0.35f * flicker), Width * 3f, antialiased: true);
        DrawPolyline(points, Main(0.95f), Width, antialiased: true);
        DrawPolyline(points, Accent(1f), Mathf.Max(1f, Width * 0.4f), antialiased: true);
        DrawGlow(points[^1], Width * 0.9f, Main(0.9f), Accent(1f));
    }
}
