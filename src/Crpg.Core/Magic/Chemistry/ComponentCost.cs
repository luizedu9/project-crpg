using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Chemistry's cost (Rulebook §9.2, §9.8): <paramref name="Catalyst"/>, <paramref name="Solvent"/> and
/// <paramref name="Precipitate"/> from the caster's own component pools, and <paramref name="Mana"/> mana; all or nothing.
/// Refusals: <c>NotEnoughComponents</c> (also without the pools), then <c>NotEnoughResources</c> for mana.
/// </summary>
public sealed record ComponentCost(int Catalyst, int Solvent, int Precipitate, int Mana) : EnergyCost
{
    /// <summary>The components this cost asks for, by pool, leaving out the zeros (Catalyst, Solvent, Precipitate).</summary>
    public IReadOnlyList<PoolChange> Components =>
        new[]
            {
                new PoolChange(PoolKind.Catalyst, Catalyst), new PoolChange(PoolKind.Solvent, Solvent),
                new PoolChange(PoolKind.Precipitate, Precipitate),
            }
            .Where(c => c.Delta > 0).ToList();

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster)
    {
        ArgumentNullException.ThrowIfNull(caster);
        var changes = new List<PoolChange>();
        foreach (var (kind, amount) in new[]
                 {
                     (EnergyKind.Catalyst, Catalyst), (EnergyKind.Solvent, Solvent), (EnergyKind.Precipitate, Precipitate),
                 })
        {
            var part = Energy.Give(caster, kind, amount);
            if (!part.IsAffordable)
            {
                return part;
            }

            changes.AddRange(part.Changes);
        }

        return Energy.Combine(changes, Energy.GiveMana(caster, Mana));
    }
}
