namespace Crpg.Game.Presentation.Units;

/// <summary>How the user's body moves when it uses an ability (picks the sprite animation).</summary>
public enum AbilityMotion
{
    /// <summary>The attack swing (weapons, bites, melee spells).</summary>
    Strike,

    /// <summary>One hand thrust toward the target (bolts, touches, targeted spells).</summary>
    Cast,

    /// <summary>Both arms raised (auras, walls, spells around the caster).</summary>
    Raise,

    /// <summary>A wind-up and a sweep of the arm (whips, cones, throws).</summary>
    Sweep,
}
