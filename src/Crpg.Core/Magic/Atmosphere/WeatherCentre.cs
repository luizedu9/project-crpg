using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Terrain;

namespace Crpg.Core.Magic;

/// <summary>
/// The centre of each weather zone (Rulebook §13): the cell it was cast on (<see cref="BattleState.WeatherCentres"/>, per
/// cell and kind). Wind blows a weather zone away only when its gust covers that centre — then the whole zone goes, and a
/// gust over its edge does nothing. Cyclone draws its units toward it. A weather cell with no centre known (placed by the
/// encounter, an older save) is its own centre.
/// </summary>
public static class WeatherCentre
{
    /// <summary>
    /// The centre of the weather <paramref name="zone"/> on <paramref name="cell"/>; null when the cell holds none, or
    /// <paramref name="zone"/> isn't weather (a gravity zone, a cloud: Wind never blows a zone of those away by its centre).
    /// </summary>
    public static GridPos? Of(IReadOnlyBattleState state, GridPos cell, AreaEffect zone)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!Weather.IsWeather(zone) || !state.AreaEffects.Has(cell, zone))
        {
            return null;
        }

        return state is BattleState battle && battle.WeatherCentres.TryGetValue((cell, zone), out var centre)
            ? centre
            : cell;
    }

    /// <summary>Every weather zone on the board now, as its kind and centre, by kind then row then column.</summary>
    public static IReadOnlyList<(AreaEffect Zone, GridPos Centre)> All(IReadOnlyBattleState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Enum.GetValues<AreaEffect>().Where(Weather.IsWeather)
            .SelectMany(zone => state.AreaEffects.CellsWith(zone).Select(c => (zone, Of(state, c, zone)!.Value)))
            .Distinct()
            .OrderBy(z => z.zone).ThenBy(z => z.Item2.Y).ThenBy(z => z.Item2.X)
            .ToList();
    }

    /// <summary>Makes <paramref name="centre"/> the centre of <paramref name="zone"/> on <paramref name="cells"/> (a later cast takes the cell).</summary>
    internal static void Mark(BattleState state, IEnumerable<GridPos> cells, AreaEffect zone, GridPos centre)
    {
        foreach (var cell in cells)
        {
            state.WeatherCentres[(cell, zone)] = centre;
        }
    }

    /// <summary>
    /// The cells of every weather zone whose centre is one of <paramref name="cells"/> (a gust of Wind over them), by kind:
    /// the whole zone, wherever its cells are.
    /// </summary>
    internal static IReadOnlyDictionary<AreaEffect, List<GridPos>> Blown(BattleState state, IReadOnlyCollection<GridPos> cells)
    {
        var gust = cells.ToHashSet();
        return Enum.GetValues<AreaEffect>().Where(Weather.Blowable) // never Hush (Rulebook §15)
            .Select(zone => (zone, cells: state.AreaEffects.CellsWith(zone)
                .Where(c => gust.Contains(Of(state, c, zone)!.Value)).ToList()))
            .Where(z => z.cells.Count > 0)
            .ToDictionary(z => z.zone, z => z.cells);
    }

    /// <summary>Forgets the centres of cells that no longer hold their zone.</summary>
    internal static void Forget(BattleState state)
    {
        foreach (var key in state.WeatherCentres.Keys.Where(k => !state.AreaEffects.Has(k.Cell, k.Zone)).ToList())
        {
            state.WeatherCentres.Remove(key);
        }
    }
}
