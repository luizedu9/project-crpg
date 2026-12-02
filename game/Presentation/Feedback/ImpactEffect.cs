using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>Default effect: an expanding, fading ring at the target (used for melee and unknown visual ids).</summary>
public partial class ImpactEffect : Node2D, IAbilityEffect
{
    /// <inheritdoc />
    [Export] public AbilityMotion Motion { get; set; } = AbilityMotion.Strike;

    private float _radius;

    /// <summary>Final ring radius.</summary>
    [Export] public float MaxRadius { get; set; } = 26f;

    /// <summary>Animation length.</summary>
    [Export] public float Seconds { get; set; } = 0.18f;

    /// <summary>Ring color.</summary>
    [Export] public Color Color { get; set; } = new(1f, 1f, 1f, 0.9f);

    /// <inheritdoc />
    public async Task PlayAsync(Vector2 from, Vector2 to)
    {
        Position = to;
        var tween = CreateTween().SetParallel();
        tween.TweenMethod(Callable.From<float>(SetRadius), 4f, MaxRadius, Seconds);
        tween.TweenProperty(this, "modulate:a", 0f, Seconds);
        await ToSignal(tween, Tween.SignalName.Finished);
        QueueFree();
    }

    /// <inheritdoc />
    public override void _Draw() => DrawArc(Vector2.Zero, _radius, 0, Mathf.Tau, 32, Color, 3f, antialiased: true);

    private void SetRadius(float radius)
    {
        _radius = radius;
        QueueRedraw();
    }
}
