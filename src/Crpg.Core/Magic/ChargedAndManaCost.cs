using Crpg.Core.Battle;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Spend one <paramref name="ConditionId"/> (Charged) and <paramref name="Mana"/> mana (Light, Rulebook §15): the Charged
/// is taken from the caster or from any living unit (any side, not an object) within <paramref name="Reach"/> cells, no
/// line of sight needed. The caster may pick which unit pays (by its cell); otherwise it is taken in the suggested order
/// (<see cref="Sources"/>). Refusals: <c>NoChargeToSpend</c>, then <c>NotEnoughResources</c> for mana.
/// </summary>
public sealed record ChargedAndManaCost(int Mana, string ConditionId = "charged", int Reach = 2) : EnergyCost
{
    /// <summary>The mana part only: the Charged needs the battle (<see cref="Plan(Unit, IReadOnlyBattleState)"/>).</summary>
    public override CostPlan Plan(Unit caster) => Energy.GiveMana(caster, Mana);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state) => Plan(caster, state, []);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state, IReadOnlyList<GridPos> chosen)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(chosen);
        var sources = Sources(state, caster);
        var payer = sources.FirstOrDefault(u => chosen.Contains(u.Position)) ?? sources.FirstOrDefault();
        if (payer is null)
        {
            return CostPlan.Refuse(ValidationReason.NoChargeToSpend);
        }

        var mana = Energy.GiveMana(caster, Mana);
        return mana.IsAffordable ? mana with { SpentCondition = (payer.Id, ConditionId) } : mana;
    }

    /// <summary>
    /// The units whose <see cref="ConditionId"/> <paramref name="caster"/> could spend, in the suggested order: itself,
    /// then its allies, then the others — each group nearest first, ties row then column.
    /// </summary>
    public IReadOnlyList<Unit> Sources(IReadOnlyBattleState state, Unit caster)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        return state.Units
            .Where(u => u.IsAlive && !u.IsObject && u.HasCondition(ConditionId)
                && Octagonal.Distance(caster.Position, u.Position) <= Reach)
            .OrderBy(u => u.Id == caster.Id ? 0 : u.Faction == caster.Faction ? 1 : 2)
            .ThenBy(u => Octagonal.Distance(caster.Position, u.Position))
            .ThenBy(u => u.Position.Y)
            .ThenBy(u => u.Position.X)
            .ToList();
    }
}
