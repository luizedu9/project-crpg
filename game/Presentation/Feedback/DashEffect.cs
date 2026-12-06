using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// A body hurled from the caster to the target: a glowing head with fading afterimages and speed lines along the path
/// (lobbed when <see cref="ArcHeight"/> is set), a shock ring and dust where it lands. Used for charges, throws and
/// leaps; the unit itself moves afterwards with its own move event.
/// </summary>
public partial class DashEffect : SpellEffect
{
    private readonly List<Vector2> _ghosts = [];
    private Vector2 _from;
    private Vector2 _to;
    private float _progress;
    private float _shock = -1f;

    /// <summary>Pixels per second.</summary>
    [Export] public float Speed { get; set; } = 900f;

    /// <summary>Peak height of a lobbed path in pixels (0: straight).</summary>
    [Export] public float ArcHeight { get; set; }

    /// <summary>Size of the moving body's glow.</summary>
    [Export] public float Size { get; set; } = 12f;

    /// <summary>Afterimages left along the path.</summary>
    [Export] public int Ghosts { get; set; } = 6;

    /// <summary>A heavy landing: dust and a wide shock ring.</summary>
    [Export] public bool Heavy { get; set; }

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        _from = from;
        _to = to;
        var seconds = Mathf.Clamp(from.DistanceTo(to) / Speed, 0.12f, 0.6f);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(Advance), 0f, 1f, seconds).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        await ToSignal(tween, Tween.SignalName.Finished);
        Land();
        FinishLater();
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        for (var i = 0; i < _ghosts.Count; i++)
        {
            var fade = (i + 1f) / (_ghosts.Count + 1f);
            DrawSetTransform(_ghosts[i], 0f, new Vector2(0.7f, 1f));
            DrawCircle(Vector2.Zero, Size * 1.3f, Main(0.25f * fade));
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }

        if (_progress > 0f && _progress < 1f)
        {
            var head = PointAt(_progress);
            var direction = (head - PointAt(Mathf.Max(0f, _progress - 0.05f))).Normalized();
            for (var i = -2; i <= 2; i++)
            {
                var side = direction.Orthogonal() * i * Size * 0.5f;
                DrawLine(head + side - (direction * Size * (3f - Math.Abs(i))), head + side - (direction * Size * 6f), Accent(0.7f), 2f, antialiased: true);
            }

            DrawGlow(head, Size * 0.7f, Main(0.8f), Accent(0.95f));
        }

        if (_shock >= 0f)
        {
            DrawGroundRing(_to + new Vector2(0, FeetOffset), _shock, Accent(0.85f * (1f - (_shock / (CellSize * 1.3f)))), 3f);
        }
    }

    private void Advance(float progress)
    {
        _progress = progress;
        var wanted = (int)(progress * Ghosts);
        while (_ghosts.Count < wanted)
        {
            _ghosts.Add(PointAt(_ghosts.Count / (float)Math.Max(1, Ghosts)));
        }

        if (Random.Randf() < 0.6f)
        {
            Sparks.Add(PointAt(progress) + (AnyDirection() * 6f), (_from - _to).Normalized() * 80f, 0.25f, 2f, Random.Randf() < 0.5f ? AccentColor : Color,
                0f, 2f, streak: true);
        }
    }

    private Vector2 PointAt(float t) => _from.Lerp(_to, t) + new Vector2(0, -ArcHeight * 4f * t * (1f - t));

    private void Land()
    {
        _progress = 1f;
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(r => _shock = r), 6f, CellSize * (Heavy ? 1.3f : 0.8f), 0.3f).SetEase(Tween.EaseType.Out);
        var feet = _to + new Vector2(0, FeetOffset);
        for (var i = 0; i < (Heavy ? 18 : 8); i++)
        {
            var direction = AnyDirection() * new Vector2(1f, 0.45f);
            Sparks.Add(feet + (direction * 8f), direction * Random.RandfRange(60f, 160f) + new Vector2(0, -30f), Random.RandfRange(0.3f, 0.6f),
                Random.RandfRange(2f, 3.5f), i % 3 == 0 ? AccentColor : new Color("8a7a66"), 200f, 2f);
        }
    }
}
