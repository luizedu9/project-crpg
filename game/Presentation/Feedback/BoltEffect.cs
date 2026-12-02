using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>What a <see cref="BoltEffect"/> throws.</summary>
public enum BoltShape
{
    /// <summary>A glowing ball of energy.</summary>
    Orb,

    /// <summary>A pointed shard (stone, ice).</summary>
    Shard,

    /// <summary>A spinning flask, usually lobbed.</summary>
    Flask,

    /// <summary>A tumbling stone or slug.</summary>
    Rock,
}

/// <summary>
/// A projectile spell: an orb, shard, flask or rock flies (straight or lobbed) from the caster to the target with a
/// trail, then bursts; optionally it lights the cells of its area (radius in cells) for a moment.
/// </summary>
public partial class BoltEffect : SpellEffect
{
    private Vector2 _from;
    private Vector2 _to;
    private float _t;
    private bool _flying;
    private bool _landed;
    private float _ring;

    /// <summary>What flies.</summary>
    [Export] public BoltShape Shape { get; set; } = BoltShape.Orb;

    /// <summary>Size of the projectile in pixels.</summary>
    [Export] public float Size { get; set; } = 6f;

    /// <summary>Flight speed in pixels per second.</summary>
    [Export] public float Speed { get; set; } = 700f;

    /// <summary>Height of the lob at mid-flight (0 = straight).</summary>
    [Export] public float ArcHeight { get; set; }

    /// <summary>Trail particles per second.</summary>
    [Export] public float TrailRate { get; set; } = 60f;

    /// <summary>Particles thrown out on impact.</summary>
    [Export] public int BurstParticles { get; set; } = 14;

    /// <summary>Radius of the impact ring in pixels.</summary>
    [Export] public float BurstRadius { get; set; } = 26f;

    /// <summary>Area lit at the target: Rulebook radius in cells; −1 for none.</summary>
    [Export] public int AreaRadius { get; set; } = -1;

    /// <summary>Burst particles fall (splashes, debris) instead of floating.</summary>
    [Export] public bool HeavyBurst { get; set; }

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        (_from, _to) = (from + new Vector2(0, -4), to);
        _flying = true;
        var seconds = Mathf.Max(_from.DistanceTo(_to) / Speed, 0.12f);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(t => _t = t), 0f, 1f, seconds);
        await ToSignal(tween, Tween.SignalName.Finished);
        _flying = false;
        _landed = true;
        for (var i = 0; i < BurstParticles; i++)
        {
            var direction = AnyDirection();
            var speed = Random.RandfRange(40f, 140f);
            Sparks.Add(
                _to + (direction * 3f), direction * speed + (HeavyBurst ? new Vector2(0, -80) : Vector2.Zero),
                Random.RandfRange(0.25f, 0.55f), Random.RandfRange(1.5f, 3f), i % 3 == 0 ? AccentColor : Color,
                HeavyBurst ? 320f : 0f, 3f, streak: !HeavyBurst);
        }

        var ring = CreateTween();
        ring.TweenMethod(Callable.From<float>(r => _ring = r), 4f, BurstRadius, 0.22f);
        FinishLater(AreaRadius >= 0 ? 0.45f : LingerSeconds);
    }

    /// <inheritdoc />
    protected override void Tick(float delta)
    {
        if (!_flying)
        {
            return;
        }

        var count = Random.Randf() < TrailRate * delta % 1f ? 1 : 0;
        count += (int)(TrailRate * delta);
        for (var i = 0; i < count; i++)
        {
            Sparks.Add(
                Head() + Around(Vector2.Zero, Size * 0.5f), AnyDirection() * 12f, Random.RandfRange(0.15f, 0.35f),
                Random.RandfRange(1f, Size * 0.45f), i % 2 == 0 ? Color : AccentColor, Shape == BoltShape.Flask ? 0f : -10f);
        }
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        if (_landed)
        {
            if (AreaRadius >= 0)
            {
                DrawArea(_to, AreaRadius, Main(0.22f), Accent(0.7f));
            }

            DrawArc(_to, _ring, 0, Mathf.Tau, 32, Accent(0.8f), 3f, antialiased: true);
            DrawCircle(_to, _ring * 0.5f, Main(0.35f));
            return;
        }

        if (!_flying)
        {
            return;
        }

        var head = Head();
        var direction = (Head(Mathf.Min(1f, _t + 0.02f)) - head).Normalized();
        if (direction == Vector2.Zero)
        {
            direction = (_to - _from).Normalized();
        }

        var angle = direction.Angle();
        switch (Shape)
        {
            case BoltShape.Orb:
                DrawGlow(head, Size, Main(1f), Accent(1f));
                break;
            case BoltShape.Shard:
                DrawSetTransform(head, angle, Vector2.One);
                DrawColoredPolygon([new(Size * 1.6f, 0), new(-Size, -Size * 0.55f), new(-Size * 0.6f, 0), new(-Size, Size * 0.55f)], Color);
                DrawLine(new Vector2(-Size * 0.6f, 0), new Vector2(Size * 1.4f, 0), AccentColor, 1.5f);
                DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                break;
            case BoltShape.Flask:
                DrawSetTransform(head, Elapsed * 14f, Vector2.One);
                DrawCircle(new Vector2(0, Size * 0.3f), Size * 0.75f, Color);
                DrawRect(new Rect2(-Size * 0.25f, -Size, Size * 0.5f, Size * 0.8f), new Color("c8d8e0"));
                DrawCircle(new Vector2(-Size * 0.25f, Size * 0.1f), Size * 0.22f, AccentColor);
                DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                break;
            case BoltShape.Rock:
                DrawSetTransform(head, Elapsed * 10f, Vector2.One);
                DrawColoredPolygon(
                    [new(Size, 0), new(Size * 0.3f, -Size * 0.9f), new(-Size * 0.8f, -Size * 0.5f), new(-Size * 0.7f, Size * 0.6f), new(Size * 0.4f, Size * 0.8f)],
                    Color);
                DrawCircle(new Vector2(-Size * 0.2f, -Size * 0.3f), Size * 0.3f, AccentColor);
                DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                break;
        }
    }

    private Vector2 Head() => Head(_t);

    private Vector2 Head(float t) => _from.Lerp(_to, t) + new Vector2(0, -ArcHeight * 4f * t * (1f - t));
}
