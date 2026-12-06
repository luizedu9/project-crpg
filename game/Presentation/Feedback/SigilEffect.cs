using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// An alchemical circle drawn on the ground: two rings turning against each other with rune marks and a star of
/// <see cref="Points"/> inside, a flash when it takes hold, then motes rising. Covers the cells within <see cref="Radius"/>
/// of the target (−1: a circle at one unit's feet). <see cref="Link"/> also draws one at the caster with motes flowing
/// both ways between them (exchanges, swaps).
/// </summary>
public partial class SigilEffect : SpellEffect
{
    private Vector2 _center;
    private Vector2 _caster;
    private float _draw;
    private float _flash;
    private float _spawn;

    /// <summary>Radius in cells (Rulebook distance); −1 for a circle at the target's feet only.</summary>
    [Export] public int Radius { get; set; } = 1;

    /// <summary>Points of the star inside the circle (3–8).</summary>
    [Export] public int Points { get; set; } = 6;

    /// <summary>A second circle at the caster, with motes flowing between the two.</summary>
    [Export] public bool Link { get; set; }

    /// <summary>Opacity of the cell fill at its peak.</summary>
    [Export] public float FillAlpha { get; set; } = 0.14f;

    /// <summary>Seconds the circle takes to draw itself.</summary>
    [Export] public float DrawSeconds { get; set; } = 0.35f;

    /// <summary>Seconds from the start until the fade.</summary>
    [Export] public float Seconds { get; set; } = 1f;

    /// <summary>Motes per second rising from the circle after it takes hold.</summary>
    [Export] public float Rate { get; set; } = 30f;

    private float Reach => Radius < 0 ? 26f : (Radius + 0.5f) * CellSize * 0.92f;

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        _caster = from + new Vector2(0, FeetOffset);
        _center = Radius < 0 ? to + new Vector2(0, FeetOffset) : to;
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(d => _draw = d), 0f, 1f, DrawSeconds).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Sine);
        tween.TweenMethod(Callable.From<float>(f => _flash = f), 1f, 0f, 0.35f);
        FinishLater(Math.Max(0f, Seconds - FadeSeconds));
        await WaitAsync(DrawSeconds);
        for (var i = 0; i < 18; i++)
        {
            var direction = AnyDirection();
            Sparks.Add(_center + (direction * Reach * 0.9f * (Radius < 0 ? new Vector2(1f, 0.45f) : Vector2.One)), direction * 40f + new Vector2(0, -60f),
                0.5f, 2.5f, i % 2 == 0 ? AccentColor : Color, 0f, 1f);
        }
    }

    /// <inheritdoc />
    protected override void Tick(float delta)
    {
        if (_draw < 1f || Elapsed > Seconds)
        {
            return;
        }

        _spawn += Rate * delta;
        for (; _spawn >= 1f; _spawn--)
        {
            var flat = Radius < 0 ? new Vector2(1f, 0.45f) : Vector2.One;
            Sparks.Add(_center + ((Around(Vector2.Zero, Reach)) * flat), new Vector2(Random.RandfRange(-6f, 6f), Random.RandfRange(-70f, -35f)),
                Random.RandfRange(0.4f, 0.7f), Random.RandfRange(1.5f, 3f), Random.Randf() < 0.5f ? AccentColor : Color);
            if (Link && Random.Randf() < 0.5f)
            {
                var (a, b) = Random.Randf() < 0.5f ? (_caster, _center) : (_center, _caster);
                Sparks.Add(a + new Vector2(0, -10f), (b - a) * 1.6f + new Vector2(0, -40f), 0.6f, 2.5f, Random.Randf() < 0.5f ? AccentColor : Color, 60f);
            }
        }
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        if (Radius >= 0)
        {
            DrawArea(_center, Radius, Main(FillAlpha * _draw), Accent(0.3f * _draw), 1.5f);
        }

        DrawCircleAt(_center, Reach, Radius < 0);
        if (Link)
        {
            DrawCircleAt(_caster, 24f, true);
        }
    }

    private void DrawCircleAt(Vector2 center, float reach, bool flat)
    {
        DrawSetTransform(center, 0f, flat ? new Vector2(1f, 0.45f) : Vector2.One);
        var spin = Elapsed * 0.9f;
        var sweep = Mathf.Tau * _draw;
        var width = flat ? 3f : 2f;
        DrawArc(Vector2.Zero, reach, spin, spin + sweep, 64, Accent(0.9f), width, antialiased: true);
        DrawArc(Vector2.Zero, reach * 0.82f, -spin, -spin - sweep, 64, Main(0.85f), width, antialiased: true);
        var runes = Math.Max(8, (int)(reach / 6f));
        for (var i = 0; i < runes * _draw; i++)
        {
            var angle = (i * Mathf.Tau / runes) - (spin * 0.5f);
            var direction = Vector2.Right.Rotated(angle);
            var a = direction * reach * 0.86f;
            var b = direction * reach * (i % 2 == 0 ? 0.96f : 0.92f);
            DrawLine(a, b, Accent(0.8f), 2f, antialiased: true);
        }

        var points = Math.Clamp(Points, 3, 8);
        var step = points >= 5 ? 2 : 1;
        var loops = points % step == 0 ? step : 1;
        var corners = points / loops;
        for (var k = 0; k < loops; k++)
        {
            var star = new Vector2[corners + 1];
            for (var i = 0; i <= corners; i++)
            {
                var angle = ((k + (i * step)) * Mathf.Tau / points) - spin - (Mathf.Pi / 2);
                star[i] = Vector2.Right.Rotated(angle) * reach * 0.78f;
            }

            var shown = Mathf.Clamp((int)Mathf.Ceil(star.Length * _draw), 2, star.Length);
            DrawPolyline(star[..shown], Main(0.8f), width * 0.8f, antialiased: true);
        }
        if (_flash > 0f)
        {
            DrawCircle(Vector2.Zero, reach * 0.8f, Accent(0.35f * _flash));
        }

        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
