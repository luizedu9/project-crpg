using Godot;

namespace Crpg.Game.UI;

/// <summary>Scrolling text log of the battle, one line per event, oldest lines trimmed.</summary>
public partial class CombatLog : PanelContainer
{
    /// <summary>The text area (scroll following enabled in the scene).</summary>
    [Export] public RichTextLabel Lines { get; set; } = null!;

    /// <summary>Lines kept before the oldest are dropped.</summary>
    [Export] public int MaxLines { get; set; } = 200;

    /// <summary>Appends <paramref name="line"/> as plain text.</summary>
    public void Append(string line)
    {
        Lines.AddText(line);
        Lines.Newline();
        while (Lines.GetParagraphCount() > MaxLines)
        {
            Lines.RemoveParagraph(0);
        }
    }
}
