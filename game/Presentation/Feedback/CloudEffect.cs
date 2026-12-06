using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// A cloud filling the cells within <see cref="Radius"/> of the target: soft puffs swell in and drift (steam and mist
/// <see cref="Rising"/>, a storm <see cref="Swirl"/>ing), with optional falling <see cref="Rain"/>, lightning
/// <see cref="Flashes"/> and a heat <see cref="Shimmer"/> (wavy lines rising off the ground).
/// </summary>
public partial class CloudEffect : SpellEffect
{
    private readonly List<Puff> _puffs = [];
    private readonly List<(Vector2 A, Vector2 B, Vector2 C, Vector2 D, float Life)> _bolts = [];
    private Vector2 _center;
    private float _grow;
    private float _rain;

    /// <summary>Centre on the target cell (true) or on the caster (false).</summary>
    [Export] public bool AtTarget { get; set; } = true;

    /// <summary>Radius in cells (Rulebook distance).</summary>
    [Export] public int Radius { get; set; } = 1;

    /// <summary>Puffs per cell.</summary>
    [Export] public float Density { get; set; } = 1.6f;

    /// <summary>Puff opacity at its peak.</summary>
    [Export] public float Opacity { get; set; } = 0.45f;

    /// <summary>Seconds from the start until the fade.</summary>
    [Export] public float Seconds { get; set; } = 1.1f;

    /// <summary>Seconds into the effect when it takes hold (damage numbers show).</summary>
    [Export] public float ImpactSeconds { get; set; } = 0.35f;

    /// <summary>Puffs drift upward and thin out (steam, mist, smoke).</summary>
    [Export] public bool Rising { get; set; }

    /// <summary>Puffs turn round the centre (a storm).</summary>
    [Export] public bool Swirl { get; set; }

    /// <summary>Rain streaks per second falling through the cloud (0 for none).</summary>
    [Export] public float Rain { get; set; }

    /// <summary>Lightning flashes inside the cloud.</summary>
    [Export] public bool Flashes { get; set; }

    /// <summary>Wavy heat lines rise off the ground.</summary>
    [Export] public bool Shimmer { get; set; }

    /// <summary>Bubbles and motes rise through the cloud (toxic, alchemical).</summary>
    [Export] public bool Bubbles { get; set; }

    private float Reach => (Math.Max(Radius, 0) + 0.5f) * CellSize;

    /// <inheritdoc />
    public override async Task PlayAsync(Vector2 from, Vector2 to)
    {
        _center = AtTarget ? to : from;
        var cells = CellsWithin(Math.Max(0, Radius)).ToList();
        var count = Math.Max(3, (int)(cells.Count * Density));
        for (var i = 0; i < count; i++)
        {
            var cell = cells[i % cells.Count];
            var at = _center + (new Vector2(cell.X, cell.Y) * CellSize) + new Vector2(Random.RandfRange(-24f, 24f), Random.RandfRange(-20f, 10f));
            _puffs.Add(new Puff(at, Random.RandfRange(18f, 30f), Random.RandfRange(0, Mathf.Tau), Random.RandfRange(0f, 0.25f),
                Random.Randf() < 0.3f));
        }

        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(g => _grow = g), 0f, 1f, Math.Max(0.2f, ImpactSeconds))
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        FinishLater(Math.Max(0f, Seconds - FadeSeconds));
        await WaitAsync(ImpactSeconds);
    }

    /// <inheritdoc />
    protected override void Tick(float delta)
    {
        for (var i = _bolts.Count - 1; i >= 0; i--)
        {
            var bolt = _bolts[i];
            _bolts[i] = bolt with { Life = bolt.Life - delta };
            if (_bolts[i].Life <= 0f)
            {
                _bolts.RemoveAt(i);
            }
        }

        if (Elapsed > Seconds)
        {
            return;
        }

        _rain += Rain * delta;
        for (; _rain >= 1f; _rain--)
        {
            var top = Around(_center, Reach * 0.85f) + new Vector2(0, -50f);
            Sparks.Add(top, new Vector2(-30f, 420f), 0.16f, 2.2f, AccentColor with { A = 0.8f }, 0f, 0f, streak: true);
        }

        if (Flashes && Random.Randf() < delta * 5f)
        {
            var a = Around(_center, Reach * 0.7f) + new Vector2(0, -30f);
            var b = a + new Vector2(Random.RandfRange(-14f, 14f), 16f);
            var c = b + new Vector2(Random.RandfRange(-14f, 14f), 16f);
            _bolts.Add((a, b, c, c + new Vector2(Random.RandfRange(-10f, 10f), 18f), 0.12f));
        }

        if (Bubbles && Random.Randf() < delta * 30f)
        {
            Sparks.Add(Around(_center, Reach * 0.9f) + new Vector2(0, 12f), new Vector2(Random.RandfRange(-6f, 6f), Random.RandfRange(-50f, -25f)),
                Random.RandfRange(0.5f, 0.9f), Random.RandfRange(1.5f, 3f), Random.Randf() < 0.4f ? AccentColor : Color);
        }
    }

    /// <inheritdoc />
    protected override void DrawEffect()
    {
        if (Shimmer)
        {
            DrawShimmer();
        }

        foreach (var puff in _puffs)
        {
            var t = Elapsed + puff.Phase;
            var swell = Mathf.Clamp((_grow - puff.Delay) / (1f - puff.Delay), 0f, 1f);
            if (swell <= 0f)
            {
                continue;
            }

            var at = puff.At;
            if (Swirl)
            {
                at = _center + (at - _center).Rotated(Elapsed * 1.4f);
            }

            var thin = 1f;
            if (Rising)
            {
                at += new Vector2(Mathf.Sin(t * 2f) * 4f, -Elapsed * 18f);
                thin = Mathf.Clamp(1.2f - (Elapsed / Math.Max(0.1f, Seconds)), 0.3f, 1f);
            }
            else
            {
                at += new Vector2(Mathf.Sin(t * 1.5f) * 3f, Mathf.Cos(t * 1.2f) * 2f);
            }

            var radius = puff.Size * (0.4f + (0.6f * swell));
            var color = puff.Light ? AccentColor : Color;
            DrawCircle(at, radius, color with { A = Opacity * 0.55f * swell * thin * Alpha });
            DrawCircle(at + new Vector2(-radius * 0.2f, -radius * 0.25f), radius * 0.6f, color with { A = Opacity * 0.5f * swell * thin * Alpha });
        }

        foreach (var (a, b, c, d, life) in _bolts)
        {
            var glow = Mathf.Clamp(life / 0.12f, 0f, 1f);
            DrawPolyline([a, b, c, d], Accent(glow), 2f, antialiased: true);
            DrawCircle(_center, Reach * 0.6f, Accent(0.06f * glow));
        }
    }

    private void DrawShimmer()
    {
        for (var i = 0; i < 7; i++)
        {
            var x = Mathf.Lerp(-Reach * 0.8f, Reach * 0.8f, i / 6f);
            var rise = ((Elapsed * 40f) + (i * 13f)) % 50f;
            var bottom = _center + new Vector2(x, 20f - rise);
            var points = new Vector2[6];
            for (var j = 0; j < points.Length; j++)
            {
                points[j] = bottom + new Vector2(Mathf.Sin((j * 1.4f) + (Elapsed * 8f) + i) * 4f, -j * 6f);
            }

            DrawPolyline(points, Main(0.45f * _grow * (1f - (rise / 50f))), 2f, antialiased: true);
        }
    }

    private readonly record struct Puff(Vector2 At, float Size, float Phase, float Delay, bool Light);
}
