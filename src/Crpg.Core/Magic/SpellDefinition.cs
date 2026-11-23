namespace Crpg.Core.Magic;

/// <summary>The spell part of an ability (MAGIC_SPEC §5): school, energy cost, ordered effects and consequence.</summary>
/// <param name="School">Kinetic or Thermal.</param>
/// <param name="Cost">What casting pays: always mana, plus kinetic for the Kinetic school.</param>
/// <param name="Effects">Applied in order on success.</param>
/// <param name="CasterThermal">
/// Consequence on the caster's own thermal after the spell resolves, hit or miss (Fire Bolt −2: the caster gave heat;
/// Ice Grasp +2). Never blocks the cast; passing a limit overloads the caster (MAGIC_SPEC §3.3).
/// </param>
public sealed record SpellDefinition(
    SpellSchool School, EnergyCost Cost, IReadOnlyList<SpellEffect> Effects, int CasterThermal = 0)
{
    /// <summary>
    /// Requirement, not a cost: the caster's thermal must be at most this to cast (Ice Wall −4: the caster must be very
    /// cold). Checked before paying (<c>TooWarm</c>); null = none (MAGIC_SPEC §4.2).
    /// </summary>
    public int? ThermalAtMost { get; init; }
}
