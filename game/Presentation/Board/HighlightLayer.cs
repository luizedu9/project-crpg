using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>
/// Draws cell highlights (PROJECT_SPEC §5) from data computed by Core queries: reachable cells, hovered path (with the cells
/// where leaving provokes an opportunity attack), ability range with/without LOS, valid targets, the sight line to a
/// ranged target and the hovered cell. Areas are drawn as borders, not fills, so the ground texture stays readable.
/// Never computes rules itself.
/// </summary>
public partial class HighlightLayer : Node2D
{
    private static readonly IReadOnlyList<GridPos> None = [];
    private GridLayout? _layout;
    private IReadOnlyList<GridPos> _reachable = None;
    private IReadOnlyList<GridPos> _path = None;
    private IReadOnlyList<GridPos> _provoking = None;
    private TargetingArea? _targeting;
    private IReadOnlyList<GridPos> _area = None;
    private IReadOnlyList<GridPos> _waterSources = None;
    private IReadOnlyList<GridPos> _stoneSources = None;
    private IReadOnlyList<GridPos> _picked = None;
    private GridPos? _hover;
    private (GridPos From, GridPos To, GridPos? Blocker)? _sightLine;

    /// <summary>Colors and sizes.</summary>
    [Export] public HighlightStyles Styles { get; set; } = null!;

    /// <summary>Sets the cell ↔ pixel mapper; required before anything is shown.</summary>
    public void Initialize(GridLayout layout) => _layout = layout;

    /// <summary>Move mode: tint <paramref name="cells"/>; clears targeting.</summary>
    public void ShowReachable(IReadOnlyList<GridPos> cells)
    {
        _reachable = cells;
        _targeting = null;
        _waterSources = None;
        _stoneSources = None;
        _picked = None;
        QueueRedraw();
    }

    /// <summary>Targeting mode: range tints and target outlines; clears reachable cells and path.</summary>
    public void ShowTargeting(TargetingArea area)
    {
        _targeting = area;
        _reachable = None;
        _path = None;
        _provoking = None;
        QueueRedraw();
    }

    /// <summary>
    /// Shows the hovered path (start cell first) or hides it with an empty list. <paramref name="provoking"/>: path
    /// cells whose leaving provokes an opportunity attack (Rulebook §6.2), marked with a warning ring.
    /// </summary>
    public void ShowPath(IReadOnlyList<GridPos> path, IReadOnlyList<GridPos>? provoking = null)
    {
        _path = path;
        _provoking = provoking ?? None;
        QueueRedraw();
    }

    /// <summary>Tints the cells an area spell would hit (Rulebook §4.7); an empty list hides it.</summary>
    public void ShowArea(IReadOnlyList<GridPos> cells)
    {
        _area = cells;
        QueueRedraw();
    }

    /// <summary>Outlines the wet cells a Flow water spell would draw from (Rulebook §4.9); an empty list hides them.</summary>
    public void ShowWaterSources(IReadOnlyList<GridPos> cells)
    {
        _waterSources = cells;
        QueueRedraw();
    }

    /// <summary>
    /// Outlines the plain ground cells a Matter spell would take stone from (Rulebook §16: the suggested ones, or the
    /// picked ones then the suggested); an empty list hides them.
    /// </summary>
    public void ShowStoneSources(IReadOnlyList<GridPos> cells)
    {
        _stoneSources = cells;
        QueueRedraw();
    }

    /// <summary>Outlines the cells the player picked inside an area (Flashpoint, Rulebook §12.3); an empty list hides them.</summary>
    public void ShowPicked(IReadOnlyList<GridPos> cells)
    {
        _picked = cells;
        QueueRedraw();
    }

    /// <summary>
    /// Line from a ranged line-of-sight attacker's cell to the hovered cell (PROJECT_SPEC §5), or nothing for nulls. With a
    /// <paramref name="blocker"/> (from a Core query) the line is drawn in the blocked color and stops where it enters
    /// that cell. The caller decides when it applies.
    /// </summary>
    public void ShowSightLine(GridPos? from, GridPos? to, GridPos? blocker = null)
    {
        _sightLine = from is { } f && to is { } t ? (f, t, blocker) : null;
        QueueRedraw();
    }

    /// <summary>Outlines the hovered cell, or nothing for null.</summary>
    public void ShowHover(GridPos? cell)
    {
        _hover = cell;
        QueueRedraw();
    }

