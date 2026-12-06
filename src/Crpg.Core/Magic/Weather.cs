using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Atmosphere's weather (Rulebook §13, §4.9): the weather zones — Downpour rains on its cells, Heat Wave heats the units
/// that enter or start a turn in it, Tempest batters its units at each round end — and Wind, which moves or disperses
/// the clouds (steam, Toxic Cloud). Weather is in the air: it affects every unit inside, Levitated and Buoyant ones too.
/// </summary>
internal static class Weather
{
    /// <summary>Whether <paramref name="zone"/> is a weather zone (Downpour, Heat Wave, Tempest; Waves' Hush, §15).</summary>
    internal static bool IsWeather(AreaEffect zone) =>
        zone is AreaEffect.Downpour or AreaEffect.HeatWave or AreaEffect.Tempest or AreaEffect.Hush;

    /// <summary>
    /// A weather zone of <paramref name="zone"/> over <paramref name="cells"/> for its round ends, then its effect on
    /// the cells when cast: Downpour rains (<see cref="Rain"/>), Heat Wave heats the ground (<see cref="Parch"/>).
    /// </summary>
    internal static void CreateZone(
        BattleState state, IReadOnlyList<GridPos> cells, ZoneEffect zone, List<IBattleEvent> events)
    {
        var inMap = cells.Where(c => state.Map.Contains(c) && state.Map.IsWalkable(c)).ToList();
        TerrainEffects.AddEffect(state, inMap, zone.Zone, events, zone.Rounds);
        if (zone.Zone == AreaEffect.Downpour)
        {
            Rain(state, inMap, events);
        }
        else if (zone.Zone == AreaEffect.HeatWave)
        {
            Parch(state, inMap, events);
        }
    }

