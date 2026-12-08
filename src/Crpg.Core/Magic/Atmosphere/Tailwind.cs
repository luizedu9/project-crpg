using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Slipstream's tailwind (Rulebook §13): a weather zone that belongs to its caster's side
/// (<see cref="BattleState.Tailwinds"/>). That side's units inside provoke no Opportunity Attacks when they move and get
/// <see cref="TerrainRules.TailwindStride"/> more on each Stride; enemies inside get that much less.
/// </summary>
public static class Tailwind
{
    /// <summary>
    /// Movement points one Stride action gives <paramref name="unit"/> where it stands now: its Stride per token with the
    /// tailwind of its cell (Rulebook §4.3, §13).
    /// </summary>
    public static int StrideOf(IReadOnlyBattleState state, Unit unit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        return unit.StridePerTokenWith(Adjustment(state, unit));
    }

    /// <summary>The side whose tailwind <paramref name="cell"/> is; null when it holds no Slipstream.</summary>
    public static Faction? Side(IReadOnlyBattleState state, GridPos cell) =>
        state is BattleState battle && battle.Tailwinds.TryGetValue(cell, out var side)
            && state.AreaEffects.Has(cell, AreaEffect.Slipstream)
            ? side
            : null;

    /// <summary>Whether <paramref name="mover"/> leaving <paramref name="cell"/> provokes nothing: it is its side's tailwind.</summary>
    internal static bool Shelters(IReadOnlyBattleState state, Unit mover, GridPos cell) =>
        !mover.IsObject && Side(state, cell) == mover.Faction;

    /// <summary>Makes <paramref name="cells"/> <paramref name="side"/>'s tailwind (a later Slipstream takes the cell over).</summary>
    internal static void Mark(BattleState state, IEnumerable<GridPos> cells, Faction side)
    {
        foreach (var cell in cells)
        {
            state.Tailwinds[cell] = side;
        }
    }

    /// <summary>Forgets the tailwinds whose cells no longer hold a Slipstream.</summary>
    internal static void Forget(BattleState state)
    {
        foreach (var cell in state.Tailwinds.Keys.Where(c => !state.AreaEffects.Has(c, AreaEffect.Slipstream)).ToList())
        {
            state.Tailwinds.Remove(cell);
        }
    }

    private static int Adjustment(IReadOnlyBattleState state, Unit unit) =>
        unit.IsObject || Side(state, unit.Position) is not { } side ? 0
        : side == unit.Faction ? state.Rules.Terrain.TailwindStride
        : -state.Rules.Terrain.TailwindStride;
}
