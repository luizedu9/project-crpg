using Crpg.Game.Presentation.Units;
using Godot;

namespace Crpg.Game.Presentation.Feedback;

/// <summary>An ability effect scene (projectile, impact…) looked up by <c>VisualId</c> (PROJECT_SPEC §7). Frees itself when done.</summary>
public interface IAbilityEffect
{
    /// <summary>How the caster's body moves for a spell with this effect (weapon and innate abilities always strike).</summary>
    AbilityMotion Motion { get; }

    /// <summary>Plays from <paramref name="from"/> to <paramref name="to"/> (local to the feedback layer); completes on impact.</summary>
    Task PlayAsync(Vector2 from, Vector2 to);
}
