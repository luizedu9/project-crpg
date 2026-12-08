using Crpg.Core.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>A spell's energy cost (Rulebook §9.2). The Action is always paid in addition and is not part of it.</summary>
public abstract record EnergyCost
{
    /// <summary>What paying this cost would change on <paramref name="caster"/> now, or why it can't.</summary>
    public abstract CostPlan Plan(Unit caster);

    /// <summary>
    /// What paying this cost would change now in <paramref name="state"/>: the same as <see cref="Plan(Unit)"/> unless the
    /// cost reads the battle (a Draw's Charged units, <see cref="ChargeCost"/>). Rules always plan through this one.
    /// </summary>
    public virtual CostPlan Plan(Unit caster, IReadOnlyBattleState state) => Plan(caster);

    /// <summary>
    /// The plan when the caster picked some of the cells the cost takes (<paramref name="chosen"/>; a Draw's Charged
    /// units, <see cref="ChargeCost"/>): the same as <see cref="Plan(Unit, IReadOnlyBattleState)"/> for other costs.
    /// </summary>
    public virtual CostPlan Plan(Unit caster, IReadOnlyBattleState state, IReadOnlyList<Grid.GridPos> chosen) =>
        Plan(caster, state);

    /// <summary>
    /// The plan when the spell also spends <paramref name="spent"/>'s own condition (Paralyze's target, Rulebook §9.7):
    /// that unit can't pay a <see cref="ChargeCost"/>'s Draw too. The same as
    /// <see cref="Plan(Unit, IReadOnlyBattleState, IReadOnlyList{Grid.GridPos})"/> for other costs.
    /// </summary>
    public virtual CostPlan Plan(
        Unit caster, IReadOnlyBattleState state, IReadOnlyList<Grid.GridPos> chosen, Unit? spent) =>
        Plan(caster, state, chosen);
}
