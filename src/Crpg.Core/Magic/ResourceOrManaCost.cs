using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Resource first: give <paramref name="Amount"/> of <paramref name="Kind"/> if possible, otherwise pay
/// <paramref name="Mana"/> mana. When neither works, the resource's refusal reason is reported.
/// </summary>
public sealed record ResourceOrManaCost(EnergyKind Kind, int Amount, int Mana) : EnergyCost
{
    /// <inheritdoc />
    public override CostPlan Plan(Unit caster)
    {
        var resource = Energy.Give(caster, Kind, Amount);
        if (resource.IsAffordable)
        {
            return resource;
        }

        var mana = Energy.GiveMana(caster, Mana);
        return mana.IsAffordable ? mana : resource;
    }
}
