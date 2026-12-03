using Crpg.Core.Battle;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Pay <paramref name="Stone"/> plain ground cells beside the caster and <paramref name="Mana"/> mana (Matter, Rulebook
/// §16): the sources are the caster's own cell and the 8 around it that are plain ground (<see cref="IsPlainGround"/>;
/// a cell under a unit counts, no line of sight needed). The caster picks them; whatever it doesn't pick is taken in the
/// suggested order — its own cell first, then the others row by row. Each cell taken becomes rubble. The caster's gear
/// can lower the stone (<see cref="StoneFor"/>, Mason's Gauntlets, Rulebook §8.9). Refusals:
/// <c>NotEnoughStone</c>, then <c>NotEnoughResources</c> for mana.
/// </summary>
public sealed record StoneAndManaCost(int Stone, int Mana) : EnergyCost
{
    /// <summary>
    /// The stone <paramref name="caster"/> pays: <see cref="Stone"/> minus its gear's discount (Rulebook §8.9), at least 1.
    /// </summary>
    public int StoneFor(Unit caster)
    {
        ArgumentNullException.ThrowIfNull(caster);
        return Math.Max(Math.Min(Stone, 1), Stone - caster.Inventory.Gear.StoneDiscount);
    }

    /// <summary>The mana part only: stone needs the battle (<see cref="Plan(Unit, IReadOnlyBattleState)"/>).</summary>
    public override CostPlan Plan(Unit caster) => Energy.GiveMana(caster, Mana);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state) => Plan(caster, state, []);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state, IReadOnlyList<GridPos> chosen)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(chosen);
        var sources = Sources(state, caster.Position);
        var stone = StoneFor(caster);
        var taken = chosen.Where(sources.Contains).Distinct().Concat(sources).Distinct().Take(stone).ToList();
        if (taken.Count < stone)
        {
            return CostPlan.Refuse(ValidationReason.NotEnoughStone);
        }

        var mana = Energy.GiveMana(caster, Mana);
        return mana.IsAffordable ? mana with { Stone = taken } : mana;
    }

    /// <summary>
    /// The plain ground cells a caster on <paramref name="from"/> can take stone from, in the suggested order: its own
    /// cell first, then the 8 around it row by row.
    /// </summary>
    public static IReadOnlyList<GridPos> Sources(IReadOnlyBattleState state, GridPos from)
    {
        ArgumentNullException.ThrowIfNull(state);
        var around = Battle.TerrainEffects.Neighbours(from).OrderBy(c => c.Y).ThenBy(c => c.X);
        return new[] { from }.Concat(around).Where(c => IsPlainGround(state, c)).ToList();
    }

    /// <summary>
    /// Plain ground (Rulebook §16): inside the map, walkable now (not a wall or an object) and holding no ground state —
    /// no rubble, water, oil, ice or fire. Area effects (steam, smoke, darkness) and units on it don't matter.
    /// </summary>
    public static bool IsPlainGround(IReadOnlyBattleState state, GridPos cell)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Map.Contains(cell) && state.Map.IsWalkable(cell) && state.Ground.At(cell).Count == 0;
    }
}
