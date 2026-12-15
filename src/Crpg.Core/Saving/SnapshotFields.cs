using Crpg.Core.Abilities;
using Crpg.Core.Dice;
using Crpg.Core.Magic;

namespace Crpg.Core.Saving;

/// <summary>
/// Restores the spell fields on the board (PROJECT_SPEC §4.11): Flame Lines, Electrify fields, Ball Lightning orbs,
/// Gravity Wells, tailwinds, weather centres, Warp Fields and Orbit Lock links. Cells off the map and units no longer on
/// it are left out.
/// </summary>
internal static class SnapshotFields
{
    /// <summary>Replaces the state's fields with <paramref name="snapshot"/>'s.</summary>
    internal static void Restore(RestoreLookup find, BattleSnapshot snapshot)
    {
        RestoreFireLines(find, snapshot);
        RestoreElectricFields(find, snapshot);
        var state = find.State;
        bool OnMap(Grid.GridPos cell) => state.Map.Contains(cell);
        state.Orbs.Clear();
        foreach (var orb in snapshot.Orbs ?? [])
        {
            if (OnMap(orb.Cell) && find.Known(orb.Caster) is { } caster)
            {
                state.Orbs[orb.Cell] = (caster, new AbilityId(orb.Spell));
            }
        }

        state.Wells.Clear();
        foreach (var well in (snapshot.Wells ?? []).Where(w => OnMap(w.Cell)))
        {
            state.Wells[well.Cell] = well.Center;
        }

        state.Tailwinds.Clear();
        foreach (var tailwind in (snapshot.Tailwinds ?? []).Where(t => OnMap(t.Cell)))
        {
            state.Tailwinds[tailwind.Cell] = tailwind.Side;
        }

        state.WeatherCentres.Clear();
        foreach (var weather in (snapshot.WeatherCentres ?? []).Where(w => OnMap(w.Cell)))
        {
            state.WeatherCentres[(weather.Cell, weather.Zone)] = weather.Centre;
        }

        state.Warps.Clear();
        foreach (var warp in (snapshot.Warps ?? []).Where(w => OnMap(w.Cell)))
        {
            state.Warps[warp.Cell] = warp.Side;
        }

        state.Orbits.Clear();
        foreach (var orbit in snapshot.Orbits ?? [])
        {
            if (find.Known(orbit.First) is { } first && find.Known(orbit.Second) is { } second
                && find.Known(orbit.Caster) is { } caster)
            {
                state.Orbits.Add(new OrbitLink(first, second, caster, DiceExpression.Parse(orbit.Damage),
                    orbit.RoundCells, orbit.Condition, orbit.RoundsLeft));
            }
        }
    }

    private static void RestoreFireLines(RestoreLookup find, BattleSnapshot snapshot)
    {
        var state = find.State;
        state.FireLines.Clear();
        state.LineBurns.Clear();
        foreach (var line in snapshot.FireLines ?? [])
        {
            foreach (var cell in line.Cells.Where(state.Map.Contains))
            {
                state.FireLines[cell] = (line.Line, line.MaxBurns);
            }

            foreach (var (unit, count) in line.Burns)
            {
                if (find.Known(unit) is { } id)
                {
                    state.LineBurns[(line.Line, id)] = count;
                }
            }

            state.NextFireLine = Math.Max(state.NextFireLine, line.Line + 1);
        }
    }

    private static void RestoreElectricFields(RestoreLookup find, BattleSnapshot snapshot)
    {
        var state = find.State;
        state.ElectricFields.Clear();
        state.FieldShocks.Clear();
        foreach (var field in snapshot.ElectricFields ?? [])
        {
            var damage = DiceExpression.Parse(field.Damage);
            foreach (var cell in field.Cells.Where(state.Map.Contains))
            {
                state.ElectricFields[cell] = (field.Field, damage);
            }

            foreach (var unit in field.Shocked)
            {
                if (find.Known(unit) is { } id)
                {
                    state.FieldShocks.Add((field.Field, id));
                }
            }

            state.NextField = Math.Max(state.NextField, field.Field + 1);
        }
    }
}
