using Godot;

namespace Crpg.Game.Presentation.Board;

/// <summary>All highlight colors and sizes (PROJECT_SPEC §5: styles live in <c>content/themes/HighlightStyles.tres</c>, not code).</summary>
[GlobalClass]
public partial class HighlightStyles : Resource
{
    /// <summary>Border around the reachable area in Move mode.</summary>
    [Export] public Color ReachableBorder { get; set; } = new(0.35f, 0.7f, 1f, 0.95f);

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

    /// <summary>Border around every in-range cell, with or without line of sight.</summary>
    [Export] public Color RangeBorder { get; set; } = new(1f, 0.6f, 0.2f, 0.95f);

    /// <summary>Outline of valid targets.</summary>
    [Export] public Color TargetOutline { get; set; } = new(1f, 0.3f, 0.25f, 1f);

    /// <summary>Border around the cells an area spell would hit (hovering a target cell).</summary>
    [Export] public Color AreaBorder { get; set; } = new(1f, 0.85f, 0.2f, 1f);

    /// <summary>Dark strip under every area border, so it reads on textured ground.</summary>
    [Export] public Color BorderShadowColor { get; set; } = new(0f, 0f, 0f, 0.55f);

    /// <summary>Width of the area borders, drawn inside the edge cells.</summary>
    [Export] public float BorderWidth { get; set; } = 3f;

    /// <summary>Line from a ranged line-of-sight attacker to the hovered valid target.</summary>
    [Export] public Color SightLineColor { get; set; } = new(1f, 1f, 1f, 0.9f);

    /// <summary>Sight line to an in-range cell without line of sight: it stops where it hits the blocker.</summary>
    [Export] public Color SightBlockedColor { get; set; } = new(1f, 0.3f, 0.25f, 0.95f);

    /// <summary>Width of the sight line (its shadow is <see cref="PathShadowColor"/>).</summary>
    [Export] public float SightLineWidth { get; set; } = 3f;

    /// <summary>Outline of the wet cells a Flow water spell would draw from (Rulebook §4.9).</summary>
    [Export] public Color WaterSourceOutline { get; set; } = new(0.4f, 0.85f, 1f, 0.95f);

    /// <summary>Outline of the cells a Matter spell would take stone from (Rulebook §16).</summary>
    [Export] public Color StoneSourceOutline { get; set; } = new(0.85f, 0.7f, 0.45f, 0.95f);

    /// <summary>Outline of the cells the player picked inside an area (Flashpoint's wet cells to boil, Rulebook §12.3).</summary>
    [Export] public Color PickedOutline { get; set; } = new(1f, 0.55f, 0.15f, 0.95f);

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
