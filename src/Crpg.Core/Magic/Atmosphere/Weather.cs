using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Atmosphere's weather (Rulebook §13, §4.9): the weather zones — Cyclone chills and draws its units toward its centre,
/// Heat Wave heats, Tempest wets and charges (each to a unit that enters it or ends its turn inside) — and Wind, whose gust
/// blows the airborne effects away (the clouds' cells, and every weather zone whose centre it covers,
/// <see cref="WeatherCentre"/>) — never a gravity zone, which bends the ground. Weather is in the air: it affects every
/// unit inside, Levitated ones too.
/// </summary>
internal static class Weather
{
    /// <summary>Whether <paramref name="zone"/> is a weather zone (Cyclone, Heat Wave, Tempest, Slipstream; Waves' Hush, §15).</summary>
    internal static bool IsWeather(AreaEffect zone) =>
        zone is AreaEffect.Cyclone or AreaEffect.HeatWave or AreaEffect.Tempest or AreaEffect.Hush
            or AreaEffect.Slipstream;

    /// <summary>Whether Wind blows <paramref name="zone"/> away: every weather zone but Hush (Rulebook §13, §15).</summary>
    internal static bool Blowable(AreaEffect zone) => IsWeather(zone) && zone != AreaEffect.Hush;

    /// <summary>
    /// A weather zone of <paramref name="zone"/> over <paramref name="cells"/> for its round ends, centred on
    /// <paramref name="centre"/> (<see cref="WeatherCentre"/>), then its effect on the cells when cast: Heat Wave heats the
    /// ground (<see cref="Parch"/>), Tempest rains on it (<see cref="Rain"/>), a Slipstream becomes
    /// <paramref name="side"/>'s tailwind (<see cref="Tailwind"/>).
    /// </summary>
    internal static void CreateZone(
        BattleState state, IReadOnlyList<GridPos> cells, ZoneEffect zone, GridPos centre, Faction side,
        List<IBattleEvent> events)
    {
        var inMap = cells.Where(c => state.Map.Contains(c) && state.Map.IsWalkable(c)).ToList();
        WeatherCentre.Mark(state, inMap, zone.Zone, centre);
        if (zone.Zone == AreaEffect.Slipstream)
        {
            Tailwind.Mark(state, inMap, side); // before the zone appears, so its event shows the right side
        }

        TerrainEffects.AddEffect(state, inMap, zone.Zone, events, zone.Rounds);
        if (zone.Zone == AreaEffect.HeatWave)
        {
            Parch(state, inMap, events);
        }
        else if (zone.Zone == AreaEffect.Tempest)
        {
            Rain(state, inMap, events);
        }
    }

    /// <summary>
    /// Tempest's rain (Rulebook §13), like Condense: every dry cell becomes wet (its units Wet); a burning cell boils into
    /// steam and its fire goes out.
    /// </summary>
    internal static void Rain(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        var fires = cells.Where(c => state.Ground.Has(c, GroundState.Burning)).ToList();
        Water.Add(state, cells.Where(c => Water.IsDry(state, c)), GroundChangeCause.Spell, events); // fire: steam
        foreach (var fire in fires)
        {
            TerrainEffects.Extinguish(state, fire, events, GroundChangeCause.Spell);
        }
    }

    /// <summary>
    /// Heat Wave's ground (Rulebook §13), a heating effect (<see cref="TerrainEffects.Heat"/>): oil ignites, ice thaws
    /// into water, and the water boils into steam (ice thawed now boils at the next one).
    /// </summary>
    internal static void Parch(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events) =>
        TerrainEffects.Heat(state, cells, events);

    /// <summary>The weather zones that act on a unit entering them or ending its turn inside (Rulebook §13).</summary>
    internal static readonly IReadOnlyList<AreaEffect> Fronts = [AreaEffect.Cyclone, AreaEffect.HeatWave, AreaEffect.Tempest];

    /// <summary>
    /// The weather zones (<see cref="Fronts"/>) <paramref name="unit"/> enters stepping onto <paramref name="cell"/> from
    /// <paramref name="from"/>: the cell is in one and the previous wasn't (walking within it does nothing again). Objects
    /// never.
    /// </summary>
    internal static IEnumerable<AreaEffect> Entered(IReadOnlyBattleState state, Unit unit, GridPos cell, GridPos from) =>
        unit.IsObject ? [] : Fronts.Where(z => state.AreaEffects.Has(cell, z) && !state.AreaEffects.Has(from, z));

