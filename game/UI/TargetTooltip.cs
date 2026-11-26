using Godot;

namespace Crpg.Game.UI;

/// <summary>Small panel that follows the mouse with hover info: unit stats, path cost or attack preview (PROJECT_SPEC §5).</summary>
public partial class TargetTooltip : PanelContainer
{
    /// <summary>The text label inside the panel.</summary>
    [Export] public Label TextLabel { get; set; } = null!;

    /// <summary>Screen offset from the mouse cursor.</summary>
    [Export] public Vector2 MouseOffset { get; set; } = new(18, 18);

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (Visible)
        {
            Position = GetViewport().GetMousePosition() + MouseOffset;
        }
    }

    /// <summary>Shows <paramref name="text"/>; empty text hides the tooltip.</summary>
    public void ShowText(string text)
    {
        TextLabel.Text = text;
        Visible = text.Length > 0;
        ResetSize();
    }

    /// <summary>Hides the tooltip.</summary>
    public void HideText() => ShowText("");
}
