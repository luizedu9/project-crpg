using Crpg.Core.Grid;
using Crpg.Core.Units;
using Godot;

namespace Crpg.Game.Data;

/// <summary>One unit placed by an encounter: which unit, which side, which starting cell.</summary>
[GlobalClass]
public partial class UnitSpawnResource : Resource
{
    /// <summary>The unit to spawn.</summary>
    [Export] public UnitResource Unit { get; set; } = null!;

    /// <summary>Side it fights for.</summary>
    [Export] public Faction Faction { get; set; }

    /// <summary>Starting cell (must be walkable and free).</summary>
    [Export] public Vector2I Cell { get; set; }

    /// <summary>Where the unit looks at the start (its vision cone in exploration, EXPLORATION_SPEC §1.3).</summary>
    [Export] public Facing Facing { get; set; } = Facing.East;

    /// <summary>Battle id; empty generates <c>&lt;unit id&gt;-&lt;n&gt;</c>.</summary>
    [Export] public string Id { get; set; } = "";
}
