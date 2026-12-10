namespace Crpg.Core.Grid;

/// <summary>
/// Cheapest paths on a <see cref="GridMap"/> using Dijkstra over (cell, diagonal parity), with the
/// corner-cutting rule and blocked (occupied) cells (Rulebook §4.2, §4.3). Ground states on the map (Rulebook §4.9):
/// entering heavy ground (Cyclone) costs double — every step does for a Slow walker — and a path never continues past an oiled cell (it may end there) — unless the walker
/// ignores ground states (Levitated).
/// </summary>
public sealed class Pathfinder
{
    // Fixed order keeps results deterministic: orthogonals first, then diagonals.
    private static readonly (int Dx, int Dy)[] Directions =
        [(0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1)];

    private readonly GridMap _map;
    private readonly bool _ignoreGround;
    private readonly int _heavyMultiplier;
    private readonly Func<GridPos, int>? _extraCost;
    private readonly bool _slow;

    /// <summary>
    /// Creates a pathfinder for <paramref name="map"/>; <paramref name="ignoreGround"/> skips oil;
    /// <paramref name="heavyMultiplier"/> is the heavy-ground cost factor (<c>TerrainRules.HeavyGroundCostMultiplier</c>);
    /// <paramref name="extraCost"/> (optional) is added to the cost of entering each cell — the AI's hazard steering, so
    /// its costs are then no longer movement points; <paramref name="slow"/>: every step costs double (Slow).
    /// </summary>
    public Pathfinder(
        GridMap map, bool ignoreGround = false, int heavyMultiplier = 2, Func<GridPos, int>? extraCost = null,
        bool slow = false)
    {
        _map = map ?? throw new ArgumentNullException(nameof(map));
        _ignoreGround = ignoreGround;
        _heavyMultiplier = heavyMultiplier;
        _extraCost = extraCost;
        _slow = slow;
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

            if (state.Pos != from && !_ignoreGround && _map.IsSlippery(state.Pos))
            {
                continue; // a walk onto oil ends there (Rulebook §4.9)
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
                yield return (new SearchState(target, state.Parity), Enter(target, Octagonal.OrthogonalStepCost));
                continue;
            }

            // Corner cutting: both orthogonal cells passed between must be walkable.
            if (!_map.IsWalkable(state.Pos.Offset(dx, 0)) || !_map.IsWalkable(state.Pos.Offset(0, dy)))
            {
                continue;
            }

            yield return (new SearchState(target, 1 - state.Parity), Enter(target, Octagonal.DiagonalStepCost(state.Parity)));
        }
    }

    private int Enter(GridPos target, int cost) =>
        _map.EnterCost(target, cost, _heavyMultiplier, _slow) + (_extraCost?.Invoke(target) ?? 0);
}