    /// <summary>Removes every highlight.</summary>
    public void Clear()
    {
        _reachable = None;
        _path = None;
        _provoking = None;
        _targeting = null;
        _area = None;
        _waterSources = None;
        _stoneSources = None;
        _picked = None;
        _hover = null;
        _sightLine = null;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (_layout is null)
        {
            return;
        }

        BorderCells(_reachable, Styles.ReachableBorder, maxHole: int.MaxValue);
        if (_targeting is { } targeting)
        {
            // Only the unit's own cell is filled; a minimum range of 2+ keeps its inner border.
            BorderCells([.. targeting.VisibleCells, .. targeting.BlockedCells], Styles.RangeBorder, maxHole: 1);
            OutlineCells(targeting.ValidTargets, Styles.TargetOutline);
        }

        BorderCells(_area, Styles.AreaBorder);
        OutlineCells(_waterSources, Styles.WaterSourceOutline);
        OutlineCells(_stoneSources, Styles.StoneSourceOutline);
        OutlineCells(_picked, Styles.PickedOutline);
        DrawPath();
        DrawSightLine();
        if (_hover is { } hover)
        {
            OutlineCells([hover], Styles.HoverOutline);
        }
    }

    private void FillCells(IReadOnlyList<GridPos> cells, Color color)
    {
        foreach (var cell in cells)
        {
            DrawRect(CellRect(cell, Styles.CellInset), color);
        }
    }

    /// <summary>
    /// Draws the outside edges of the area <paramref name="cells"/> as strips just inside its edge cells (two touching
    /// areas sit side by side instead of overlapping), over a dark shadow strip. Holes inside the area (the unit's own
    /// cell, occupied cells, pillars) of at most <paramref name="maxHole"/> cells are filled first, so they get no border.
    /// </summary>
    private void BorderCells(IReadOnlyList<GridPos> cells, Color color, int maxHole = 0)
    {
        if (cells.Count == 0)
        {
            return;
        }

        var set = cells.ToHashSet();
        if (maxHole > 0)
        {
            FillHoles(set, maxHole);
        }

        DrawBorderStrips(set, Styles.BorderShadowColor, Styles.BorderWidth + 2f);
        DrawBorderStrips(set, color, Styles.BorderWidth);
    }

