using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>The spell part of an ability (PROJECT_SPEC §4.5): school, energy cost, ordered effects and consequence.</summary>
/// <param name="School">Kinetic, Thermal, Electric or Flow.</param>
/// <param name="Cost">
/// What casting pays: always mana, plus kinetic for the Kinetic school; a Thermal spell may also pay heat or cold
/// (<see cref="ThermalAndManaCost"/>: Flashpoint 4 heat); a Flow water spell pays wet cells (<see cref="WaterAndManaCost"/>).
/// </param>
/// <param name="Effects">Applied in order on success.</param>
/// <param name="CasterThermal">
/// Consequence on the caster's own thermal after the spell resolves, hit or miss, once per cast — also for an area
/// (Thermal Bolt −3: the caster gave heat; Ice Grasp +3; Gust −1; Freeze +2). Never blocks the cast; passing a limit
/// overloads the caster (Rulebook §9.5). Only spells that pay no thermal have one (0 with a
/// <see cref="ThermalAndManaCost"/>).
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
    /// Area of effect (Flashpoint, Endothermic Cone, Gust, Tidal Wave, Freeze; Rulebook §4.7): the spell targets a cell and
    /// hits every living unit on the area's cells — a roll per unit (allies included for harmful effects), objects always
    /// hit. Null = a single target.
    /// </summary>
    public SpellArea? Area { get; init; }

    /// <summary>
    /// The cost includes the target's <see cref="TargetCondition"/>: it is spent once the cost is paid, whatever the roll
    /// (Flare: "1 Mana + target's Charged", Rulebook §15).
    /// </summary>
    public bool SpendsTargetCondition { get; init; }

    /// <summary>
    /// A condition the caster gains after the cast, hit or miss (Bend Light and Shroud make the caster Charged, Rulebook
    /// §15). Null = none.
    /// </summary>
    public string? CasterCondition { get; init; }

    /// <summary>The area never affects its caster (Tremor: "every other unit", Rulebook §16).</summary>
    public bool SparesCaster { get; init; }

    /// <summary>
    /// Lightning (Rulebook §14): the condition it travels through (<c>charged</c>; Wet conducts too). Every unit the
    /// lightning hits loses it (grounded). Null = not lightning.
    /// </summary>
    public string? Conductor { get; init; }

    /// <summary>
    /// Arc Discharge (Rulebook §14): after a Hit, the lightning jumps to a Charged or Wet enemy within this many cells of
    /// the last unit hit; 0 = no jumps.
    /// </summary>
    public int JumpRange { get; init; }

    /// <summary>Arc Discharge: most jumps after the first target (3).</summary>
    public int MaxJumps { get; init; }

    /// <summary>Arc Discharge: each jump's damage dice (<c>1d6</c>; + the caster's Might), rolled with the jump's own d20.</summary>
    public DiceExpression? JumpDamage { get; init; }

    /// <summary>
    /// The spell takes a second unit target (Conduit Line; Rulebook §14): both obey the target rule and
    /// <see cref="TargetCondition"/>, are in range and sight of the caster, differ, and see each other.
    /// </summary>
    public bool SecondTarget { get; init; }

    /// <summary>
    /// A two-target spell's targets must be within this distance of each other (Shift Mass: 6, Rulebook §11); 0 = no
    /// limit. Only lightning (a <see cref="Conductor"/>) needs them to see each other.
    /// </summary>
    public int PairRange { get; init; }
}
