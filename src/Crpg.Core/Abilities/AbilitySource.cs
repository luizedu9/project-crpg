namespace Crpg.Core.Abilities;

/// <summary>Where an ability comes from (Rulebook §3).</summary>
public enum AbilitySource
{
    /// <summary>Granted by a weapon; usable while that weapon is in hand.</summary>
    Weapon,

    /// <summary>Belongs to the body (e.g. a bite); always usable.</summary>
    Innate,

    /// <summary>A known spell: energy cost, school and effects (Rulebook §9).</summary>
    Spell,

    /// <summary>
    /// Every hero's help to a Downed ally (Stabilize, Administer; Rulebook §3.3): no roll, no damage, no energy cost.
    /// Granted by the rules (<c>RulesConfig</c>), not by content.
    /// </summary>
    Aid,
}
