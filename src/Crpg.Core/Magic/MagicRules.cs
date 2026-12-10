using Crpg.Core.Dice;

namespace Crpg.Core.Magic;

/// <summary>
/// Magic rule numbers (Rulebook §3.2, §9.4–§9.6, PROJECT_SPEC §4.9); part of <c>RulesConfig</c>. Max mana is not here: it belongs to each
/// character (<c>UnitDefinition.MaxMana</c>, Rulebook §9.3). Mana does not regenerate.
/// </summary>
public sealed record MagicRules
{
    /// <summary>The spec's numbers.</summary>
    public static MagicRules Default { get; } = new();

    /// <summary>Whether a unit casts each spell at most once per turn (Rulebook §9.2); off only in rule tests.</summary>
    public bool SpellOncePerTurn { get; init; } = true;

    /// <summary>Kinetic pool maximum before Might (Rulebook §3.2: <c>8 + Might</c>; starts at 0, never decays).</summary>
    public int KineticMax { get; init; } = 8;

    /// <summary>
    /// Kinetic gained once per Stride action with a step that doesn't circle an enemy inside its opportunity-attack reach
    /// (Rulebook §9.4).
    /// </summary>
    public int KineticPerStride { get; init; } = 2;

    /// <summary>Kinetic for a melee or unarmed weapon attack on a unit, whatever the outcome (Rulebook §8.2).</summary>
    public int KineticMelee { get; init; } = 4;

    /// <summary>Kinetic for a ranged weapon attack on a unit, whatever the outcome.</summary>
    public int KineticRanged { get; init; } = 2;

    /// <summary>
    /// Lubrication (Rulebook §4.4): forced movement that enters an oiled or icy cell goes this many cells farther, once per
    /// movement.
    /// </summary>
    public int LubricationCells { get; init; } = 2;

    /// <summary>Spending this much kinetic or more on one spell makes the caster Charged (Rulebook §9.4).</summary>
    public int ChargedKineticSpent { get; init; } = 5;

    /// <summary>Heat pool maximum before Resilience and gear (Rulebook §9.5: <c>7 + Resilience</c>; starts at 0, never decays).</summary>
    public int HeatMax { get; init; } = 7;

    /// <summary>
    /// Each Chemistry component's maximum before gear (Rulebook §9.8: <c>0 … 3</c>; full every combat, refilled after it).
    /// </summary>
    public int ComponentMax { get; init; } = 3;

    /// <summary>
    /// The damage of an overload (Rulebook §9.6: a heating effect on a Scorched unit, Fire; a chilling effect on a Chilled
    /// one, Ice; no Might). The conditions it gives (Overheated / Frostbite) are in <c>RulesConfig.Conditions</c>.
    /// </summary>
    public DiceExpression OverloadDamage { get; init; } = new(1, 4);

}
