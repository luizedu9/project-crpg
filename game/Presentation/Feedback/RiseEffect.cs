using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>What grows out of the ground in a <see cref="RiseEffect"/>.</summary>
public enum RiseShape
{
    /// <summary>A sharp spike.</summary>
    Spike,

    /// <summary>A blocky column.</summary>
    Pillar,

    /// <summary>A cluster of crystals.</summary>
    Crystal,

    /// <summary>Small claws closing around a unit's feet.</summary>
    Claws,
}

/// <summary>
/// Something bursts out of the ground at the target cell — or across it, three cells wide, square to the caster (walls,
/// barriers) — with debris, holds, then sinks and fades (the real object, if any, is drawn by the board).
/// </summary>
public partial class RiseEffect : SpellEffect
{
    private readonly List<Vector2> _bases = [];
    private float _grow;

    /// <summary>Shape that rises.</summary>
    [Export] public RiseShape Shape { get; set; } = RiseShape.Spike;

    /// <summary>Cells across: 1, or 3 for a wall square to the caster.</summary>
    [Export] public int Across { get; set; } = 1;

    /// <summary>Full height in pixels.</summary>
    [Export] public float Height { get; set; } = 40f;

    /// <summary>Base width in pixels.</summary>
    [Export] public float Width { get; set; } = 22f;

    /// <summary>Seconds to rise (the hit lands then).</summary>
    [Export] public float RiseSeconds { get; set; } = 0.16f;

    /// <summary>Seconds it stands before fading.</summary>
    [Export] public float HoldSeconds { get; set; } = 0.35f;

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        var feet = new Vector2(0, FeetOffset);
        _bases.Add(to + feet);
        if (Across > 1)
        {
            var d = to - from;
            var side = Math.Abs(d.X) >= Math.Abs(d.Y) ? new Vector2(0, CellSize) : new Vector2(CellSize, 0);
            for (var i = 1; i <= Across / 2; i++)
            {
                _bases.Add(to + feet + (side * i));
                _bases.Add(to + feet - (side * i));
            }
        }

        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(g => _grow = g), 0f, 1f, RiseSeconds).SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Back);
        await ToSignal(tween, Tween.SignalName.Finished);
        foreach (var b in _bases)
        {
            for (var i = 0; i < 8; i++)
            {
                var direction = new Vector2(Random.RandfRange(-1f, 1f), Random.RandfRange(-1.6f, -0.4f)).Normalized();
                Sparks.Add(b + new Vector2(Random.RandfRange(-Width / 2, Width / 2), 0), direction * Random.RandfRange(60f, 130f),
                    Random.RandfRange(0.3f, 0.5f), Random.RandfRange(1.5f, 3f), i % 3 == 0 ? AccentColor : Color.Darkened(0.2f), 360f);
            }
        }

        FinishLater(HoldSeconds);
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        var h = Height * _grow;
        var w = Width;
        var light = Color.Lightened(0.25f) with { A = Alpha };
        var dark = Color.Darkened(0.3f) with { A = Alpha };
        foreach (var b in _bases)
        {
            DrawGroundRing(b, w * 0.8f, dark with { A = 0.6f * Alpha }, 3f);
            switch (Shape)
            {
                case RiseShape.Spike:
                    DrawColoredPolygon([b + new Vector2(-w / 2, 0), b + new Vector2(0, -h), b + new Vector2(0, 0)], light);
                    DrawColoredPolygon([b + new Vector2(0, 0), b + new Vector2(0, -h), b + new Vector2(w / 2, 0)], dark);
                    DrawLine(b + new Vector2(0, -h), b + new Vector2(-w / 4, -h / 2), Accent(0.8f), 1.5f);
                    break;
                case RiseShape.Pillar:
                    DrawRect(new Rect2(b.X - (w / 2), b.Y - h, w * 0.55f, h), light);
                    DrawRect(new Rect2(b.X + (w * 0.05f), b.Y - h, w * 0.45f, h), dark);
                    DrawRect(new Rect2(b.X - (w / 2), b.Y - h - 4, w, 5), Accent(0.9f));
                    DrawLine(b + new Vector2(-w / 4, -h * 0.6f), b + new Vector2(0, -h * 0.4f), dark, 1.5f);
                    break;
                case RiseShape.Crystal:
                    for (var k = -1; k <= 1; k++)
                    {
                        var kh = h * (k == 0 ? 1f : 0.65f);
                        var kb = b + new Vector2(k * w * 0.35f, 0);
                        var tip = kb + new Vector2(k * w * 0.15f, -kh);
                        DrawColoredPolygon([kb + new Vector2(-w * 0.2f, 0), tip, kb + new Vector2(0, -kh * 0.15f)], light);
                        DrawColoredPolygon([kb + new Vector2(0, -kh * 0.15f), tip, kb + new Vector2(w * 0.2f, 0)], dark);
                        DrawLine(kb + new Vector2(-w * 0.05f, -kh * 0.3f), tip, Accent(0.9f), 1.5f);
                    }

                    break;
                case RiseShape.Claws:
                    for (var k = -2; k <= 2; k++)
                    {
                        var kb = b + new Vector2(k * w * 0.22f, 2);
                        var tip = kb + new Vector2(-k * w * 0.12f, -h * (1f - (Math.Abs(k) * 0.15f)));
                        DrawColoredPolygon([kb + new Vector2(-3, 0), tip, kb + new Vector2(3, 0)], k <= 0 ? light : dark);
                    }

                    break;
            }
        }
    }
}
