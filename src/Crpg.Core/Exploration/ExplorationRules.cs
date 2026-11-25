namespace Crpg.Core.Exploration;

/// <summary>Exploration numbers (PROJECT_SPEC §3.15.3, §1.4); <c>RulesConfig.Exploration</c>.</summary>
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

    /// <summary>Movement budget of one follower step search (it walks toward the unit ahead of it).</summary>
    public int FollowerSearchCost { get; init; } = 40;

    /// <summary>Fewest world ticks between two actions of a patrolling enemy (PROJECT_SPEC §3.15.6).</summary>
    public int PatrolMinTicks { get; init; } = 5;

    /// <summary>Most world ticks between two actions of a patrolling enemy.</summary>
    public int PatrolMaxTicks { get; init; } = 10;
}
