using Crpg.Core.Terrain;

namespace Crpg.Core.Units;

/// <summary>
/// What makes a unit an object (Rulebook §4.8): no turns, no side; it occupies its cells, blocks movement and sight,
/// is hit automatically and applies its own Resistance. Cryo Barriers also have a temperature that rises every round
/// until they melt (Rulebook §12.4).
/// </summary>
/// <param name="StartThermal">Thermal when created (Cryo Barrier −4).</param>
/// <param name="MeltThermal">At this thermal or above it melts (Cryo Barrier 0); null = it never melts.</param>
/// <param name="ThermalPerRound">Thermal change at the end of every round (Cryo Barrier +1).</param>
public sealed record BattleObject(int StartThermal = 0, int? MeltThermal = null, int ThermalPerRound = 0)
{
    /// <summary>The ground its cells become when it is destroyed or melts (Cryo Barrier: water; stone: rubble).</summary>
    public GroundState? Leaves { get; init; }

    /// <summary>It stays when the combat ends (stone, Rulebook §18); otherwise it melts away.</summary>
    public bool LastsAfterCombat { get; init; }
}
