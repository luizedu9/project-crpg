using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>Give <paramref name="Amount"/> of <paramref name="Kind"/> (kinetic, heat or cold); no mana fallback.</summary>
public sealed record ResourceCost(EnergyKind Kind, int Amount) : EnergyCost
{
    /// <inheritdoc />
    public override CostPlan Plan(Unit caster) => Energy.Give(caster, Kind, Amount);
}