    /// <summary>
    /// A weather zone acts on <paramref name="unit"/> (no roll; Rulebook §13) — Cyclone applies Chilled, Heat Wave
    /// Scorched, Tempest makes it Wet and Charged — then defeats resolve (an overload can hurt).
    /// </summary>
    internal static void Affect(
        BattleState state, Unit unit, AreaEffect zone, IDiceRoller dice, List<IBattleEvent> events)
    {
        switch (zone)
        {
            case AreaEffect.Cyclone:
                Temperature.Chill(state, unit, null, dice, events, state.AreaEffects.DiceSteps(unit.Position, zone));
                break;
            case AreaEffect.HeatWave:
                Temperature.Heat(
                    state, unit, null, dice, events, heatsCell: false,
                    diceSteps: state.AreaEffects.DiceSteps(unit.Position, zone));
                break;
            case AreaEffect.Tempest:
                Water.Soak(state, unit, null, events);
                StateOps.ApplyCondition(state, unit, state.Rules.Conditions.Charged, null, events);
                break;
        }

        StateOps.ResolveDefeats(state, [unit], events);
    }

    /// <summary>
    /// The end of <paramref name="unit"/>'s turn (Rulebook §5.3): each weather zone it stands in acts on it
    /// (<see cref="Affect"/>), in <see cref="Fronts"/> order.
    /// </summary>
    internal static void EndOfTurn(BattleState state, Unit unit, IDiceRoller dice, List<IBattleEvent> events)
    {
        foreach (var zone in Fronts)
        {
            if (unit.IsObject || !unit.IsAlive || state.Phase == BattlePhase.Ended)
            {
                return;
            }

            if (state.AreaEffects.Has(unit.Position, zone))
            {
                Affect(state, unit, zone, dice, events);
            }
        }
    }

    /// <summary>The end of a round (Rulebook §5.4), before anything ages: Heat Wave parches its ground again.</summary>
    internal static void EndOfRound(BattleState state, List<IBattleEvent> events)
    {
        if (state.AreaEffects.CellsWith(AreaEffect.HeatWave) is { Count: > 0 } heat)
        {
            Parch(state, heat, events);
        }
    }

    /// <summary>
    /// The end of a round (Rulebook §5.4), after the Gravity Wells: every unit in a Cyclone slides 1 cell straight toward
    /// its centre, like a well's draw (<see cref="Gravity.DrawToward"/>).
    /// </summary>
    internal static void DrawCyclones(BattleState state, IDiceRoller dice, List<IBattleEvent> events) =>
        Gravity.DrawToward(state, dice, events, cell => WeatherCentre.Of(state, cell, AreaEffect.Cyclone));

    /// <summary>The clouds a gust of Wind blows out of its cells (Rulebook §13), cell by cell.</summary>
    internal static readonly IReadOnlyList<AreaEffect> Clouds = [AreaEffect.Steam, AreaEffect.ToxicCloud];

    /// <summary>
    /// Wind's gust (Rulebook §13): the clouds (<see cref="Clouds"/>) leave <paramref name="cells"/>, and every weather zone
    /// whose centre is one of them goes entirely (<see cref="WeatherCentre.Blown"/>; a gust over its edge does nothing) —
    /// <see cref="AreaEffectChanged"/> per kind; Blind follows the steam, cleared centres and tailwinds are forgotten.
    /// </summary>
    internal static void ClearAir(BattleState state, IReadOnlyList<GridPos> cells, List<IBattleEvent> events)
    {
        var blown = WeatherCentre.Blown(state, cells);
        foreach (var kind in Clouds.Concat(blown.Keys))
        {
            var cleared = (Clouds.Contains(kind) ? cells.Where(c => state.AreaEffects.Has(c, kind)) : blown[kind])
                .Distinct().OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
            foreach (var cell in cleared)
            {
                state.AreaEffects.Remove(cell, kind);
            }

            if (cleared.Count > 0)
            {
                events.Add(new AreaEffectChanged(kind, [], cleared));
            }
        }

        WeatherCentre.Forget(state);
        Tailwind.Forget(state);
        Water.UpdateBlind(state, events);
    }
}
