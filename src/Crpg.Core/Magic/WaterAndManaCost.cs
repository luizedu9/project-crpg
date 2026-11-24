using Crpg.Core.Battle;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Pay <paramref name="Water"/> wet cells near the caster and <paramref name="Mana"/> mana (Flow, MAGIC_SPEC §7.29): the
/// sources are the wet cells within <see cref="MagicRules.WaterReach"/> of the caster (no line of sight needed; a cell
/// under a unit counts), nearest first (ties: row, then column); they dry out when paid. With
/// <paramref name="UpTo"/> the spell takes as many as there are, up to <paramref name="Water"/>, but needs at least one
/// (Draw Water). Refusals: <c>NotEnoughWater</c>, then <c>NotEnoughResources</c> for mana.
/// </summary>
public sealed record WaterAndManaCost(int Water, int Mana, bool UpTo = false) : EnergyCost
{
    /// <summary>The mana part only: water needs the battle (<see cref="Plan(Unit, IReadOnlyBattleState)"/>).</summary>
    public override CostPlan Plan(Unit caster) => Energy.GiveMana(caster, Mana);

    /// <inheritdoc />
    public override CostPlan Plan(Unit caster, IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(state);
        var taken = Sources(state, caster.Position).Take(Water).ToList();
        if (taken.Count < (UpTo ? Math.Min(1, Water) : Water))
        {
            return CostPlan.Refuse(ValidationReason.NotEnoughWater);
        }

        var mana = Energy.GiveMana(caster, Mana);
        return mana.IsAffordable ? mana with { Water = taken } : mana;
    }

    /// <summary>The wet cells a caster on <paramref name="from"/> can draw from, nearest first (ties: row, then column).</summary>
    public static IReadOnlyList<GridPos> Sources(IReadOnlyBattleState state, GridPos from)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Water
            .Where(c => Octagonal.Distance(from, c) <= state.Rules.Magic.WaterReach)
            .OrderBy(c => Octagonal.Distance(from, c))
            .ThenBy(c => c.Y)
            .ThenBy(c => c.X)
            .ToList();
    }
}
