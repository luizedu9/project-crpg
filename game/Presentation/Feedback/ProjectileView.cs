using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>v1 projectile (arrow, javelin): a short line flying from user to target at constant speed.</summary>
public partial class ProjectileView : Node2D, IAbilityEffect
{
    /// <inheritdoc />
    [Export] public AbilityMotion Motion { get; set; } = AbilityMotion.Strike;

    /// <summary>Flight speed in pixels per second.</summary>
    [Export] public float Speed { get; set; } = 1400f;

    /// <summary>Drawn length of the projectile.</summary>
    [Export] public float Length { get; set; } = 22f;

    /// <summary>Line width.</summary>
    [Export] public float Width { get; set; } = 3f;

    /// <summary>Projectile color.</summary>
    [Export] public Color Color { get; set; } = new("e8e0c8");

    /// <inheritdoc />
    public async Task PlayAsync(Vector2 from, Vector2 to)
    {
        Position = from;
        Rotation = (to - from).Angle();
        var seconds = Mathf.Max(from.DistanceTo(to) / Speed, 0.05f);
        var tween = CreateTween();
        tween.TweenProperty(this, "position", to, seconds);
        await ToSignal(tween, Tween.SignalName.Finished);
        QueueFree();
    }

    /// <inheritdoc />
    public override void _Draw() => DrawLine(new Vector2(-Length, 0), Vector2.Zero, Color, Width, antialiased: true);
}
