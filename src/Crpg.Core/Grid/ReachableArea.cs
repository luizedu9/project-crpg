namespace Crpg.Core.Grid;

/// <summary>Every cell a unit can walk to within a movement budget, with the cheapest path to each (Rulebook §4.3).</summary>
public sealed class ReachableArea
{
    private readonly IReadOnlyDictionary<GridPos, (int Cost, int Parity)> _best;
    private readonly IReadOnlyDictionary<SearchState, SearchState> _previous;

    internal ReachableArea(
        GridPos origin,
        int startParity,
        int maxCost,
        IReadOnlyDictionary<GridPos, (int Cost, int Parity)> best,
        IReadOnlyDictionary<SearchState, SearchState> previous)
    {
        Origin = origin;
        StartParity = startParity;
        MaxCost = maxCost;
        _best = best;
        _previous = previous;
        Cells = best.Keys.ToList();
    }

    /// <summary>The cell the search started from (not itself part of <see cref="Cells"/>).</summary>
    public GridPos Origin { get; }

    /// <summary>Diagonal parity at the origin.</summary>
    public int StartParity { get; }

    /// <summary>Movement budget used for the search.</summary>
    public int MaxCost { get; }

    /// <summary>Reachable destination cells, excluding the origin.</summary>
    public IReadOnlyCollection<GridPos> Cells { get; }

    /// <summary>True when <paramref name="cell"/> is a reachable destination (never the origin).</summary>
    public bool CanReach(GridPos cell) => _best.ContainsKey(cell);

    /// <summary>Cheapest cost to <paramref name="cell"/>; throws if it is not reachable.</summary>
    public int CostTo(GridPos cell) => _best.TryGetValue(cell, out var best)
        ? best.Cost
        : throw new InvalidOperationException($"Cell {cell} is not reachable from {Origin}.");

    /// <summary>Cheapest path to <paramref name="cell"/>, or null if it is not reachable.</summary>
    public GridPath? TryGetPath(GridPos cell)
    {
        if (!_best.TryGetValue(cell, out var best))
        {
            return null;
        }

        var cells = new List<GridPos>();
        var originState = new SearchState(Origin, StartParity);
        for (var state = new SearchState(cell, best.Parity); state != originState; state = _previous[state])
        {
            cells.Add(state.Pos);
        }

        cells.Add(Origin);
        cells.Reverse();
        return new GridPath(cells, best.Cost, best.Parity);
    }

    /// <summary>Cheapest path to <paramref name="cell"/>; throws if it is not reachable.</summary>
    public GridPath PathTo(GridPos cell) => TryGetPath(cell)
        ?? throw new InvalidOperationException($"Cell {cell} is not reachable from {Origin}.");

    /// <summary>
    /// The same area keeping only the cells whose cheapest path passes <paramref name="keep"/> (e.g. paths that fit the
    /// unit's Stride actions); paths are unchanged.
    /// </summary>
    public ReachableArea Filter(Func<GridPath, bool> keep)
    {
        ArgumentNullException.ThrowIfNull(keep);
        var kept = _best.Where(pair => keep(PathTo(pair.Key))).ToDictionary(pair => pair.Key, pair => pair.Value);
        return new ReachableArea(Origin, StartParity, MaxCost, kept, _previous);
    }
}
