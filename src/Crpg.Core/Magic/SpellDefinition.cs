using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>The spell part of an ability (PROJECT_SPEC §4.5): school, energy cost and ordered effects.</summary>
/// <param name="School">Kinetic, Thermal, Electric, Atmosphere…</param>
/// <param name="Cost">
/// What casting pays (Rulebook §9.2): always mana, plus kinetic for the Kinetic school; a Thermal fire spell also pays Heat
/// (<see cref="ResourceAndManaCost"/> with <see cref="EnergyKind.Heat"/>: Flashpoint 5); Electric and Waves spells may
/// Draw Charged (<see cref="ChargeCost"/>), Chemistry and Transmutation spells pay components (<see cref="ComponentCost"/>).
/// </param>
/// <param name="Effects">Applied in order on success.</param>
public sealed record SpellDefinition(SpellSchool School, EnergyCost Cost, IReadOnlyList<SpellEffect> Effects)
{
    /// <summary>
    /// Target precondition: the target must have this condition (Detonate: <c>overheated</c>, Shatter: <c>frostbite</c>);
    /// otherwise the cast is refused (<c>TargetLacksCondition</c>). Null = none.
    /// </summary>
    public string? TargetCondition { get; init; }

    /// <summary>
    /// Area of effect (Flashpoint, Endothermic Cone, Flame Line, Gravity Well; Rulebook §4.7): the spell targets a cell and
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

    /// <summary>The area never affects its caster (Resonant Pulse: "every other unit", Rulebook §15).</summary>
    public bool SparesCaster { get; init; }

    /// <summary>The area affects only the caster's enemies (Sweep: "every enemy within 1", Rulebook §10).</summary>
    public bool EnemiesOnly { get; init; }

    /// <summary>The area affects only the caster and its allies (Panacea: "you and each ally in the area", Rulebook §16).</summary>
    public bool AlliesOnly { get; init; }

    /// <summary>
    /// Fewer action tokens while another school helps (Crystallize: `◆` on or next to ice, or Chilled; Rulebook §16).
    /// Null = always the ability's own tokens.
    /// </summary>
    public TokenDiscount? CheapTokens { get; init; }

    /// <summary>
    /// The area affects only units holding this condition (e.g. every Scorched enemy; no content uses it now); null = any.
    /// </summary>
    public string? AreaCondition { get; init; }

    /// <summary>
    /// Lightning (Rulebook §14): the condition it travels through (<c>charged</c>; Wet and Superconductor conduct too).
    /// Lightning grounds the Charged units it Hits (<see cref="IsGrounding"/>). Null = not lightning.
    /// </summary>
    public string? Conductor { get; init; }

    /// <summary>
    /// Not lightning, but its Hits ground a Charged unit all the same (Thunderbolt, Paralyze; Rulebook §9.7).
    /// </summary>
    public bool Grounds { get; init; }

    /// <summary>
    /// Whether a Hit or Critical of this spell grounds a Charged unit (Rulebook §9.7): lightning, or <see cref="Grounds"/>.
    /// </summary>
    public bool IsGrounding => Grounds || Conductor is not null;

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
    /// The caster chooses which units the spell affects (Rulebook §11; <c>UseAbilityCommand.Chosen</c>, their cells):
    /// Levitate, among the units in its area; Drop, among the units within its reach that hold its condition. None
    /// chosen: every enemy among them (<see cref="CellChoices.ChosenUnits"/>). A chosen ally is never rolled against.
    /// </summary>
    public bool ChoosesUnits { get; init; }

    /// <summary>
    /// A two-target spell's targets must be within this distance of each other (Forked Spark: 3, Rulebook §14); 0 = no
    /// limit. Only lightning (a <see cref="Conductor"/>) needs them to see each other.
    /// </summary>
    public int PairRange { get; init; }

    /// <summary>
    /// The spell's tier (Rulebook §9.1): 1–5 for basic Tiers I–V, 6–8 for advanced Tiers A‑I–A‑III; 0 = no tier (always
    /// known). A hero knows a tiered spell only from the tier's level (<see cref="Units.LevelRules.HighestTier"/>).
    /// </summary>
    public int Tier { get; init; }

    /// <summary>
    /// The unit whose own condition this spell spends besides a Draw (Rulebook §9.7: "the target's Charged + Draw 1",
    /// Paralyze), so it can't pay the Draw too: <paramref name="target"/> when the spell needs the condition its
    /// <see cref="ChargeCost"/> draws; otherwise null.
    /// </summary>
    public Units.Unit? SpentTarget(Units.Unit? target) =>
        Cost is ChargeCost charge && TargetCondition == charge.ConditionId ? target : null;

    /// <summary>
    /// A sound spell (Rulebook §15: Resonant Pulse, Thunderclap, Hush): walls don't shelter its area
    /// (<c>BattleState.SoundMap</c>), and it can be cast while Blind. Its content needs no line of sight.
    /// </summary>
    public bool Sound { get; init; }

    /// <summary>
    /// The cost's plan for a cast at <paramref name="target"/> (<see cref="SpentTarget"/> can't pay a Draw); a Waves
    /// Draw may also take from <paramref name="area"/>, the units of its own area (<see cref="ChargeCost.FromArea"/>).
    /// </summary>
    public CostPlan PlanCost(
        Units.Unit caster,
        Battle.IReadOnlyBattleState state,
        IReadOnlyList<Grid.GridPos> chosen,
        Units.Unit? target,
        IReadOnlyCollection<Units.Unit>? area = null) =>
        Cost is ChargeCost charge
            ? charge.Plan(caster, state, chosen, SpentTarget(target), area)
            : Cost.Plan(caster, state, chosen, SpentTarget(target));
}
