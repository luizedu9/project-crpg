using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>Pay <paramref name="Mana"/> mana.</summary>
public sealed record ManaCost(int Mana) : EnergyCost
{
    /// <inheritdoc />
    public override CostPlan Plan(Unit caster) => Energy.GiveMana(caster, Mana);
}
