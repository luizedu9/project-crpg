using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>Both: give <paramref name="Amount"/> of <paramref name="Kind"/> and pay <paramref name="Mana"/> mana.</summary>
public sealed record ResourceAndManaCost(EnergyKind Kind, int Amount, int Mana) : EnergyCost
{
    /// <inheritdoc />
    public override CostPlan Plan(Unit caster)
    {
        var resource = Energy.Give(caster, Kind, Amount);
        if (!resource.IsAffordable)
        {
            return resource;
        }

        return Energy.Combine(resource.Changes, Energy.GiveMana(caster, Mana));
    }
}
