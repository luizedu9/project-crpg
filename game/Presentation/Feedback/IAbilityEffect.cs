using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>An ability effect scene (projectile, impact…) looked up by <c>VisualId</c> (spec §7.5). Frees itself when done.</summary>
public interface IAbilityEffect
{
    /// <summary>Plays from <paramref name="from"/> to <paramref name="to"/> (local to the feedback layer); completes on impact.</summary>
    Task PlayAsync(Vector2 from, Vector2 to);
}
