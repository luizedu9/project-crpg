using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>Which way the motes of a <see cref="BuffEffect"/> move.</summary>
public enum BuffFlow
{
    /// <summary>Upward (lighter, healed, empowered).</summary>
    Up,

    /// <summary>Downward (heavier, pinned, dripping).</summary>
    Down,

    /// <summary>Into the unit (absorbing).</summary>
    Inward,
}

/// <summary>
/// A spell on one unit (the target, or the caster for self spells): a ring at its feet, motes moving up, down or in,
/// and optionally a shell that flashes around the body (shields, skins, coatings).
/// </summary>
public partial class BuffEffect : SpellEffect
{
    private Vector2 _unit;
    private float _ring;
    private float _shell;
    private float _spawn;

    /// <summary>Way the motes go.</summary>
    [Export] public BuffFlow Flow { get; set; } = BuffFlow.Up;

    /// <summary>Flash a shell around the body.</summary>
    [Export] public bool Shell { get; set; }

    /// <summary>Motes per second.</summary>
    [Export] public float Rate { get; set; } = 40f;

    /// <summary>Seconds the motes keep coming.</summary>
    [Export] public float Seconds { get; set; } = 0.6f;

    /// <summary>Mote size in pixels.</summary>
    [Export] public float MoteSize { get; set; } = 2.5f;

    /// <summary>Motes are streaks (speed lines) instead of dots.</summary>
    [Export] public bool Streaks { get; set; }

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        _unit = to;
        var tween = CreateTween().SetParallel();
        tween.TweenMethod(Callable.From<float>(r => _ring = r), 4f, 26f, 0.25f).SetEase(Tween.EaseType.Out);
        if (Shell)
        {
            tween.TweenMethod(Callable.From<float>(s => _shell = s), 0f, 1f, 0.15f);
        }

        FinishLater(Seconds);
        await WaitAsync(0.15f);
    }

    /// <inheritdoc />
    protected override void Tick(float delta)
    {
        if (Elapsed > Seconds)
        {
            return;
        }

        _spawn += Rate * delta;
        for (; _spawn >= 1f; _spawn--)
        {
            var color = Random.Randf() < 0.35f ? AccentColor : Color;
            var size = Random.RandfRange(MoteSize * 0.6f, MoteSize * 1.3f);
            var x = Random.RandfRange(-14f, 14f);
            switch (Flow)
            {
                case BuffFlow.Up:
                    Sparks.Add(_unit + new Vector2(x, FeetOffset - 2), new Vector2(0, Random.RandfRange(-90f, -50f)), 0.5f, size, color,
                        0f, 0f, Streaks);
                    break;
                case BuffFlow.Down:
                    Sparks.Add(_unit + new Vector2(x, -30f), new Vector2(0, Random.RandfRange(60f, 110f)), 0.45f, size, color, 120f,
                        0f, Streaks);
                    break;
                case BuffFlow.Inward:
                {
                    var direction = AnyDirection();
                    var at = _unit + (direction * 34f);
                    Sparks.Add(at, (_unit - at) * 2.6f, 0.35f, size, color, 0f, 0f, Streaks);
                    break;
                }
            }
        }
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        var feet = _unit + new Vector2(0, FeetOffset);
        DrawGroundRing(feet, _ring, Accent(0.9f), 2.5f);
        DrawGroundRing(feet, _ring * 0.7f, Main(0.6f), 2f);
        if (Shell && _shell > 0f)
        {
            var pulse = 0.7f + (0.3f * Mathf.Sin(Elapsed * 12f));
            var body = _unit + new Vector2(0, -2);
            DrawSetTransform(body, 0f, new Vector2(0.75f, 1f));
            DrawCircle(Vector2.Zero, 28f * _shell, Main(0.18f * pulse));
            DrawArc(Vector2.Zero, 28f * _shell, 0, Mathf.Tau, 32, Accent(0.85f * pulse), 2.5f, antialiased: true);
            DrawArc(Vector2.Zero, 22f * _shell, -2.4f, -0.8f, 10, Accent(0.6f), 2f, antialiased: true);
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }
    }
}
