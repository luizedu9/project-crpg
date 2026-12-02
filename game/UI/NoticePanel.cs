using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// A short message in a centered window with an OK button: what a sign says, or a campaign message (Rulebook §18).
/// Built in code; it never blocks the world clock. Esc (through the exploration controller) or OK closes it.
/// </summary>
public partial class NoticePanel : PanelContainer
{
    private const int TextWidth = 420;
    private Label _title = null!;
    private Label _text = null!;

    /// <summary>True while shown.</summary>
    public bool IsOpen => Visible;

    /// <summary>A hidden panel with its controls.</summary>
    public static NoticePanel Create()
    {
        var panel = new NoticePanel { Visible = false, MouseFilter = MouseFilterEnum.Stop };
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 14);
        }

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        panel._title = new Label();
        panel._title.AddThemeFontSizeOverride("font_size", 20);
        panel._text = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(TextWidth, 0),
        };
        var ok = new Button { Text = "OK", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkEnd };
        ok.Pressed += panel.Close;
        column.AddChild(panel._title);
        column.AddChild(panel._text);
        column.AddChild(ok);
        margin.AddChild(column);
        panel.AddChild(margin);
        return panel;
    }

    /// <summary>Shows <paramref name="title"/> and <paramref name="text"/> in the middle of the screen.</summary>
    public void ShowText(string title, string text)
    {
        _title.Text = title;
        _text.Text = text;
        Visible = true;
        ResetSize();
        Position = (GetViewportRect().Size - Size) / 2;
    }

    /// <summary>Hides the window.</summary>
    public void Close() => Visible = false;
}
