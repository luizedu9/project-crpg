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

    /// <summary>Where the unit looks at the start (its vision cone in exploration, Rulebook §18).</summary>
    [Export] public Facing Facing { get; set; } = Facing.East;

    /// <summary>
    /// How far (octagonal) an enemy wanders from <see cref="Cell"/> on patrol outside combat (Rulebook §18);
    /// 0 = stands still. Only enemies patrol.
    /// </summary>
    [Export] public int PatrolRadius { get; set; } = 2;

    /// <summary>Battle id; empty generates <c>&lt;unit id&gt;-&lt;n&gt;</c>.</summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>
    /// Spawns the Elite version of the unit (Rulebook §19: HP × 2.5, Defense +1, +1 damage, an extra Standard Vitality
    /// Salve — <c>Crpg.Core.Units.EliteTemplate</c>); for non-hero creatures only.
    /// </summary>
    [Export] public bool Elite { get; set; }

    /// <summary>
    /// Lies hidden in ambush (Rulebook §18): not shown, its vision cone not drawn, until it joins a combat. Enemies of
    /// exploration encounters only; give it <see cref="PatrolRadius"/> 0.
    /// </summary>
    [Export] public bool Hidden { get; set; }
}
