using Crpg.Core.Terrain;

namespace Crpg.Core.Units;

/// <summary>
/// What makes a unit an object (Rulebook §4.8): no turns, no side; it occupies its cells, blocks movement and sight,
/// is hit automatically and applies its own Resistance. Objects gain no conditions and have no temperature.
/// </summary>
public sealed record BattleObject
{
    /// <summary>The ground its cells become when it is destroyed; null = bare ground (Solidify's stone).</summary>
    public GroundState? Leaves { get; init; }

    /// <summary>It stays when the combat ends (stone, Rulebook §18); otherwise it goes away (<c>ObjectMelted</c>).</summary>
    public bool LastsAfterCombat { get; init; }
}
