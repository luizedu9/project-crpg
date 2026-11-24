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

    /// <summary>
    /// Requirement, not a cost: the caster's thermal must be at least this to cast (Cauterize +2: the caster must be hot).
    /// Checked before paying (<c>TooCold</c>); null = none (MAGIC_SPEC §4.2).
    /// </summary>
    public int? ThermalAtLeast { get; init; }

    /// <summary>
    /// Target precondition: the target must have this condition (Detonate: <c>overheated</c>, Shatter: <c>frostbite</c>);
    /// otherwise the cast is refused (<c>TargetLacksCondition</c>). Null = none.
    /// </summary>
    public string? TargetCondition { get; init; }

    /// <summary>
    /// Area of effect (Fireball, Cone of Cold; MAGIC_SPEC §7.21): the spell targets a cell and hits every living unit on
    /// the area's cells — a roll per enemy, allies and objects always hit; the caster's consequence is paid once per unit
    /// in the area. Null = a single target.
    /// </summary>
    public SpellArea? Area { get; init; }
}
