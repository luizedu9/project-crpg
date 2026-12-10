using System;
using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// Scrolling text log of the battle, one line per event, oldest lines trimmed. Resizable: drag its left edge (width),
/// top edge (height) or top-left corner (both); the right and bottom edges stay where the HUD anchors them.
/// </summary>
public partial class CombatLog : PanelContainer
{
    /// <summary>The text area (scroll following enabled in the scene).</summary>
    [Export] public RichTextLabel Lines { get; set; } = null!;

    /// <summary>Lines kept before the oldest are dropped.</summary>
    [Export] public int MaxLines { get; set; } = 200;

    /// <summary>Width of the grab band along the left and top edges, in pixels (inside the panel's margin).</summary>
    [Export] public float ResizeBand { get; set; } = 8f;

    /// <summary>Smallest size the log can be dragged to.</summary>
    [Export] public Vector2 MinResize { get; set; } = new(220, 120);

    private bool _dragLeft;
    private bool _dragTop;

    /// <summary>Appends <paramref name="line"/> as plain text, in <paramref name="color"/> when given (typed damage).</summary>
    public void Append(string line, Color? color = null)
    {
        if (color is { } tint)
        {
            Lines.PushColor(tint);
            Lines.AddText(line);
            Lines.Pop();
        }
        else
        {
            Lines.AddText(line);
        }

        Lines.Newline();
        while (Lines.GetParagraphCount() > MaxLines)
        {
            Lines.RemoveParagraph(0);
        }
    }

    /// <inheritdoc />
    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                if (button.Pressed)
                {
                    var (left, top) = Edges(button.Position);
                    _dragLeft = left;
                    _dragTop = top;
                }
                else
                {
                    _dragLeft = _dragTop = false;
                }

                AcceptEvent();
                break;
            case InputEventMouseMotion motion:
                if (_dragLeft || _dragTop)
                {
                    Resize(GetGlobalMousePosition());
                    AcceptEvent();
                }
                else
                {
                    var (left, top) = Edges(motion.Position);
                    MouseDefaultCursorShape = (left, top) switch
                    {
                        (true, true) => CursorShape.Fdiagsize,
                        (true, false) => CursorShape.Hsize,
                        (false, true) => CursorShape.Vsize,
                        _ => CursorShape.Arrow,
                    };
                }

                break;
        }
    }

    /// <summary>Which grab bands <paramref name="local"/> (panel coordinates) lies in.</summary>
    private (bool Left, bool Top) Edges(Vector2 local) => (local.X <= ResizeBand, local.Y <= ResizeBand);

    /// <summary>Moves the dragged edges to <paramref name="mouse"/>, kept on screen and above the minimum size.</summary>
    private void Resize(Vector2 mouse)
    {
        var rect = GetGlobalRect();
        if (_dragLeft)
        {
            var x = Math.Clamp(mouse.X, 0, Math.Max(0, rect.End.X - MinResize.X));
            OffsetLeft += x - rect.Position.X;
        }

        if (_dragTop)
        {
            var y = Math.Clamp(mouse.Y, 0, Math.Max(0, rect.End.Y - MinResize.Y));
            OffsetTop += y - rect.Position.Y;
        }
    }
}
