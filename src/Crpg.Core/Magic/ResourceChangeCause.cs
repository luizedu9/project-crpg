namespace Crpg.Core.Magic;

/// <summary>Why a resource pool changed.</summary>
public enum ResourceChangeCause
{
    /// <summary>Paid as a spell cost.</summary>
    Cost,

    /// <summary>Earned by play (steps walked, hits landed).</summary>
    Gain,

    /// <summary>End-of-turn decay.</summary>
    Decay,

    /// <summary>Moved by a spell effect (e.g. a bolt's heat reaching the target).</summary>
    Transfer,

    /// <summary>Thermal passed a limit and reset to 0 (Overheated / Frostbite, MAGIC_SPEC §3.3).</summary>
    Overload,

    /// <summary>A spell's consequence on its caster (Fire Bolt cools the caster, Ice Grasp warms it).</summary>
    Consequence,
}
