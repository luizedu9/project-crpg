using Crpg.Core.Battle;
using Crpg.Core.Grid;
using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>
/// Draws cell highlights (spec §4) from data computed by Core queries: reachable cells, hovered path (with the cells
/// where leaving provokes an opportunity attack), ability range with/without LOS, valid targets and the hovered cell. Never computes rules itself.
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
    private GridPos? _hover;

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
    /// cells whose leaving provokes an opportunity attack (spec §3.9), marked with a warning ring.
    /// </summary>
    public void ShowPath(IReadOnlyList<GridPos> path, IReadOnlyList<GridPos>? provoking = null)
    {
        _path = path;
        _provoking = provoking ?? None;
        QueueRedraw();
    }

    /// <summary>Tints the cells an area spell would hit (MAGIC_SPEC §7.21); an empty list hides it.</summary>
    public void ShowArea(IReadOnlyList<GridPos> cells)
    {
        _area = cells;
        QueueRedraw();
    }

    /// <summary>Outlines the wet cells a Flow water spell would draw from (MAGIC_SPEC §7.29); an empty list hides them.</summary>
    public void ShowWaterSources(IReadOnlyList<GridPos> cells)
    {
        _waterSources = cells;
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
        _hover = null;
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (_layout is null)
        {
            return;
        }

        FillCells(_reachable, Styles.ReachableFill);
        if (_targeting is { } targeting)
        {
            FillCells(targeting.VisibleCells, Styles.RangeFill);
            FillCells(targeting.BlockedCells, Styles.RangeBlockedFill);
            OutlineCells(targeting.ValidTargets, Styles.TargetOutline);
        }

        FillCells(_area, Styles.AreaFill);
        OutlineCells(_waterSources, Styles.WaterSourceOutline);
        DrawPath();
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
