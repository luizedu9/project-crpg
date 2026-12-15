using Crpg.Core.Battle;
using Crpg.Core.Units;

namespace Crpg.Core.Saving;

/// <summary>
/// Settles a restored map with the content edits made since it was saved (PROJECT_SPEC §4.11): a unit the map's
/// encounter gained stays out of a map already visited, and units or drops left in a cell that is no longer walkable move
/// to the nearest free one.
/// </summary>
internal static class SnapshotRepair
{
    /// <summary>
    /// Takes every unit of the setup that the snapshot lacks out of play — not on the board, no turns, drops or XP (the
    /// <c>remove</c> cheat's state): new units appear only on maps not visited yet.
    /// </summary>
    internal static void BenchUnsaved(RestoreLookup find, IReadOnlySet<UnitId> saved)
    {
        foreach (var unit in find.State.Units.Where(u => !u.IsObject && !saved.Contains(u.Id)))
        {
            if (unit.IsHero)
            {
                find.Warn($"{unit.Definition.Name} wasn't in the party when this was saved; out of play on this map.");
            }

            unit.Restore([], new Dictionary<string, int>());
            unit.Hp = 0;
            unit.IsDowned = false;
            unit.IsUnconscious = false;
            unit.IsStabilized = false;
            unit.Bleeding = 0;
            unit.Resources = TurnResources.None;
        }
    }

    /// <summary>Moves units on the board and drops off walkable ground to the nearest free walkable cell.</summary>
    internal static void MoveStranded(RestoreLookup find)
    {
        var state = find.State;
        foreach (var unit in state.Units.Where(u => u.IsOnBoard && !u.IsObject && !state.Map.IsWalkable(u.Position)))
        {
            var cell = state.Map.Nearest(unit.Position, c => state.Map.IsWalkable(c) && state.UnitAt(c) is null)
                ?? throw new InvalidDataException($"No free cell on this map for {unit.Definition.Name}.");
            find.Warn($"{unit.Definition.Name} stood where the map changed; moved to a free cell.");
            unit.Position = cell;
        }

        var drops = state.Drops.ToList();
        if (drops.All(d => state.Map.IsWalkable(d.Cell)))
        {
            return;
        }

        state.RestoreDrops(
            drops.Select(d => state.Map.IsWalkable(d.Cell)
                ? d
                : d with { Cell = state.Map.Nearest(d.Cell, state.Map.IsWalkable) ?? d.Cell }),
            state.NextDropId);
    }
}
