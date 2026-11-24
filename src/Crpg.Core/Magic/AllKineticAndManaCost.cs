using Crpg.Core.Battle.Validation;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Spend <b>all</b> the caster's kinetic (at least <paramref name="Minimum"/>) and pay <paramref name="Mana"/> mana
/// (Momentum Strike, MAGIC_SPEC §7.8). Both parts or nothing.
/// </summary>
public sealed record AllKineticAndManaCost(int Minimum, int Mana) : EnergyCost
{
    /// <inheritdoc />
    public override CostPlan Plan(Unit caster)
    {
        ArgumentNullException.ThrowIfNull(caster);
        var kinetic = caster.Kinetic.Value;
        if (kinetic < Minimum)
        {
            return CostPlan.Refuse(ValidationReason.NotEnoughResources);
        }

        var mana = Energy.GiveMana(caster, Mana);
        return mana.IsAffordable
            ? CostPlan.Pay([new PoolChange(PoolKind.Kinetic, -kinetic), .. mana.Changes])
            : mana;
    }
}
