using Godot;

namespace Crpg.Game.UI;

/// <summary>Small panel that follows the mouse with hover info: unit stats, path cost or attack preview (PROJECT_SPEC §5).</summary>
public partial class TargetTooltip : PanelContainer
{
    /// <summary>The text label inside the panel (BBCode: damage in its type's colour, <see cref="DamageMarkup"/>).</summary>
    [Export] public RichTextLabel TextLabel { get; set; } = null!;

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
            if (Size != GetCombinedMinimumSize())
            {
                ResetSize(); // the rich text may settle its size a frame after the text changes
            }

            Place();
        }
    }

    /// <summary>
    /// Below-right of the cursor; flipped to the cursor's other side on an axis where it would leave the screen, then
    /// clamped inside it (hovering a unit on the lower or right screen edge).
    /// </summary>
    private void Place()
    {
        var mouse = GetViewport().GetMousePosition();
        var screen = GetViewportRect().Size;
        var size = Size;
        var x = mouse.X + MouseOffset.X;
        if (x + size.X > screen.X)
        {
            x = mouse.X - MouseOffset.X - size.X;
        }

        var y = mouse.Y + MouseOffset.Y;
        if (y + size.Y > screen.Y)
        {
            y = mouse.Y - MouseOffset.Y - size.Y;
        }

        Position = new Vector2(
            Mathf.Clamp(x, 0, Mathf.Max(0, screen.X - size.X)),
            Mathf.Clamp(y, 0, Mathf.Max(0, screen.Y - size.Y)));
    }

    /// <summary>Shows <paramref name="text"/>; empty text hides the tooltip.</summary>
    public void ShowText(string text)
    {
        TextLabel.Text = DamageMarkup.Colorize(text);
        Visible = text.Length > 0;
        ResetSize();
        if (Visible)
        {
            Place();
        }
    }

    /// <summary>Hides the tooltip.</summary>
    public void HideText() => ShowText("");
}