    /// <summary>
    /// Downpour on <paramref name="cells"/> (Rulebook §13): burning cells go out, dry cells become wet, and every unit
    /// inside becomes Wet — Levitated and Buoyant ones too.
    /// </summary>
    internal static void Rain(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        foreach (var cell in cells.Where(c => state.Ground.Has(c, GroundState.Burning)).ToList())
        {
            TerrainEffects.Extinguish(state, cell, events, GroundChangeCause.Rain);
        }

        Water.Add(state, cells.Where(c => Water.IsDry(state, c)), GroundChangeCause.Rain, events);
        var inside = cells.ToHashSet();
        foreach (var unit in state.Units.Where(u => u.IsAlive && !u.IsObject && inside.Contains(u.Position))
                     .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X).ToList())
        {
            Water.Soak(state, unit, null, events);
        }
    }

    /// <summary>
    /// Heat Wave's ground (Rulebook §13): oil ignites, ice thaws, and the water dries without steam.
    /// </summary>
    internal static void Parch(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        TerrainEffects.HeatWithoutBoiling(state, cells, events);
        Chemistry.Dry(state, cells.Where(state.IsWet).ToList(), events);
    }

    /// <summary>
    /// Whether <paramref name="unit"/> stepping onto <paramref name="cell"/> from <paramref name="from"/> (null: it
    /// starts its turn there) enters a Heat Wave: the cell is in one and the previous wasn't (walking within it doesn't
    /// heat again). Objects never.
    /// </summary>
    internal static bool EntersHeatWave(IReadOnlyBattleState state, Unit unit, GridPos cell, GridPos? from) =>
        !unit.IsObject && state.AreaEffects.Has(cell, AreaEffect.HeatWave)
        && (from is not { } previous || !state.AreaEffects.Has(previous, AreaEffect.HeatWave));

    /// <summary>A Heat Wave heats <paramref name="unit"/> (no roll; Rulebook §13), then defeats resolve.</summary>
    internal static void HeatWave(BattleState state, Unit unit, IDiceRoller dice, List<IBattleEvent> events)
    {
        Temperature.Heat(state, unit, null, dice, events, heatsCell: false);
        StateOps.ResolveDefeats(state, [unit], events);
    }

    /// <summary>
    /// The end of a round (Rulebook §5.4), before anything ages: Downpour rains on its cells again, Heat Wave parches its
    /// ground again, and every unit in a Tempest takes <see cref="TerrainRules.TempestDamage"/> Physical (no roll, no
    /// Might) and becomes Wet and Charged — row by row.
    /// </summary>
    internal static void EndOfRound(BattleState state, IDiceRoller dice, List<IBattleEvent> events)
    {
        if (state.AreaEffects.CellsWith(AreaEffect.Downpour) is { Count: > 0 } rain)
        {
            Rain(state, rain, events);
        }

        if (state.AreaEffects.CellsWith(AreaEffect.HeatWave) is { Count: > 0 } heat)
        {
            Parch(state, heat, events);
        }

        var storm = state.AreaEffects.CellsWith(AreaEffect.Tempest).ToHashSet();
        var battered = state.Units.Where(u => u.IsAlive && !u.IsObject && storm.Contains(u.Position))
            .OrderBy(u => u.Position.Y).ThenBy(u => u.Position.X).ToList();
        foreach (var unit in battered)
        {
            if (state.Phase == BattlePhase.Ended)
            {
                return;
            }

            var damage = RollEvents.Roll(
                unit.Id, RollPurpose.Damage, state.Rules.Terrain.TempestDamage, dice, events,
                Abilities.DamageType.Physical);
            StateOps.Damage(unit, damage, Abilities.DamageType.Physical, events);
            if (unit.IsAlive)
            {
                Water.Soak(state, unit, null, events);
                StateOps.ApplyCondition(state, unit, state.Rules.Conditions.Charged, null, events);
            }

            StateOps.ResolveDefeats(state, [unit], events);
        }
    }

    /// <summary>
    /// The clouds Wind may move (Rulebook §13): every connected group (8 directions) of steam or of Toxic Cloud with a
    /// cell within <paramref name="reach"/> of <paramref name="from"/>, each group's cells row by row.
    /// </summary>
    internal static IReadOnlyList<(AreaEffect Kind, IReadOnlyList<GridPos> Cells)> Clouds(
        IReadOnlyBattleState state, GridPos from, int reach)
    {
        var clouds = new List<(AreaEffect, IReadOnlyList<GridPos>)>();
        foreach (var kind in new[] { AreaEffect.Steam, AreaEffect.ToxicCloud })
        {
            var cells = state.AreaEffects.CellsWith(kind).ToHashSet();
            var seen = new HashSet<GridPos>();
            foreach (var start in cells.OrderBy(c => c.Y).ThenBy(c => c.X))
            {
                if (!seen.Add(start))
                {
                    continue;
                }

                var group = new List<GridPos>();
                var queue = new Queue<GridPos>([start]);
                while (queue.TryDequeue(out var cell))
                {
                    group.Add(cell);
                    foreach (var next in TerrainEffects.Neighbours(cell).Where(n => cells.Contains(n) && seen.Add(n)))
                    {
                        queue.Enqueue(next);
                    }
                }

                if (group.Any(c => Octagonal.Distance(from, c) <= reach))
                {
                    clouds.Add((kind, group.OrderBy(c => c.Y).ThenBy(c => c.X).ToList()));
                }
            }
        }

        return clouds;
    }

    /// <summary>
    /// Wind (Rulebook §13) from <paramref name="caster"/> toward <paramref name="direction"/>: each cloud within reach
    /// holding a <paramref name="chosen"/> cell disperses; every other one moves as a whole up to
    /// <see cref="WindEffect.Cells"/> cells that way, stopping before a step that would put a cell of it off the map or on
    /// a cell that blocks sight; it keeps its rounds left. Then every burning cell within reach lasts
    /// <see cref="WindEffect.BurningRounds"/> more round ends. Blind follows the steam.
    /// </summary>
    internal static void Blow(
        BattleState state,
        Unit caster,
        (int Dx, int Dy) direction,
        WindEffect wind,
        IReadOnlyList<GridPos> chosen,
        List<IBattleEvent> events)
    {
        var picked = chosen.ToHashSet();
        var clouds = Clouds(state, caster.Position, wind.Reach);
        var moves = new List<(AreaEffect Kind, List<(GridPos Cell, int? Rounds)> Cells, int Steps)>();
        foreach (var (kind, cells) in clouds)
        {
            var held = cells.Select(c => (c, state.AreaEffects.RoundsLeft(c, kind))).ToList();
            foreach (var cell in cells)
            {
                state.AreaEffects.Remove(cell, kind); // lifted first, so clouds can pass over each other's old cells
            }

            var steps = cells.Any(picked.Contains) ? -1 : Steps(state, cells, direction, wind.Cells);
            moves.Add((kind, held, steps));
        }

        foreach (var (kind, cells, steps) in moves)
        {
            var removed = cells.Select(c => c.Cell).ToList();
            var added = new List<GridPos>();
            if (steps >= 0)
            {
                foreach (var (cell, rounds) in cells)
                {
                    var to = cell.Offset(direction.Dx * steps, direction.Dy * steps);
                    if (state.AreaEffects.Add(to, kind, rounds))
                    {
                        added.Add(to);
                    }
                }
            }

            var left = removed.Except(added).OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
            var arrived = added.Except(removed).OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
            if (left.Count > 0 || arrived.Count > 0)
            {
                events.Add(new AreaEffectChanged(kind, arrived, left));
            }
        }

        foreach (var cell in state.Ground.CellsWith(GroundState.Burning)
                     .Where(c => Octagonal.Distance(caster.Position, c) <= wind.Reach).ToList())
        {
            state.Ground.Add(cell, GroundState.Burning, state.Ground.RoundsLeft(cell, GroundState.Burning) + wind.BurningRounds);
        }

        Water.UpdateBlind(state, events);
    }

    /// <summary>How far a cloud of <paramref name="cells"/> can move <paramref name="direction"/>, at most <paramref name="max"/>.</summary>
    private static int Steps(BattleState state, IReadOnlyList<GridPos> cells, (int Dx, int Dy) direction, int max)
    {
        if (direction == (0, 0))
        {
            return 0;
        }

        var steps = 0;
        while (steps < max && cells.All(c => c.Offset(direction.Dx * (steps + 1), direction.Dy * (steps + 1)) is var to
                   && state.Map.Contains(to) && !state.Map.BlocksSight(to)))
        {
            steps++;
        }

        return steps;
    }
}
