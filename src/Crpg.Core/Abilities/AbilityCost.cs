namespace Crpg.Core.Abilities;

/// <summary>Turn resource an ability consumes (spec §3.5, §3.9).</summary>
public enum AbilityCost
{
    /// <summary>The unit's one Action per turn.</summary>
    Action,

    /// <summary>The unit's one bonus action per turn (no content uses it yet).</summary>
    BonusAction,
}
