namespace Crpg.Core.Abilities;

/// <summary>
/// The outcome tier of an attack roll (Rulebook §2.2), lowest first: a downgrade moves one step down
/// (<c>Critical → Hit → Graze → Miss</c>).
/// </summary>
public enum RollOutcome
{
    /// <summary>Natural 1, or the total is at most Defense − 5: no effect on the target.</summary>
    Miss,

    /// <summary>The total is from Defense − 4 to Defense − 1: half damage, reduced effects, never a condition.</summary>
    Graze,

    /// <summary>The total reaches Defense: full effect.</summary>
    Hit,

    /// <summary>A natural 20: full effect and doubled damage dice.</summary>
    Critical,
}