    /// <summary>
    /// Adds to <paramref name="set"/> the cells of every hole (cells the outside can't reach, 4-way) of at most
    /// <paramref name="maxHole"/> cells.
    /// </summary>
    private static void FillHoles(HashSet<GridPos> set, int maxHole)
    {
        int minX = set.Min(c => c.X) - 1, maxX = set.Max(c => c.X) + 1;
        int minY = set.Min(c => c.Y) - 1, maxY = set.Max(c => c.Y) + 1;
        var outside = new HashSet<GridPos>();
        var queue = new Queue<GridPos>([new GridPos(minX, minY)]);
        outside.Add(new GridPos(minX, minY));
        while (queue.TryDequeue(out var cell))
        {
            foreach (var next in (GridPos[])[cell.Offset(1, 0), cell.Offset(-1, 0), cell.Offset(0, 1), cell.Offset(0, -1)])
            {
                if (next.X >= minX && next.X <= maxX && next.Y >= minY && next.Y <= maxY
                    && !set.Contains(next) && outside.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        var holes = new List<GridPos>();
        for (var x = minX; x <= maxX; x++)
        {
            for (var y = minY; y <= maxY; y++)
            {
                var cell = new GridPos(x, y);
                if (!outside.Contains(cell) && !set.Contains(cell))
                {
                    holes.Add(cell);
                }
            }
        }

        var seen = new HashSet<GridPos>();
        foreach (var start in holes.Where(c => !seen.Contains(c)))
        {
            var hole = new List<GridPos> { start };
            seen.Add(start);
            for (var i = 0; i < hole.Count; i++)
            {
                var c = hole[i];
                foreach (var next in (GridPos[])[c.Offset(1, 0), c.Offset(-1, 0), c.Offset(0, 1), c.Offset(0, -1)])
                {
                    if (!set.Contains(next) && !outside.Contains(next) && seen.Add(next))
                    {
                        hole.Add(next);
                    }
                }
            }

            if (hole.Count <= maxHole)
            {
                set.UnionWith(hole);
            }
        }
    }

    private void DrawBorderStrips(HashSet<GridPos> set, Color color, float width)
    {
        var size = _layout!.CellSize;
        var corner = new Vector2(width, width);
        foreach (var cell in set)
        {
            var r = CellRect(cell, 0f);
            bool Out(int dx, int dy) => !set.Contains(cell.Offset(dx, dy));
            var (left, right, up, down) = (Out(-1, 0), Out(1, 0), Out(0, -1), Out(0, 1));
            if (up)
            {
                DrawRect(new Rect2(r.Position, new Vector2(size.X, width)), color);
            }

            if (down)
            {
                DrawRect(new Rect2(r.Position.X, r.End.Y - width, size.X, width), color);
            }

            if (left)
            {
                DrawRect(new Rect2(r.Position, new Vector2(width, size.Y)), color);
            }

            if (right)
            {
                DrawRect(new Rect2(r.End.X - width, r.Position.Y, width, size.Y), color);
            }

            // Inner corners: both sides inside, the diagonal outside: fill the notch the neighbours' strips leave.
            if (!up && !left && Out(-1, -1))
            {
                DrawRect(new Rect2(r.Position, corner), color);
            }

            if (!up && !right && Out(1, -1))
            {
                DrawRect(new Rect2(r.End.X - width, r.Position.Y, width, width), color);
            }

            if (!down && !left && Out(-1, 1))
            {
                DrawRect(new Rect2(r.Position.X, r.End.Y - width, width, width), color);
            }

            if (!down && !right && Out(1, 1))
            {
                DrawRect(new Rect2(r.End - corner, corner), color);
            }
        }
    }

    private void DrawSightLine()
    {
        if (_sightLine is not { } line)
        {
            return;
        }

        var from = ToLocal(_layout!.CellCenter(line.From));
        var to = ToLocal(_layout.CellCenter(line.To));
        var color = Styles.SightLineColor;
        if (line.Blocker is { } blocker)
        {
            to = EntryPoint(from, to, CellRect(blocker, 0f));
            color = Styles.SightBlockedColor;
        }

        const float shadow = 2f;
        DrawLine(from, to, Styles.PathShadowColor, Styles.SightLineWidth + (2 * shadow), antialiased: true);
        DrawCircle(to, Styles.PathDotRadius + shadow, Styles.PathShadowColor);
        DrawLine(from, to, color, Styles.SightLineWidth, antialiased: true);
        DrawCircle(to, Styles.PathDotRadius, color);
    }

    /// <summary>Where the segment <paramref name="from"/> → <paramref name="to"/> first touches <paramref name="rect"/> (slab clip).</summary>
    private static Vector2 EntryPoint(Vector2 from, Vector2 to, Rect2 rect)
    {
        var delta = to - from;
        float enter = 0f, exit = 1f;
        for (var axis = 0; axis < 2; axis++)
        {
            var d = delta[axis];
            var (min, max, p) = (rect.Position[axis], rect.End[axis], from[axis]);
            if (Mathf.IsZeroApprox(d))
            {
                continue; // parallel: the Core blocker is on the line, so it lies inside this slab
            }

            var (t0, t1) = ((min - p) / d, (max - p) / d);
            enter = Mathf.Max(enter, Mathf.Min(t0, t1));
            exit = Mathf.Min(exit, Mathf.Max(t0, t1));
        }

        return enter <= exit ? from + (delta * enter) : to;
    }

    private void OutlineCells(IReadOnlyList<GridPos> cells, Color color)
    {
        foreach (var cell in cells)
        {
            DrawRect(CellRect(cell, Styles.OutlineWidth), color, filled: false, width: Styles.OutlineWidth);
        }
    }

    private void DrawPath()
    {
        if (_path.Count < 2)
        {
            return;
        }

        FillCells(_path.Skip(1).ToList(), Styles.PathCellFill);
        FillCells([_path[^1]], Styles.PathCellFill); // the destination reads stronger
        var points = _path.Select(c => ToLocal(_layout!.CellCenter(c))).ToArray();
        const float shadow = 2f;
        DrawPolyline(points, Styles.PathShadowColor, Styles.PathWidth + (2 * shadow), antialiased: true);
        foreach (var point in points.Skip(1))
        {
            DrawCircle(point, Styles.PathDotRadius + shadow, Styles.PathShadowColor);
        }

        DrawPolyline(points, Styles.PathColor, Styles.PathWidth, antialiased: true);
        foreach (var point in points.Skip(1))
        {
            DrawCircle(point, Styles.PathDotRadius, Styles.PathColor);
        }

        foreach (var cell in _provoking)
        {
            var center = ToLocal(_layout!.CellCenter(cell));
            DrawCircle(center, Styles.ProvokeRadius, Styles.ProvokeColor, filled: false, width: Styles.PathWidth, antialiased: true);
            DrawCircle(center, Styles.PathDotRadius, Styles.ProvokeColor);
        }
    }

    private Rect2 CellRect(GridPos cell, float inset)
    {
        var size = _layout!.CellSize;
        var topLeft = ToLocal(_layout.CellCenter(cell) - (size / 2));
        return new Rect2(topLeft, size).Grow(-inset);
    }
}
