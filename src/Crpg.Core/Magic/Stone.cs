using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;

namespace Crpg.Core.Magic;

/// <summary>Stone on the ground (Matter, Rulebook §16): taking it leaves rubble; Ground Slide smooths rubble away.</summary>
internal static class Stone
{
    /// <summary>A stone cost's cells become rubble (<c>GroundChanged(Rubble, Stone)</c>, before the mana).</summary>
    internal static void Take(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        var added = Sorted(cells.Where(c => state.Ground.Add(c, GroundState.Rubble)));
        if (added.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Rubble, added, [], GroundChangeCause.Stone));
        }
    }

    /// <summary>
    /// The rubble on <paramref name="cells"/> goes back to plain ground (<c>GroundChanged(Rubble, cause)</c>: Ground Slide
    /// <c>Smoothed</c>, Refine <c>Refined</c>).
    /// </summary>
    internal static void Smooth(
        BattleState state,
        IReadOnlyList<GridPos> cells,
        List<IBattleEvent> events,
        GroundChangeCause cause = GroundChangeCause.Smoothed)
    {
        var removed = Sorted(cells.Where(c => state.Ground.Remove(c, GroundState.Rubble)));
        if (removed.Count > 0)
        {
            events.Add(new GroundChanged(GroundState.Rubble, [], removed, cause));
        }
    }

    private static List<GridPos> Sorted(IEnumerable<GridPos> cells) =>
        cells.Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
}
