namespace Crpg.Core.Units;

/// <summary>
/// What makes a unit an ambient object (MAGIC_SPEC §7.5): its own temperature, which rises every round until it melts.
/// </summary>
/// <param name="StartThermal">Thermal when created (Ice Wall −4).</param>
/// <param name="MeltThermal">At this thermal or above it melts and is removed (Ice Wall 0).</param>
/// <param name="ThermalPerRound">Thermal change at the end of every round (Ice Wall +1).</param>
public sealed record AmbientObject(int StartThermal, int MeltThermal, int ThermalPerRound);
