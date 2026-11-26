namespace Crpg.Core.Units;

/// <summary>
/// What makes a unit an object (Rulebook §12.4): its own temperature, which rises every round until it melts.
/// </summary>
/// <param name="StartThermal">Thermal when created (Cryo Barrier −4).</param>
/// <param name="MeltThermal">At this thermal or above it melts and is removed (Cryo Barrier 0).</param>
/// <param name="ThermalPerRound">Thermal change at the end of every round (Cryo Barrier +1).</param>
public sealed record BattleObject(int StartThermal, int MeltThermal, int ThermalPerRound);
