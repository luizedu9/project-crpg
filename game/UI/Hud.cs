using Godot;

namespace Crpg.Game.UI;

/// <summary>Root of the battle HUD (screen space). M4: action bar and tooltip; M5 adds turn order, unit panel, log.</summary>
public partial class Hud : CanvasLayer
{
    /// <summary>The bottom action bar.</summary>
    [Export] public ActionBar ActionBar { get; set; } = null!;

    /// <summary>The hover tooltip.</summary>
    [Export] public TargetTooltip Tooltip { get; set; } = null!;
}
