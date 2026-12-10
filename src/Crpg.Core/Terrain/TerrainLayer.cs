using Crpg.Core.Grid;

namespace Crpg.Core.Terrain;

/// <summary>
/// The cells holding each kind of a terrain layer (ground states or area effects, Rulebook §4.9), each with the round
/// ends it still lasts or none (until removed). Read-only outside Core; <see cref="Version"/> changes with every change.
/// </summary>
/// <typeparam name="TKind"><see cref="GroundState"/> or <see cref="AreaEffect"/>.</typeparam>
public sealed class TerrainLayer<TKind>
    where TKind : struct, Enum
{
    private readonly Dictionary<(GridPos Cell, TKind Kind), int?> _cells = [];
    private readonly Dictionary<(GridPos Cell, TKind Kind), int> _steps = [];

    /// <summary>
    /// The dice steps (Rulebook §3.4) of the unit acting now: every entry added or refreshed records them, so a burning
    /// cell, ice or a Toxic Cloud rolls its dice by the level of the unit that made it. 0 outside a unit's action.
    /// </summary>
    internal int CurrentDiceSteps { get; set; }

    /// <summary>The dice steps of the unit that made <paramref name="kind"/> on <paramref name="cell"/>; 0 = base dice.</summary>
    public int DiceSteps(GridPos cell, TKind kind) => _steps.GetValueOrDefault((cell, kind));

    /// <summary>Counts every change (for caches).</summary>
    public int Version { get; private set; }

    /// <summary>Whether <paramref name="cell"/> holds <paramref name="kind"/>.</summary>
    public bool Has(GridPos cell, TKind kind) => _cells.ContainsKey((cell, kind));

    /// <summary>The cells holding <paramref name="kind"/>, row by row.</summary>
    public IReadOnlyList<GridPos> CellsWith(TKind kind) =>
        _cells.Keys.Where(k => k.Kind.Equals(kind)).Select(k => k.Cell).OrderBy(c => c.Y).ThenBy(c => c.X).ToList();

    /// <summary>Every kind on <paramref name="cell"/>, in enum order.</summary>
    public IReadOnlyList<TKind> At(GridPos cell) =>
        _cells.Keys.Where(k => k.Cell == cell).Select(k => k.Kind).OrderBy(k => k).ToList();

    /// <summary>Round ends <paramref name="kind"/> still lasts on <paramref name="cell"/>; null when it lasts until removed or isn't there.</summary>
    public int? RoundsLeft(GridPos cell, TKind kind) => _cells.GetValueOrDefault((cell, kind));

    /// <summary>
    /// Puts <paramref name="kind"/> on <paramref name="cell"/> for <paramref name="rounds"/> round ends (null = until
    /// removed); one already there is refreshed. False when it was already there.
    /// </summary>
    internal bool Add(GridPos cell, TKind kind, int? rounds = null)
    {
        var added = !_cells.ContainsKey((cell, kind));
        _cells[(cell, kind)] = rounds;
        SetSteps((cell, kind), CurrentDiceSteps);
        Version++;
        return added;
    }

    /// <summary>Removes <paramref name="kind"/> from <paramref name="cell"/>; false when it wasn't there.</summary>
    internal bool Remove(GridPos cell, TKind kind)
    {
        var removed = _cells.Remove((cell, kind));
        _steps.Remove((cell, kind));
        if (removed)
        {
            Version++;
        }

        return removed;
    }

    /// <summary>A round end: every timed entry has one less; returns those now gone (removed), row by row.</summary>
    internal IReadOnlyList<(GridPos Cell, TKind Kind)> Age()
    {
        foreach (var key in _cells.Keys.ToList())
        {
            if (_cells[key] is { } left)
            {
                _cells[key] = left - 1;
            }
        }

        var gone = _cells.Where(e => e.Value <= 0).Select(e => e.Key)
            .OrderBy(k => k.Cell.Y).ThenBy(k => k.Cell.X).ThenBy(k => k.Kind).ToList();
        foreach (var key in gone)
        {
            _cells.Remove(key);
            _steps.Remove(key);
        }

        Version++;
        return gone;
    }

    /// <summary>Every entry: cell, kind and round ends left (null = until removed), row by row, then kind.</summary>
    internal IReadOnlyList<(GridPos Cell, TKind Kind, int? Rounds, int DiceSteps)> Entries =>
        _cells.OrderBy(e => e.Key.Cell.Y).ThenBy(e => e.Key.Cell.X).ThenBy(e => e.Key.Kind)
            .Select(e => (e.Key.Cell, e.Key.Kind, e.Value, DiceSteps(e.Key.Cell, e.Key.Kind))).ToList();

    /// <summary>Restores a saved entry's dice steps (PROJECT_SPEC §4.11).</summary>
    internal void RestoreDiceSteps(GridPos cell, TKind kind, int steps) => SetSteps((cell, kind), steps);

    private void SetSteps((GridPos Cell, TKind Kind) key, int steps)
    {
        if (steps > 0)
        {
            _steps[key] = steps;
        }
        else
        {
            _steps.Remove(key);
        }
    }

    /// <summary>Empties the layer (before a saved game's entries go in, PROJECT_SPEC §4.11).</summary>
    internal void Reset()
    {
        _cells.Clear();
        _steps.Clear();
        Version++;
    }

    /// <summary>Removes every cell of <paramref name="kind"/>; returns them row by row.</summary>
    internal IReadOnlyList<GridPos> Clear(TKind kind)
    {
        var gone = CellsWith(kind);
        foreach (var cell in gone)
        {
            _cells.Remove((cell, kind));
        }

        Version++;
        return gone;
    }
}
