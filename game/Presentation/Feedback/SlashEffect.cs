using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// A weapon spell's blow: bright crescents cut across the target (<see cref="Arcs"/> of them, crossing), or one full
/// circle around the caster (<see cref="AroundCaster"/>, a sweep through every adjacent cell). <see cref="Heavy"/> adds a
/// ground crack, a shock ring and thrown dust; <see cref="Shards"/> bursts the target into ice splinters.
/// </summary>
public partial class SlashEffect : SpellEffect
{
    private readonly List<Cut> _cuts = [];
    private Vector2 _center;
    private float _shock = -1f;
    private float _crack;

    /// <summary>Crescents cutting the target, one after another, crossing.</summary>
    [Export] public int Arcs { get; set; } = 1;

    /// <summary>One sweep all the way round the caster instead of cuts at the target.</summary>
    [Export] public bool AroundCaster { get; set; }

    /// <summary>Crescent radius in pixels (the sweep uses one cell).</summary>
    [Export] public float Radius { get; set; } = 30f;

    /// <summary>Crescent thickness at its middle.</summary>
    [Export] public float Thickness { get; set; } = 9f;

    /// <summary>Seconds for one crescent to cut through.</summary>
    [Export] public float CutSeconds { get; set; } = 0.12f;

    /// <summary>Ground crack, shock ring and dust (a crushing blow).</summary>
    [Export] public bool Heavy { get; set; }

    /// <summary>The target bursts into splinters (ice).</summary>
    [Export] public bool Shards { get; set; }

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        var facing = (to - from).LengthSquared() > 1f ? (to - from).Angle() : 0f;
        if (AroundCaster)
        {
            _center = from;
            _cuts.Add(new Cut(facing - Mathf.Pi, Mathf.Tau, CellSize * 0.95f, 0f));
            var sweep = CreateTween();
            sweep.TweenMethod(Callable.From<float>(p => SetProgress(0, p)), 0f, 1f, CutSeconds * 2.5f)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
            FinishLater();
            await WaitAsync(CutSeconds * 1.6f);
            return;
        }

        _center = to + new Vector2(0, -4);
        for (var i = 0; i < Math.Max(1, Arcs); i++)
        {
            var tilt = facing + (Mathf.Pi / 2) + ((i % 2 == 0 ? 1 : -1) * (0.5f + (0.25f * i)));
            _cuts.Add(new Cut(tilt - 1.3f, 2.6f, Radius, 0f));
        }

        var tween = CreateTween();
        for (var i = 0; i < _cuts.Count; i++)
        {
            var index = i;
            tween.TweenMethod(Callable.From<float>(p => SetProgress(index, p)), 0f, 1f, CutSeconds)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        }

        await WaitAsync(CutSeconds * _cuts.Count);
        Strike();
        FinishLater();
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        if (_crack > 0f)
        {
            DrawCrack();
        }

        if (_shock >= 0f)
        {
            DrawGroundRing(_center + new Vector2(0, FeetOffset), _shock, Accent(0.8f * (1f - (_shock / (CellSize * 1.6f)))), 3f);
        }

        foreach (var cut in _cuts)
        {
            DrawCut(cut);
        }
    }

    private void SetProgress(int index, float progress)
    {
        _cuts[index] = _cuts[index] with { Progress = progress };
        if (AroundCaster && progress > 0.05f)
        {
            var angle = _cuts[index].Start + (_cuts[index].Sweep * progress);
            var at = _center + (Vector2.Right.Rotated(angle) * _cuts[index].Radius);
            Sparks.Add(at, Vector2.Right.Rotated(angle + (Mathf.Pi / 2)) * 140f, 0.25f, 2.5f, AccentColor, 0f, 4f, streak: true);
        }
    }

    private void Strike()
    {
        for (var i = 0; i < 16; i++)
        {
            var direction = AnyDirection();
            Sparks.Add(_center, direction * Random.RandfRange(80f, 200f), Random.RandfRange(0.2f, 0.4f), Random.RandfRange(1.5f, 3f),
                i % 2 == 0 ? AccentColor : Color, 0f, 5f, streak: true);
        }

        if (Shards)
        {
            for (var i = 0; i < 14; i++)
            {
                var direction = AnyDirection();
                Sparks.Add(_center, direction * Random.RandfRange(90f, 180f) + new Vector2(0, -60f), Random.RandfRange(0.4f, 0.7f),
                    Random.RandfRange(2.5f, 4.5f), i % 3 == 0 ? Colors.White : AccentColor, 420f, 1f, streak: true);
            }
        }

        if (Heavy)
        {
            var tween = CreateTween().SetParallel();
            tween.TweenMethod(Callable.From<float>(r => _shock = r), 6f, CellSize * 1.6f, 0.35f).SetEase(Tween.EaseType.Out);
            tween.TweenMethod(Callable.From<float>(c => _crack = c), 0f, 1f, 0.12f);
            var feet = _center + new Vector2(0, FeetOffset);
            for (var i = 0; i < 12; i++)
            {
                Sparks.Add(feet + new Vector2(Random.RandfRange(-18f, 18f), 0), new Vector2(Random.RandfRange(-90f, 90f), Random.RandfRange(-140f, -60f)),
                    Random.RandfRange(0.4f, 0.7f), Random.RandfRange(2f, 3.5f), new Color("8a7a66"), 380f);
            }
        }
    }

    private void DrawCut(Cut cut)
    {
        if (cut.Progress <= 0f)
        {
            return;
        }

        const int steps = 18;
        var outer = new Vector2[steps + 1];
        var inner = new Vector2[steps + 1];
        var span = cut.Sweep * cut.Progress;
        var thickness = AroundCaster ? Thickness * 1.4f : Thickness;
        for (var i = 0; i <= steps; i++)
        {
            var t = i / (float)steps;
            var angle = cut.Start + (span * t);
            var direction = Vector2.Right.Rotated(angle);
            var width = thickness * Mathf.Sin(Mathf.Pi * t) * (0.4f + (0.6f * t));
            outer[i] = _center + (direction * cut.Radius);
            inner[i] = _center + (direction * (cut.Radius - width));
        }

        var shape = new Vector2[(steps + 1) * 2];
        for (var i = 0; i <= steps; i++)
        {
            shape[i] = outer[i];
            shape[shape.Length - 1 - i] = inner[i];
        }

        DrawColoredPolygon(shape, Main(0.75f));
        DrawPolyline(outer, Accent(0.95f), 2f, antialiased: true);
    }

    private void DrawCrack()
    {
        var feet = _center + new Vector2(0, FeetOffset);
        var color = new Color("2a2018") with { A = 0.75f * Alpha };
        for (var i = 0; i < 5; i++)
        {
            var direction = Vector2.Right.Rotated((i * Mathf.Tau / 5f) + 0.4f) * new Vector2(1f, 0.45f);
            var mid = feet + (direction * 14f * _crack) + new Vector2(0, (i % 2 == 0 ? 3f : -3f) * _crack);
            DrawPolyline([feet, mid, feet + (direction * 30f * _crack)], color, 2f, antialiased: true);
        }
    }

    private readonly record struct Cut(float Start, float Sweep, float Radius, float Progress);
}
