using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// The debug cheat prompt (PROJECT_SPEC §4.12): F2 opens it at the top left with its target line, a scrolling
/// output and a text field. Enter sends the line (<see cref="Submitted"/>), Up / Down walk the lines sent before,
/// Esc or F2 closes it. Built in code; while it has focus, typed keys don't reach the board.
/// </summary>
public partial class CheatConsole : PanelContainer
{
    private const int Width = 560;
    private const int OutputHeight = 260;
    private readonly List<string> _history = [];
    private int _historyIndex;
    private Label _target = null!;
    private RichTextLabel _output = null!;
    private LineEdit _field = null!;

    /// <summary>A line was sent (already trimmed, never empty).</summary>
    public event Action<string>? Submitted;

    /// <summary>True while shown.</summary>
    public bool IsOpen => Visible;

    /// <summary>A hidden console with its controls.</summary>
    public static CheatConsole Create()
    {
        var console = new CheatConsole { Visible = false, MouseFilter = MouseFilterEnum.Stop, Position = new Vector2(12, 12) };
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 10);
        }

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        var title = new Label { Text = "Cheats — type help · Esc / F2 closes" };
        title.AddThemeFontSizeOverride("font_size", 18);
        console._target = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        console._target.AddThemeColorOverride("font_color", new Color(0.902f, 0.835f, 0.353f));
        console._output = new RichTextLabel
        {
            CustomMinimumSize = new Vector2(Width, OutputHeight),
            ScrollFollowing = true,
            SelectionEnabled = true,
            BbcodeEnabled = false,
            FocusMode = FocusModeEnum.None,
        };
        console._field = new LineEdit { PlaceholderText = "help", CustomMinimumSize = new Vector2(Width, 0) };
        console._field.TextSubmitted += console.Send;
        console._field.GuiInput += console.OnFieldInput;
        column.AddChild(title);
        column.AddChild(console._target);
        column.AddChild(console._output);
        column.AddChild(console._field);
        margin.AddChild(column);
        console.AddChild(margin);
        return console;
    }

    /// <summary>Shows the console with <paramref name="target"/> (who and where the cheats apply) and focuses the field.</summary>
    public void Open(string target)
    {
        _target.Text = target;
        Visible = true;
        _historyIndex = _history.Count;
        _field.Clear();
        _field.GrabFocus();
    }

    /// <summary>Updates the target line (after a cheat changed what is shown there).</summary>
    public void SetTarget(string target) => _target.Text = target;

    /// <summary>Hides the console and gives the keys back to the board.</summary>
    public void Close()
    {
        _field.ReleaseFocus();
        Visible = false;
    }

    /// <summary>Adds <paramref name="text"/> (one or more lines) to the output.</summary>
    public void Print(string text) => _output.AddText(text + "\n");

    /// <summary>Empties the output.</summary>
    public void ClearOutput() => _output.Clear();

    private void Send(string text)
    {
        var line = text.Trim();
        _field.Clear();
        if (line.Length == 0)
        {
            return;
        }

        if (_history.Count == 0 || _history[^1] != line)
        {
            _history.Add(line);
        }

        _historyIndex = _history.Count;
        Print("> " + line);
        Submitted?.Invoke(line);
    }

    private void OnFieldInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        switch (key.Keycode)
        {
            case Key.Escape:
                Close();
                break;
            case Key.Up when _history.Count > 0:
                _historyIndex = Math.Max(0, _historyIndex - 1);
                ShowHistory();
                break;
            case Key.Down when _history.Count > 0:
                _historyIndex = Math.Min(_history.Count, _historyIndex + 1);
                ShowHistory();
                break;
            default:
                return;
        }

        _field.AcceptEvent();
    }

    private void ShowHistory()
    {
        _field.Text = _historyIndex < _history.Count ? _history[_historyIndex] : "";
        _field.CaretColumn = _field.Text.Length;
    }
}
