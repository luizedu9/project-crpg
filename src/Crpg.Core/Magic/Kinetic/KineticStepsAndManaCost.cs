using Crpg.Core.Battle.Validation;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Spend the caster's kinetic in whole steps of <paramref name="Step"/> — as many as it has, at least one — and pay
/// <paramref name="Mana"/> mana (Momentum Strike, Rulebook §10); the points left over stay. Both parts or nothing.
/// </summary>
public sealed record KineticStepsAndManaCost(int Step, int Mana) : EnergyCost
{
    /// <inheritdoc />
    public override CostPlan Plan(Unit caster)
    {
        ArgumentNullException.ThrowIfNull(caster);
        var step = Math.Max(1, Step);
        var spent = caster.Kinetic.Value / step * step;
        if (spent == 0)
        {
            return CostPlan.Refuse(ValidationReason.NotEnoughResources);
        }

        return Energy.Combine([new PoolChange(PoolKind.Kinetic, -spent)], Energy.GiveMana(caster, Mana));
    }
}
