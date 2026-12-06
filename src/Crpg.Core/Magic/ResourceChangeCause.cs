namespace Crpg.Core.Magic;

/// <summary>Why a resource pool changed.</summary>
public enum ResourceChangeCause
{
    /// <summary>Paid as a spell cost.</summary>
    Cost,

    /// <summary>Earned by play (Strides, weapon hits, Braced; Heat from cold spells, Rulebook §9.5).</summary>
    Gain,

    /// <summary>A pool reset to 0: after combat, or Heat and kinetic when the unit is Downed (Rulebook §9.4, §9.5).</summary>
    Decay,

    /// <summary>A consumable's effect on its user (a Mana Shard's mana, Rulebook §8).</summary>
    Item,

    /// <summary>Attunement after a victory (Rulebook §9.3).</summary>
    Attunement,

    /// <summary>The components filled up again at a combat's end (Rulebook §9.8).</summary>
    Refill,

    /// <summary>A debug cheat set it (<c>CheatCommand</c>, PROJECT_SPEC §4.12).</summary>
    Cheat,
}
