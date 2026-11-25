using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>All highlight colors and sizes (spec §4: styles live in <c>content/themes/HighlightStyles.tres</c>, not code).</summary>
[GlobalClass]
public partial class HighlightStyles : Resource
{
    /// <summary>Tint of reachable cells in Move mode.</summary>
    [Export] public Color ReachableFill { get; set; } = new(0.3f, 0.6f, 1f, 0.25f);

    /// <summary>Hovered path line and dots.</summary>
    [Export] public Color PathColor { get; set; } = new(1f, 1f, 1f, 0.85f);

    /// <summary>Dark outline under the path line and dots, so the path reads on busy ground.</summary>
    [Export] public Color PathShadowColor { get; set; } = new(0f, 0f, 0f, 0.6f);

    /// <summary>Tint of the cells along the hovered path; the destination cell gets it twice.</summary>
    [Export] public Color PathCellFill { get; set; } = new(1f, 1f, 1f, 0.18f);

    /// <summary>Warning ring on path cells where leaving provokes an opportunity attack.</summary>
    [Export] public Color ProvokeColor { get; set; } = new(1f, 0.25f, 0.2f, 0.95f);

    /// <summary>Radius of that warning ring.</summary>
    [Export] public float ProvokeRadius { get; set; } = 14f;

    /// <summary>Tint of in-range cells with line of sight.</summary>
    [Export] public Color RangeFill { get; set; } = new(1f, 0.55f, 0.2f, 0.22f);

    /// <summary>Tint of in-range cells without line of sight.</summary>
    [Export] public Color RangeBlockedFill { get; set; } = new(0.4f, 0.4f, 0.45f, 0.25f);

    /// <summary>Outline of valid targets.</summary>
    [Export] public Color TargetOutline { get; set; } = new(1f, 0.3f, 0.25f, 1f);

    /// <summary>Fill of the cells an area spell would hit (hovering a target cell).</summary>
    [Export] public Color AreaFill { get; set; } = new(1f, 0.85f, 0.2f, 0.4f);

    /// <summary>Outline of the wet cells a Flow water spell would draw from (MAGIC_SPEC §7.29).</summary>
    [Export] public Color WaterSourceOutline { get; set; } = new(0.4f, 0.85f, 1f, 0.95f);

    /// <summary>Outline of the hovered cell.</summary>
    [Export] public Color HoverOutline { get; set; } = new(1f, 1f, 1f, 0.6f);

    /// <summary>Line width of the path in pixels.</summary>
    [Export] public float PathWidth { get; set; } = 4f;

    /// <summary>Radius of the dot drawn on each path cell.</summary>
    [Export] public float PathDotRadius { get; set; } = 5f;

    /// <summary>Width of cell outlines.</summary>
    [Export] public float OutlineWidth { get; set; } = 3f;

    /// <summary>Pixels a tinted square is inset from the cell border.</summary>
    [Export] public float CellInset { get; set; } = 2f;
}
