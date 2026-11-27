using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Magic;

/// <summary>
/// Where Ground Slide (Rulebook §16) can carry a unit: up to <see cref="GroundSlideEffect.Cells"/> cells in a straight
/// line (one of the 8 directions), stopping before walls, map edges, blocked corners, objects and units. Validator,
/// execution, previews, the UI and the AI share it.
/// </summary>
public static class GroundSlide
{
    /// <summary>
    /// The cells from <paramref name="unit"/>'s cell to <paramref name="destination"/> (both included) when the
    /// destination lies 1 to <paramref name="maxCells"/> steps away in a straight line and every step is clear; null
    /// otherwise.
    /// </summary>
    public static IReadOnlyList<GridPos>? Path(IReadOnlyBattleState state, Unit unit, GridPos destination, int maxCells)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        var (dx, dy) = (destination.X - unit.Position.X, destination.Y - unit.Position.Y);
        var steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
        if (steps == 0 || steps > maxCells || (dx != 0 && dy != 0 && Math.Abs(dx) != Math.Abs(dy)))
        {
            return null;
        }

        var path = Line(state, unit, Math.Sign(dx), Math.Sign(dy), steps);
        return path.Count == steps + 1 ? path : null;
    }

    /// <summary>Every cell Ground Slide could carry <paramref name="unit"/> to now, row then column.</summary>
    public static IReadOnlyList<GridPos> Destinations(IReadOnlyBattleState state, Unit unit, int maxCells)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        var cells = new List<GridPos>();
        for (var dx = -1; dx <= 1; dx++)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                if (dx != 0 || dy != 0)
                {
                    cells.AddRange(Line(state, unit, dx, dy, maxCells).Skip(1));
                }
            }
        }

        return cells.OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
    }

    /// <summary>The unit's cell, then each clear step in direction (dx, dy), at most <paramref name="steps"/>.</summary>
    private static List<GridPos> Line(IReadOnlyBattleState state, Unit unit, int dx, int dy, int steps)
    {
        var path = new List<GridPos> { unit.Position };
        var current = unit.Position;
        for (var i = 0; i < steps; i++)
        {
            var next = current.Offset(dx, dy);
            if (!state.Map.Contains(next) || !GridDirection.CanStep(state.Map, current, dx, dy)
                || state.UnitAt(next) is { } other && other.Id != unit.Id)
            {
                break;
            }

            path.Add(next);
            current = next;
        }

        return path;
    }
}
