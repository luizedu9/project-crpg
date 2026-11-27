using Crpg.Core.Battle;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Pay <paramref name="Rubble"/> rubble cells within 1 of the caster and <paramref name="Mana"/> mana (Refine, Rulebook
/// §17): the sources are the caster's own cell and the 8 around it holding rubble (no line of sight; a unit on it doesn't
/// matter). The caster picks them like Matter's stone (<see cref="StoneAndManaCost"/>); the rest go in the suggested
/// order — its own cell first, then row by row. Each cell taken becomes plain ground. Refusals: <c>NotEnoughRubble</c>,
/// then <c>NotEnoughResources</c>.
/// </summary>
public sealed record RubbleAndManaCost(int Rubble, int Mana) : EnergyCost
{
    /// <summary>The mana part only: rubble needs the battle.</summary>
    public override CostPlan Plan(Unit caster) => Energy.GiveMana(caster, Mana);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state) => Plan(caster, state, []);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state, IReadOnlyList<GridPos> chosen)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(chosen);
        var sources = Sources(state, caster.Position);
        var taken = chosen.Where(sources.Contains).Distinct().Concat(sources).Distinct().Take(Rubble).ToList();
        if (taken.Count < Rubble)
        {
            return CostPlan.Refuse(ValidationReason.NotEnoughRubble);
        }

        var mana = Energy.GiveMana(caster, Mana);
        return mana.IsAffordable ? mana with { Rubble = taken } : mana;
    }

    /// <summary>The rubble cells a caster on <paramref name="from"/> can harvest: its own cell first, then the 8 around it row by row.</summary>
    public static IReadOnlyList<GridPos> Sources(IReadOnlyBattleState state, GridPos from)
    {
        ArgumentNullException.ThrowIfNull(state);
        var around = TerrainEffects.Neighbours(from).OrderBy(c => c.Y).ThenBy(c => c.X);
        return new[] { from }.Concat(around)
            .Where(c => state.Map.Contains(c) && state.Ground.Has(c, GroundState.Rubble)).ToList();
    }
}
