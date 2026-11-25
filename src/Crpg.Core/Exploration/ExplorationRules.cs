namespace Crpg.Core.Exploration;

/// <summary>Exploration numbers (EXPLORATION_SPEC §1.3, §1.4); <c>RulesConfig.Exploration</c>.</summary>
public sealed record ExplorationRules
{
    /// <summary>The spec's numbers.</summary>
    public static ExplorationRules Default { get; } = new();

    /// <summary>How far an enemy sees (octagonal cells).</summary>
    public int VisionRange { get; init; } = 8;

    /// <summary>The vision cone's full angle in degrees, centered on the facing.</summary>
    public double VisionAngle { get; init; } = 90;

    /// <summary>Exploring enemies within this octagonal distance of the spotter join its combat.</summary>
    public int JoinRadius { get; init; } = 10;

    /// <summary>Ticks the followers keep walking after the leader stopped, to close up behind it.</summary>
    public int FollowerCatchUpTicks { get; init; } = 30;

    /// <summary>Movement budget of one follower step search (it walks toward the unit ahead of it).</summary>
    public int FollowerSearchCost { get; init; } = 40;
}
