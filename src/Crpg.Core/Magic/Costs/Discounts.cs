using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>Whether another school makes a refill spell cheaper for a caster now (Rulebook §16).</summary>
public static class Discounts
{
    /// <summary>
    /// <see cref="CostDiscount.NearHeat"/>: a burning cell, or a living Scorched or Overheated unit (the caster too),
    /// within 1 of <paramref name="caster"/>. <see cref="CostDiscount.NearCold"/>: ice on or next to its cell, or it is
    /// Chilled.
    /// </summary>
    public static bool Applies(IReadOnlyBattleState state, Unit caster, CostDiscount when)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(caster);
        var near = Near(caster.Position);
        return when switch
        {
            CostDiscount.NearHeat => near.Any(c => state.Ground.Has(c, GroundState.Burning))
                || state.Units.Any(u => u.IsAlive && !u.IsObject
                    && Octagonal.Distance(u.Position, caster.Position) <= 1
                    && (u.HasCondition("scorched") || u.HasCondition("overheated"))),
            CostDiscount.NearCold => caster.HasCondition("chilled") || near.Any(c => state.Ground.Has(c, GroundState.Ice)),
            _ => false,
        };
    }

    private static IEnumerable<GridPos> Near(GridPos cell) =>
        from dy in new[] { -1, 0, 1 }
        from dx in new[] { -1, 0, 1 }
        select new GridPos(cell.X + dx, cell.Y + dy);
}
