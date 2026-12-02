using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// Base for the code-drawn spell effects (PROJECT_SPEC §7): school colours, a particle list, grid helpers and a fade-out
/// after impact. The node stays at the feedback layer's origin and draws in layer coordinates.
/// </summary>
public abstract partial class SpellEffect : Node2D, IAbilityEffect
{
    private float _alpha = 1f;

    /// <inheritdoc />
    [Export] public AbilityMotion Motion { get; set; } = AbilityMotion.Cast;

    /// <summary>Main colour (the school's).</summary>
    [Export] public Color Color { get; set; } = new("ffffff");

    /// <summary>Bright accent: cores, edges, sparks.</summary>
    [Export] public Color AccentColor { get; set; } = new("ffffff");

    /// <summary>Grid cell size in pixels (areas are drawn cell by cell).</summary>
    [Export] public float CellSize { get; set; } = 64f;

    /// <summary>From a unit's position down to its feet, in pixels.</summary>
    [Export] public float FeetOffset { get; set; } = 22f;

    /// <summary>Seconds the effect lingers after impact before fading.</summary>
    [Export] public float LingerSeconds { get; set; } = 0.35f;

    /// <summary>Fade-out time at the end.</summary>
    [Export] public float FadeSeconds { get; set; } = 0.3f;

    /// <summary>Particles drawn on top of the effect.</summary>
    protected EffectParticles Sparks { get; } = new();

    /// <summary>Random source for particles.</summary>
    protected RandomNumberGenerator Random { get; } = new();

    /// <summary>Seconds since the effect started.</summary>
    protected float Elapsed { get; private set; }

    /// <summary>Overall opacity (goes to 0 during the fade-out).</summary>
    protected float Alpha => _alpha;

    /// <inheritdoc />
    public abstract Task PlayAsync(Vector2 from, Vector2 to);

    /// <inheritdoc />
    public override void _Ready()
    {
        ZIndex = 5;
        Random.Randomize();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        var step = (float)delta;
        Elapsed += step;
        Tick(step);
        Sparks.Step(step);
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        DrawEffect();
        Sparks.Draw(this);
    }

    /// <summary>Per-frame update (spawn particles, advance shapes).</summary>
    protected virtual void Tick(float delta)
    {
    }

    /// <summary>Draws the effect's shapes (particles are drawn after).</summary>
    protected abstract void DrawEffect();

    /// <summary>Waits <paramref name="seconds"/>.</summary>
    protected async Task WaitAsync(float seconds) =>
        await ToSignal(GetTree().CreateTimer(Math.Max(0.01f, seconds)), SceneTreeTimer.SignalName.Timeout);

    /// <summary>Lingers, fades out and frees the node, without blocking the caller.</summary>
    protected void FinishLater(float linger = -1f)
    {
        var tween = CreateTween();
        tween.TweenInterval(linger >= 0 ? linger : LingerSeconds);
        tween.TweenMethod(Callable.From<float>(a => _alpha = a), 1f, 0f, FadeSeconds);
        tween.Parallel().TweenProperty(this, "modulate:a", 0f, FadeSeconds);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    /// <summary><see cref="Color"/> with alpha <paramref name="a"/> (times the fade).</summary>
    protected Color Main(float a) => Color with { A = a * _alpha };

    /// <summary><see cref="AccentColor"/> with alpha <paramref name="a"/> (times the fade).</summary>
    protected Color Accent(float a) => AccentColor with { A = a * _alpha };

    /// <summary>A point in a random direction at up to <paramref name="radius"/> from <paramref name="center"/>.</summary>
    protected Vector2 Around(Vector2 center, float radius) =>
        center + (Vector2.Right.Rotated(Random.RandfRange(0, Mathf.Tau)) * Random.RandfRange(0, radius));

    /// <summary>A unit vector in a random direction.</summary>
    protected Vector2 AnyDirection() => Vector2.Right.Rotated(Random.RandfRange(0, Mathf.Tau));

    /// <summary>Cell offsets within Rulebook distance <paramref name="radius"/> (§4.2: max + floor(min / 2)).</summary>
    protected static IEnumerable<Vector2I> CellsWithin(int radius)
    {
        for (var y = -radius; y <= radius; y++)
        {
            for (var x = -radius; x <= radius; x++)
            {
                var (ax, ay) = (Math.Abs(x), Math.Abs(y));
                if (Math.Max(ax, ay) + (Math.Min(ax, ay) / 2) <= radius)
                {
                    yield return new Vector2I(x, y);
                }
            }
        }
    }

    /// <summary>Fills each cell within <paramref name="radius"/> of <paramref name="center"/> and outlines the area's edge.</summary>
    protected void DrawArea(Vector2 center, int radius, Color fill, Color edge, float edgeWidth = 2f)
    {
        var cells = CellsWithin(radius).ToHashSet();
        var half = CellSize / 2f;
        foreach (var cell in cells)
        {
            var c = center + (new Vector2(cell.X, cell.Y) * CellSize);
            DrawRect(new Rect2(c - new Vector2(half, half), new Vector2(CellSize, CellSize)), fill);
            if (!cells.Contains(cell + Vector2I.Up))
            {
                DrawLine(c + new Vector2(-half, -half), c + new Vector2(half, -half), edge, edgeWidth);
            }

            if (!cells.Contains(cell + Vector2I.Down))
            {
                DrawLine(c + new Vector2(-half, half), c + new Vector2(half, half), edge, edgeWidth);
            }

            if (!cells.Contains(cell + Vector2I.Left))
            {
                DrawLine(c + new Vector2(-half, -half), c + new Vector2(-half, half), edge, edgeWidth);
            }

            if (!cells.Contains(cell + Vector2I.Right))
            {
                DrawLine(c + new Vector2(half, -half), c + new Vector2(half, half), edge, edgeWidth);
            }
        }
    }

    /// <summary>A flat ellipse (ground ring) around <paramref name="center"/>.</summary>
    protected void DrawGroundRing(Vector2 center, float radius, Color color, float width = 2f)
    {
        DrawSetTransform(center, 0f, new Vector2(1f, 0.45f));
        DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 40, color, width / 0.45f * 0.6f, antialiased: true);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    /// <summary>A soft glowing dot: a wide faint disc under a bright core.</summary>
    protected void DrawGlow(Vector2 at, float radius, Color glow, Color core)
    {
        DrawCircle(at, radius * 2f, glow with { A = glow.A * 0.25f });
        DrawCircle(at, radius * 1.3f, glow with { A = glow.A * 0.6f });
        DrawCircle(at, radius * 0.7f, core);
    }
}
