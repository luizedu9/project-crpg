namespace Crpg.Core.Magic;

/// <summary>Why a resource pool changed.</summary>
public enum ResourceChangeCause
{
    /// <summary>Paid as a spell cost.</summary>
    Cost,

    /// <summary>Earned by play (Strides, weapon hits, Absorb Impact).</summary>
    Gain,

    /// <summary>End-of-turn decay.</summary>
    Decay,

    /// <summary>Moved by a spell effect (e.g. a bolt's heat reaching the target).</summary>
    Transfer,

    /// <summary>Thermal passed a limit and reset to 0 (Overheated / Frostbite, Rulebook §9.5).</summary>
    Overload,

    /// <summary>A spell's consequence on its caster (Thermal Bolt cools the caster, Ice Grasp warms it).</summary>
    Consequence,

    /// <summary>An object warming at the end of a round (a Cryo Barrier's +1, Rulebook §12.4).</summary>
    Ambient,

    /// <summary>A burning cell's heat on a unit entering it or starting its turn there (Rulebook §4.9).</summary>
    Terrain,

    /// <summary>A consumable's effect on its user (a Mana Shard's mana, Rulebook §8).</summary>
    Item,

    /// <summary>Attunement after a victory (Rulebook §9.3).</summary>
    Attunement,
}
