using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Gravity's zones (Rulebook §11, §4.9): Lighten makes the units inside Buoyant while they stay, Press weighs its ground
/// down (double movement; no Buoyant or Levitated), a Gravity Well draws its units toward its centre at each round end.
/// Zones affect every unit inside, Levitated and Buoyant ones included.
/// </summary>
internal static class Gravity
{
    /// <summary>Whether <paramref name="unit"/> stands on Press's heavy ground.</summary>
    internal static bool Pressed(IReadOnlyBattleState state, Unit unit) =>
        !unit.IsObject && state.AreaEffects.Has(unit.Position, AreaEffect.Press);

    /// <summary>
    /// A zone of <paramref name="zone"/> over <paramref name="cells"/> for its round ends (a Gravity Well remembers
    /// <paramref name="center"/> for each cell, <see cref="BattleState.Wells"/>); <see cref="AreaEffectChanged"/>.
    /// </summary>
    internal static void CreateZone(
        BattleState state, IReadOnlyList<GridPos> cells, ZoneEffect zone, GridPos center, List<IBattleEvent> events)
    {
        if (zone.Zone == AreaEffect.GravityWell)
        {
            foreach (var cell in cells.Where(state.Map.Contains))
            {
                state.Wells[cell] = center;
            }
        }

        TerrainEffects.AddEffect(state, cells, zone.Zone, events, zone.Rounds);
    }

    /// <summary>
    /// The zones follow the units (after walks, slides, casts, turn starts and round ends): on Press, a unit loses every
    /// condition that ignores ground states (Buoyant, Levitated — it floats down gently); in Lighten, a unit without
    /// Buoyant gains Lighten's Buoyant (<see cref="ConditionCatalog.Lightened"/>) and loses Heavy; out of every Lighten
    /// zone, Lighten's Buoyant ends.
    /// </summary>
    internal static void UpdateZones(BattleState state, List<IBattleEvent> events)
    {
        var conditions = state.Rules.Conditions;
        foreach (var unit in state.Units.Where(u => u.IsAlive && !u.IsObject)
                     .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X).ToList())
        {
            if (Pressed(state, unit))
            {
                foreach (var held in unit.Conditions.Where(c => c.Definition.Effects.Any(e => e is IgnoresGroundStates))
                             .ToList())
                {
                    Remove(unit, held.Definition, events);
                }

                continue;
            }

            if (state.AreaEffects.Has(unit.Position, AreaEffect.Lighten))
            {
                if (unit.HasCondition(conditions.Heavy.Id))
                {
                    Remove(unit, conditions.Heavy, events); // every unit inside is Buoyant (Rulebook §11)
                }

                if (!unit.HasCondition(conditions.Lightened.Id) && !unit.HasCondition(conditions.Buoyant.Id))
                {
                    StateOps.ApplyCondition(state, unit, conditions.Lightened, null, events);
                }
            }
            else if (unit.HasCondition(conditions.Lightened.Id))
            {
                Remove(unit, conditions.Lightened, events);
            }
        }
    }

    /// <summary>
    /// The end of a round (Rulebook §5.4), before anything ages: every unit in a Gravity Well slides 1 cell straight
    /// toward its cell's centre (<see cref="DrawToward"/>).
    /// </summary>
    internal static void DrawWells(BattleState state, IDiceRoller dice, List<IBattleEvent> events) =>
        DrawToward(state, dice, events, cell => WellCenter(state, cell));

    /// <summary>
    /// A round-end draw (Gravity Well, Cyclone): every unit on a cell with a centre (<paramref name="centreOf"/>) slides
    /// 1 cell straight toward it — farthest first, ties by initiative; no roll, no damage, no Anchor; Heavy, Buoyant and
    /// Pinned change it as forced movement (§4.4).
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

    /// <summary>Forgets the wells whose cells no longer hold one.</summary>
    internal static void Forget(BattleState state)
    {
        foreach (var cell in state.Wells.Keys.Where(c => !state.AreaEffects.Has(c, AreaEffect.GravityWell)).ToList())
        {
            state.Wells.Remove(cell);
        }
    }

    private static void Remove(Unit unit, ConditionDefinition condition, List<IBattleEvent> events)
    {
        unit.RemoveCondition(condition.Id);
        events.Add(new ConditionRemoved(unit.Id, condition.Id, condition.Name));
    }
}
