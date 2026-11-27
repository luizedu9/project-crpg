using Crpg.Core.Battle.Validation;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Pay <paramref name="Reagents"/> from the caster's own bag and <paramref name="Mana"/> mana (Chemistry, Rulebook §8.5,
/// §17): all or nothing. Refusals: <c>NotEnoughReagents</c>, then <c>NotEnoughResources</c> for mana. The plan's
/// <see cref="CostPlan.Reagents"/> are spent by <c>StateOps.PayCost</c> (<c>ReagentSpent</c>).
/// </summary>
public sealed record ReagentAndManaCost(IReadOnlyList<ReagentCost> Reagents, int Mana) : EnergyCost
{
    /// <inheritdoc />
    public override CostPlan Plan(Unit caster)
    {
        ArgumentNullException.ThrowIfNull(caster);
        if (Reagents.Any(r => caster.Inventory.CountInBag(r.ItemId) < r.Count))
        {
            return CostPlan.Refuse(ValidationReason.NotEnoughReagents);
        }

        var mana = Energy.GiveMana(caster, Mana);
        return mana.IsAffordable ? mana with { Reagents = Reagents } : mana;
    }
}
