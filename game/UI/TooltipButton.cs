using Godot;

namespace Crpg.Game.UI;

/// <summary>
/// A button whose tooltip is a control built on hover by <see cref="TooltipContent"/> (icons and text, e.g. an
/// ability's cost line); without one it shows the plain <c>TooltipText</c>. <c>TooltipText</c> must stay non-empty for
/// any tooltip to appear.
/// </summary>
public partial class TooltipButton : Button
{
    /// <summary>Builds the tooltip control; null = the plain text tooltip.</summary>
    public Func<Control>? TooltipContent { get; set; }

    /// <inheritdoc />
    public override GodotObject _MakeCustomTooltip(string forText) =>
        TooltipContent is { } make ? make() : base._MakeCustomTooltip(forText);
}
