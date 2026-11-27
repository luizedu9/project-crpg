using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Magic rule numbers (Rulebook §3.2, §5.3, PROJECT_SPEC §4.9); part of <c>RulesConfig</c>. Max mana is not here: it belongs to each
/// character (<c>UnitDefinition.MaxMana</c>, Rulebook §9.3). Mana does not regenerate.
/// </summary>
public sealed record MagicRules
{
    /// <summary>The spec's numbers.</summary>
    public static MagicRules Default { get; } = new();

    /// <summary>Kinetic pool maximum before Might (Rulebook §3.2: <c>8 + Might</c>; starts at 0, never decays).</summary>
    public int KineticMax { get; init; } = 8;

    /// <summary>Kinetic gained once per Stride action that ends at least <see cref="StrideKineticDistance"/> cells away (Rulebook §9.4).</summary>
    public int KineticPerStride { get; init; } = 2;

    /// <summary>How far (Rulebook §4.2) from its start a Stride action must end to give kinetic.</summary>
    public int StrideKineticDistance { get; init; } = 2;

    /// <summary>Kinetic for a melee or unarmed weapon Hit (Rulebook §8.2).</summary>
    public int KineticMeleeHit { get; init; } = 4;

    /// <summary>Kinetic for a melee or unarmed weapon Graze.</summary>
    public int KineticMeleeGraze { get; init; } = 2;

    /// <summary>Kinetic for a ranged weapon Hit.</summary>
    public int KineticRangedHit { get; init; } = 2;

    /// <summary>Kinetic for a ranged weapon Graze.</summary>
    public int KineticRangedGraze { get; init; } = 1;

    /// <summary>Spending this much kinetic or more on one spell makes the caster Charged (Rulebook §9.4).</summary>
    public int ChargedKineticSpent { get; init; } = 5;

    /// <summary>Thermal minimum before Resilience (coldest; Rulebook §3.2: <c>−(6 + Resilience)</c>).</summary>
    public int ThermalMin { get; init; } = -6;

    /// <summary>Thermal maximum before Resilience (hottest; <c>6 + Resilience</c>).</summary>
    public int ThermalMax { get; init; } = 6;

    /// <summary>End-of-turn thermal change toward 0.</summary>
    public int ThermalDecayPerTurn { get; init; } = 1;

    /// <summary>
    /// Damage taken when thermal passes a limit (Rulebook §9.5). The conditions it gives (Overheated / Frostbite) are
    /// defined in <c>RulesConfig.Conditions</c>.
    /// </summary>
    public DiceExpression ThermalOverloadDamage { get; init; } = new(1, 4);

    /// <summary>
    /// How far a Fire (+) or Ice (−) hit that lists no thermal shift moves an object's temperature (Cryo Barrier,
    /// Rulebook §12.4).
    /// </summary>
    public int ObjectElementShift { get; init; } = 1;

    /// <summary>Extra cold a cooling effect gives a Wet unit (Flow, Rulebook §4.9): Ice Grasp −3 → −4.</summary>
    public int WetColdBonus { get; init; } = 1;

    /// <summary>How far from the caster a Flow water cost draws its wet cells (Rulebook §4.9).</summary>
    public int WaterReach { get; init; } = 3;
}
