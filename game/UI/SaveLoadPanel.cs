using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The save / load window (PROJECT_SPEC §4.11): one row per slot with its thumbnail, what it holds (map, level, play
/// time, time) and a Save or Load button; the caller gives the rows (<c>SaveSlots.Rows</c>). Built in code; Esc or Close hides it. What a button does
/// is the caller's: it returns why it failed (shown in the window) or null (the window closes).
/// </summary>
public partial class SaveLoadPanel : PanelContainer
{
    private const int DescriptionWidth = 360;
    private static readonly Vector2 ThumbnailSize = new(96, 54);
    private Label _title = null!;
    private VBoxContainer _rows = null!;
    private Label _message = null!;
    private Func<string, string?> _choose = _ => null;

    /// <summary>True while shown.</summary>
    public bool IsOpen => Visible;

    /// <summary>A hidden window with its controls.</summary>
    public static SaveLoadPanel Create()
    {
        var panel = new SaveLoadPanel { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 14);
        }

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        panel._title = new Label();
        panel._title.AddThemeFontSizeOverride("font_size", 20);
        panel._rows = new VBoxContainer();
        panel._rows.AddThemeConstantOverride("separation", 6);
        panel._message = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(DescriptionWidth, 0),
            Visible = false,
        };
        var close = new Button { Text = "Close", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkEnd };
        close.Pressed += panel.Close;
        column.AddChild(panel._title);
        column.AddChild(panel._rows);
        column.AddChild(panel._message);
        column.AddChild(close);
        margin.AddChild(column);
        panel.AddChild(margin);
        return panel;
    }

    /// <summary>
    /// Opens the window titled <paramref name="title"/> with <paramref name="rows"/>, each button labelled
    /// <paramref name="action"/>; a button calls <paramref name="choose"/> with its slot. Success closes the window; a
    /// failure shows its reason.
    /// </summary>
    public void Open(string title, string action, IReadOnlyList<SlotRow> rows, Func<string, string?> choose)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _choose = choose ?? throw new ArgumentNullException(nameof(choose));
        _title.Text = title;
        _message.Visible = false;
        Build(action, rows);
        Visible = true;
        ResetSize();
        Position = (GetViewportRect().Size - Size) / 2;
    }

    /// <summary>Hides the window.</summary>
    public void Close() => Visible = false;

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (Visible && @event.IsActionPressed("ui_cancel"))
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Build(string action, IReadOnlyList<SlotRow> rows)
    {
        foreach (var child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var slot in rows)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 10);
            row.AddChild(new TextureRect
            {
                Texture = slot.Thumbnail,
                CustomMinimumSize = ThumbnailSize,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            });
            row.AddChild(new Label
            {
                Text = slot.Title,
                CustomMinimumSize = new Vector2(100, 0),
                VerticalAlignment = VerticalAlignment.Center,
            });
            row.AddChild(new Label
            {
                Text = slot.Description,
                CustomMinimumSize = new Vector2(DescriptionWidth, 0),
                VerticalAlignment = VerticalAlignment.Center,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            });
            var button = new Button
            {
                Text = action,
                FocusMode = FocusModeEnum.None,
                Disabled = !slot.Enabled,
                CustomMinimumSize = new Vector2(70, 0),
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
            };
            button.Pressed += () => Choose(slot.Slot);
            row.AddChild(button);
            _rows.AddChild(row);
        }
    }

    private void Choose(string slot)
    {
        var error = _choose(slot);
        if (error is null)
        {
            Close();
            return;
        }

        _message.Text = error;
        _message.Visible = true;
        ResetSize();
    }
}

/// <summary>
/// One slot of the save / load window: its key, name, what it holds, whether its button works, and its thumbnail (null =
/// none).
/// </summary>
public sealed record SlotRow(string Slot, string Title, string Description, bool Enabled, Texture2D? Thumbnail = null);
