using Crpg.Core.Units;

namespace Crpg.Core.Conditions;

/// <summary>A condition on a unit right now.</summary>
/// <param name="Definition">What it is and does.</param>
/// <param name="TurnsLeft">Turns of its <see cref="Clock"/> still to come in which it is active.</param>
/// <param name="AppliedThisTurn">
/// True when it was applied during its clock's turn: that turn's end doesn't count, only future turns do.
/// </param>
public sealed record ActiveCondition(ConditionDefinition Definition, int TurnsLeft, bool AppliedThisTurn)
{
    /// <summary>
    /// The unit whose turns count it down (Rulebook §7): the caster, for a condition from one's own spell or from an
    /// ally's spell aimed at the bearer; otherwise the bearer.
    /// </summary>
    public UnitId Clock { get; init; }

    /// <summary>Stacks held (1 unless <see cref="ConditionDefinition.Stacks"/>).</summary>
    public int Stacks { get; init; } = 1;

    /// <summary>The Might of the unit that gave it (Radiated's blast adds the caster's Might, Rulebook §7); 0 = none.</summary>
    public int SourceMight { get; init; }

    /// <summary>
    /// The dice steps of the unit that gave it (its level, Rulebook §3.4): Poisoned, Radiated, Braced, Accelerated,
    /// Superconductor and Searing Weapon roll their dice that many sizes bigger; 0 = base dice.
    /// </summary>
    public int DiceSteps { get; init; }

    /// <summary>The definition's effects with their dice <see cref="DiceSteps"/> sizes bigger.</summary>
    public IEnumerable<ConditionEffect> Effects(int sidesPerStep) =>
        DiceSteps <= 0 ? Definition.Effects : Definition.Effects.Select(e => e.WithDiceSteps(DiceSteps, sidesPerStep));
}
