namespace Crpg.Core.Magic;

/// <summary>The spell part of an ability (MAGIC_SPEC §5): school, energy cost, ordered effects and consequence.</summary>
/// <param name="School">Kinetic, Thermal or Electric.</param>
/// <param name="Cost">
/// What casting pays: always mana, plus kinetic for the Kinetic school; a Thermal spell may also pay heat or cold
/// (<see cref="ThermalAndManaCost"/>: Fireball 4 heat).
/// </param>
/// <param name="Effects">Applied in order on success.</param>
/// <param name="CasterThermal">
/// Consequence on the caster's own thermal after the spell resolves, hit or miss (Fire Bolt −2: the caster gave heat;
/// Ice Grasp +2). Never blocks the cast; passing a limit overloads the caster (MAGIC_SPEC §3.3). Only spells that pay
/// no thermal have one (0 with a <see cref="ThermalAndManaCost"/>).
/// </param>
public sealed record SpellDefinition(
    SpellSchool School, EnergyCost Cost, IReadOnlyList<SpellEffect> Effects, int CasterThermal = 0)
{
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

    /// <summary>
    /// Lightning (MAGIC_SPEC §7.23): the condition it travels through (<c>charged</c>). Every unit the spell's lightning
    /// reaches loses it (grounded), and units of the caster's side take no effects (they conduct). Null = not lightning.
    /// </summary>
    public string? Conductor { get; init; }

    /// <summary>
    /// Chain lightning (MAGIC_SPEC §7.26): after a hit, the lightning jumps to every unit with the <see cref="Conductor"/>
    /// within this many cells of a unit it already reached, nearest first; 0 = no jumps.
    /// </summary>
    public int JumpRange { get; init; }

    /// <summary>
    /// The spell takes a second unit target (Arc, Lodestone; MAGIC_SPEC §7.27): both obey the target rule and
    /// <see cref="TargetCondition"/>, are in range and sight of the caster, differ, and see each other.
    /// </summary>
    public bool SecondTarget { get; init; }
}
