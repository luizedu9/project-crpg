namespace Crpg.Core.Abilities;

/// <summary>Turn resource an ability consumes (spec §3.5, §3.9).</summary>
public enum AbilityCost
{
    /// <summary>The unit's one Action per turn.</summary>
    Action,

    /// <summary>The unit's one bonus action per turn (Haste).</summary>
    BonusAction,

    /// <summary>
    /// The unit's one reaction per round (spec §3.9): a reaction spell (Accelerate Shot, Deflect, Absorb Impact) is never
    /// cast with a command; it is offered when its trigger happens (MAGIC_SPEC §7.13).
    /// </summary>
    Reaction,
}
