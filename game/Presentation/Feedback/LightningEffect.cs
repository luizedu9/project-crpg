using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>
/// Electric effect (PROJECT_SPEC §5): a jagged bolt from the caster (or the last unit reached) to the target that flickers
/// a few times and fades. Used for Spark, Arc Discharge, Lightning Bolt and each chain jump.
/// </summary>
public partial class LightningEffect : Node2D, IAbilityEffect
{
    private readonly RandomNumberGenerator _random = new();
    private Vector2[] _points = [];
    private Vector2 _from;
    private Vector2 _to;

    /// <inheritdoc />
    [Export] public AbilityMotion Motion { get; set; } = AbilityMotion.Cast;

    /// <summary>Bolt color.</summary>
    [Export] public Color Color { get; set; } = new("91ebff");

    /// <summary>Line width in pixels.</summary>
    [Export] public float Width { get; set; } = 3f;

    /// <summary>Bends in the bolt.</summary>
    [Export] public int Segments { get; set; } = 7;

    /// <summary>Largest sideways offset of a bend, in pixels.</summary>
    [Export] public float Jitter { get; set; } = 10f;

    /// <summary>Times the bolt is redrawn with new bends.</summary>
    [Export] public int Flickers { get; set; } = 3;

    /// <summary>Seconds per flicker.</summary>
    [Export] public float FlickerSeconds { get; set; } = 0.05f;

    /// <summary>Fade-out time after the last flicker.</summary>
    [Export] public float FadeSeconds { get; set; } = 0.15f;

    /// <inheritdoc />
    public async Task PlayAsync(Vector2 from, Vector2 to)
    {
        (_from, _to) = (from, to);
        for (var i = 0; i < Flickers; i++)
        {
            Reshape();
            await ToSignal(GetTree().CreateTimer(FlickerSeconds), SceneTreeTimer.SignalName.Timeout);
        }

        var tween = CreateTween();
        tween.TweenProperty(this, "modulate:a", 0f, FadeSeconds);
        await ToSignal(tween, Tween.SignalName.Finished);
        QueueFree();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (_points.Length < 2)
        {
            return;
        }

        DrawPolyline(_points, Color with { A = 0.35f }, Width * 3, antialiased: true);
        DrawPolyline(_points, Color, Width, antialiased: true);
    }

    private void Reshape()
    {
        var segments = Math.Max(2, Segments);
        var normal = (_to - _from).Orthogonal().Normalized();
        _points = new Vector2[segments + 1];
        for (var i = 0; i <= segments; i++)
        {
            var along = _from.Lerp(_to, (float)i / segments);
            var edge = i == 0 || i == segments;
            _points[i] = edge ? along : along + (normal * _random.RandfRange(-Jitter, Jitter));
        }

        QueueRedraw();
    }
}
