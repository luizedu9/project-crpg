using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// A sign on the map (Rulebook §18): clicking its cell outside combat walks the leader beside it, then shows the text.
/// The cell holds the signpost tile.
/// </summary>
[GlobalClass]
public partial class SignResource : Resource
{
    /// <summary>The signpost's cell.</summary>
    [Export] public Vector2I Cell { get; set; }

    /// <summary>The window's title.</summary>
    [Export] public string Title { get; set; } = "Signpost";

    /// <summary>What it says.</summary>
    [Export(PropertyHint.MultilineText)] public string Text { get; set; } = "";
}
