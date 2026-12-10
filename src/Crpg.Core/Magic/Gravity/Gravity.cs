using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Gravity's zones (Rulebook §11, §4.9): a Gravity Well draws its units toward its centre at each round end; a Warp Field
/// bends physical projectiles (<see cref="Warp"/>). Zones affect every unit inside, Levitated ones included. Wind never
/// blows them away: they bend the ground, not the air. Also Dilation's turn delay (<see cref="Delay"/>).
/// </summary>
internal static class Gravity
{
    /// <summary>
    /// A zone of <paramref name="zone"/> over <paramref name="cells"/> for its round ends (a Gravity Well remembers
    /// <paramref name="center"/> for each cell, <see cref="BattleState.Wells"/>; a Warp Field belongs to
    /// <paramref name="side"/>, <see cref="BattleState.Warps"/>); <see cref="AreaEffectChanged"/>.
    /// </summary>
    internal static void CreateZone(
        BattleState state, IReadOnlyList<GridPos> cells, ZoneEffect zone, GridPos center, Faction side,
        List<IBattleEvent> events)
    {
        foreach (var cell in cells.Where(state.Map.Contains))
        {
            if (zone.Zone == AreaEffect.GravityWell)
            {
                state.Wells[cell] = center;
            }
            else if (zone.Zone == AreaEffect.WarpField)
            {
                state.Warps[cell] = side; // a later Warp Field takes the cell over
            }
        }

        TerrainEffects.AddEffect(state, cells, zone.Zone, events, zone.Rounds);
    }

    /// <summary>
    /// Dilation (Rulebook §11): <paramref name="unit"/>'s place in the initiative moves to the end, when it hasn't acted
    /// this round yet — it acts last this round and in the rounds after; <see cref="TurnDelayed"/>. A unit that already
    /// acted, or is last already, keeps its place.
    /// </summary>
    internal static void Delay(BattleState state, Unit unit, List<IBattleEvent> events)
    {
        var order = state.Initiative;
        var index = order.ToList().IndexOf(unit.Id);
        if (state.Phase != BattlePhase.InProgress || index <= state.ActiveIndex || index == order.Count - 1)
        {
            return;
        }

        var moved = order.Where(id => id != unit.Id).Append(unit.Id).ToList();
        state.SetInitiative(moved);
        events.Add(new TurnDelayed(unit.Id, state.TurnOrder));
    }

    /// <summary>
    /// The end of a round (Rulebook §5.4), before anything ages: every unit in a Gravity Well slides 1 cell straight
    /// toward its cell's centre (<see cref="DrawToward"/>).
    /// </summary>
    internal static void DrawWells(BattleState state, IDiceRoller dice, List<IBattleEvent> events) =>
        DrawToward(state, dice, events, cell => WellCenter(state, cell));

    /// <summary>
    /// A round-end draw (Gravity Well, Cyclone): every unit on a cell with a centre (<paramref name="centreOf"/>) slides
    /// 1 cell straight toward it — farthest first, ties by initiative; no roll, no damage, no Anchor;
    /// Pinned prevents it as forced movement (§4.4).
    /// </summary>
    internal static void DrawToward(
        BattleState state, IDiceRoller dice, List<IBattleEvent> events, Func<GridPos, GridPos?> centreOf)
    {
        var order = state.Initiative.Select((id, index) => (id, index)).ToDictionary(p => p.id, p => p.index);
        var drawn = state.Units
            .Where(u => u.IsAlive && !u.IsObject && centreOf(u.Position) is { } center && center != u.Position)
            .OrderByDescending(u => Octagonal.Distance(u.Position, centreOf(u.Position)!.Value))
            .ThenBy(u => order.GetValueOrDefault(u.Id, int.MaxValue))
            .ToList();
        foreach (var unit in drawn)
        {
            if (state.Phase == BattlePhase.Ended)
            {
                return;
            }

            if (!unit.IsAlive || centreOf(unit.Position) is not { } center || center == unit.Position)
            {
                continue;
            }

            var (dx, dy) = GridDirection.Snap(unit.Position, center);
            PushResolver.Slide(state, unit, dx, dy, 1, dice, events, toward: center);
        }
    }

    /// <summary>The centre <paramref name="cell"/>'s Gravity Well draws toward; null when it isn't a well.</summary>
    internal static GridPos? WellCenter(IReadOnlyBattleState state, GridPos cell) =>
        state is BattleState battle && battle.Wells.TryGetValue(cell, out var center)
            && state.AreaEffects.Has(cell, AreaEffect.GravityWell)
            ? center
            : null;

    /// <summary>Forgets the wells and warps whose cells no longer hold one.</summary>
    internal static void Forget(BattleState state)
    {
        foreach (var cell in state.Wells.Keys.Where(c => !state.AreaEffects.Has(c, AreaEffect.GravityWell)).ToList())
        {
            state.Wells.Remove(cell);
        }

        foreach (var cell in state.Warps.Keys.Where(c => !state.AreaEffects.Has(c, AreaEffect.WarpField)).ToList())
        {
            state.Warps.Remove(cell);
        }
    }
}
