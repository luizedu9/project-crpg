namespace Crpg.Core.Grid;

/// <summary>
/// Cheapest paths on a <see cref="GridMap"/> using Dijkstra over (cell, diagonal parity), with the
/// corner-cutting rule and blocked (occupied) cells (Rulebook §4.2, §4.3).
/// </summary>
public sealed class Pathfinder
{
    // Fixed order keeps results deterministic: orthogonals first, then diagonals.
    private static readonly (int Dx, int Dy)[] Directions =
        [(0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1)];

    private readonly GridMap _map;

    /// <summary>Creates a pathfinder for <paramref name="map"/>.</summary>
    public Pathfinder(GridMap map)
    {
        _map = map ?? throw new ArgumentNullException(nameof(map));
    }

    /// <summary>
    /// Cheapest path from <paramref name="from"/> to <paramref name="to"/> costing at most <paramref name="maxCost"/>;
    /// null if unreachable, blocked, or <paramref name="to"/> equals <paramref name="from"/>.
    /// </summary>
    public GridPath? FindPath(GridPos from, GridPos to, int maxCost, Func<GridPos, bool> isBlocked, int startParity = 0) =>
        FindReachable(from, maxCost, isBlocked, startParity).TryGetPath(to);

    /// <summary>
    /// All cells reachable from <paramref name="from"/> within <paramref name="maxCost"/>. Cells where
    /// <paramref name="isBlocked"/> is true (e.g. occupied by units) can be neither entered nor passed through.
    /// </summary>
    public ReachableArea FindReachable(GridPos from, int maxCost, Func<GridPos, bool> isBlocked, int startParity = 0)
    {
        ArgumentNullException.ThrowIfNull(isBlocked);
        ArgumentOutOfRangeException.ThrowIfNegative(maxCost);
        if (!_map.Contains(from))
        {
            throw new ArgumentOutOfRangeException(nameof(from), from, "Start cell is outside the map.");
        }

        if (startParity is not (0 or 1))
        {
            throw new ArgumentOutOfRangeException(nameof(startParity), startParity, "Parity must be 0 or 1.");
        }

        var start = new SearchState(from, startParity);
        var costs = new Dictionary<SearchState, int> { [start] = 0 };
        var previous = new Dictionary<SearchState, SearchState>();
        var best = new Dictionary<GridPos, (int Cost, int Parity)>();
        var settled = new HashSet<SearchState>();
        var queue = new PriorityQueue<SearchState, (int Cost, int Parity)>();
        queue.Enqueue(start, (0, startParity));

        while (queue.TryDequeue(out var state, out var priority))
        {
            if (!settled.Add(state))
            {
                continue;
            }

            // First settled state of a cell is its cheapest; ties prefer even parity (cheaper next diagonal).
            if (state.Pos != from)
            {
                best.TryAdd(state.Pos, (priority.Cost, state.Parity));
            }

            foreach (var (next, stepCost) in Steps(state, isBlocked))
            {
                if (stepCost > maxCost - priority.Cost)
                {
                    continue;
                }

                var nextCost = priority.Cost + stepCost;
                if (!costs.TryGetValue(next, out var known) || nextCost < known)
                {
                    costs[next] = nextCost;
                    previous[next] = state;
                    queue.Enqueue(next, (nextCost, next.Parity));
                }
            }
        }

        return new ReachableArea(from, startParity, maxCost, best, previous);
    }

    private IEnumerable<(SearchState Next, int StepCost)> Steps(SearchState state, Func<GridPos, bool> isBlocked)
    {
        foreach (var (dx, dy) in Directions)
        {
            var target = state.Pos.Offset(dx, dy);
            if (!_map.IsWalkable(target) || isBlocked(target))
            {
                continue;
            }

            if (dx == 0 || dy == 0)
            {
                yield return (new SearchState(target, state.Parity), Octagonal.OrthogonalStepCost);
                continue;
            }

            // Corner cutting: both orthogonal cells passed between must be walkable.
            if (!_map.IsWalkable(state.Pos.Offset(dx, 0)) || !_map.IsWalkable(state.Pos.Offset(0, dy)))
            {
                continue;
            }

            yield return (new SearchState(target, 1 - state.Parity), Octagonal.DiagonalStepCost(state.Parity));
        }
    }
}
