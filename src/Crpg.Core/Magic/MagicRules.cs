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

    /// <summary>Kinetic pool maximum (starts at 0).</summary>
    public int KineticMax { get; init; } = 8;

    /// <summary>Kinetic gained per cell stepped by a voluntary move.</summary>
    public int KineticPerStep { get; init; } = 1;

    /// <summary>Kinetic gained by the attacker when a melee or ranged attack hits.</summary>
    public int KineticPerHit { get; init; } = 2;

    /// <summary>End-of-turn kinetic: value / this (integer division).</summary>
    public int KineticDecayDivisor { get; init; } = 2;

    /// <summary>Thermal minimum (coldest).</summary>
    public int ThermalMin { get; init; } = -6;

    /// <summary>Thermal maximum (hottest).</summary>
    public int ThermalMax { get; init; } = 6;

    /// <summary>End-of-turn thermal change toward 0.</summary>
    public int ThermalDecayPerTurn { get; init; } = 1;

    /// <summary>
    /// Damage taken when thermal passes a limit (Rulebook §9.5). The conditions it gives (Overheated / Frostbite) are
    /// defined in <c>RulesConfig.Conditions</c>.
    /// </summary>
    public DiceExpression ThermalOverloadDamage { get; init; } = new(1, 4);

    /// <summary>
    /// A unit whose kinetic reaches its maximum becomes Charged (<c>RulesConfig.Conditions.Charged</c>, Rulebook §3.2):
    /// friction builds static.
    /// </summary>
    public bool ChargeAtFullKinetic { get; init; } = true;

    /// <summary>Extra cold a cooling effect gives a Wet unit (Flow, Rulebook §4.9): Ice Grasp −2 → −3.</summary>
    public int WetColdBonus { get; init; } = 1;

    /// <summary>How far from the caster a Flow water cost draws its wet cells (Rulebook §4.9).</summary>
    public int WaterReach { get; init; } = 3;

    /// <summary>How many round ends steam lasts (Rulebook §4.9): formed in round 3, it clears at the end of round 4.</summary>
    public int SteamRounds { get; init; } = 2;
}
