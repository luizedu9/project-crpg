namespace Crpg.Core.Grid;

/// <summary>Immutable rectangular map of cells with terrain flags (Rulebook §4.2).</summary>
public sealed class GridMap
{
    private readonly CellFlags[] _cells;

    /// <summary>Creates a map from row-major cells (index = y * width + x).</summary>
    public GridMap(int width, int height, IReadOnlyList<CellFlags> cells)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentNullException.ThrowIfNull(cells);
        if (cells.Count != width * height)
        {
            throw new ArgumentException(
                $"Expected {width * height} cells for a {width}x{height} map, got {cells.Count}.", nameof(cells));
        }

        Width = width;
        Height = height;
        _cells = cells.ToArray();
    }

    /// <summary>Number of columns.</summary>
    public int Width { get; }

    /// <summary>Number of rows.</summary>
    public int Height { get; }

    /// <summary>True when <paramref name="pos"/> lies inside the map.</summary>
    public bool Contains(GridPos pos) => pos.X >= 0 && pos.Y >= 0 && pos.X < Width && pos.Y < Height;

    /// <summary>Terrain flags of a cell; throws if the cell is outside the map.</summary>
    public CellFlags GetFlags(GridPos pos)
    {
        if (!Contains(pos))
        {
            throw new ArgumentOutOfRangeException(nameof(pos), pos, $"Cell is outside the {Width}x{Height} map.");
        }

        return _cells[(pos.Y * Width) + pos.X];
    }

    /// <summary>True when the cell is inside the map and walkable. Outside the map is never walkable.</summary>
    public bool IsWalkable(GridPos pos) => Contains(pos) && GetFlags(pos).HasFlag(CellFlags.Walkable);

    /// <summary>True when the cell blocks line of sight; throws if the cell is outside the map.</summary>
    public bool BlocksSight(GridPos pos) => GetFlags(pos).HasFlag(CellFlags.BlocksSight);


    /// <summary>True when the cell is inside the map and oiled (a walk entering it stops there).</summary>
    public bool IsSlippery(GridPos pos) => Contains(pos) && GetFlags(pos).HasFlag(CellFlags.Slippery);

    /// <summary>
    /// The movement cost of stepping onto <paramref name="to"/> for a step of <paramref name="baseCost"/> (Rulebook
    /// §4.3): times <paramref name="heavyMultiplier"/> on heavy ground (Cyclone, Rulebook §13) or for a
    /// <paramref name="slow"/> walker (Slow, §7) — once, never both.
    /// </summary>
    public int EnterCost(GridPos to, int baseCost, int heavyMultiplier = 2, bool slow = false) =>
        slow || IsHeavyGround(to) ? baseCost * heavyMultiplier : baseCost;

    /// <summary>Whether <paramref name="pos"/> is heavy ground — Cyclone (<see cref="CellFlags.HeavyGround"/>).</summary>
    public bool IsHeavyGround(GridPos pos) => Contains(pos) && GetFlags(pos).HasFlag(CellFlags.HeavyGround);

    /// <summary>
    /// The cell closest to <paramref name="from"/> in steps that <paramref name="accept"/> takes (breadth first over the
    /// eight neighbours, row order among equals; <paramref name="from"/> itself first); null when none on the map does.
    /// A start outside the map searches from its nearest map cell.
    /// </summary>
    public GridPos? Nearest(GridPos from, Func<GridPos, bool> accept)
    {
        ArgumentNullException.ThrowIfNull(accept);
        var start = new GridPos(Math.Clamp(from.X, 0, Width - 1), Math.Clamp(from.Y, 0, Height - 1));
        var seen = new HashSet<GridPos> { start };
        var frontier = new Queue<GridPos>([start]);
        while (frontier.TryDequeue(out var cell))
        {
            if (accept(cell))
            {
                return cell;
            }

            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    var next = cell.Offset(dx, dy);
                    if ((dx != 0 || dy != 0) && Contains(next) && seen.Add(next))
                    {
                        frontier.Enqueue(next);
                    }
                }
            }
        }

        return null;
    }
}
