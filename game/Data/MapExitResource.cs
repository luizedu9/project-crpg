using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// A way off a campaign map (Rulebook §18): its highlighted cells, the map it leads to and the entry of that map the
/// party arrives on. Every passage is two-way: the target map has an exit back.
/// </summary>
[GlobalClass]
public partial class MapExitResource : Resource
{
    /// <summary>The cells that take the party away when a hero steps on one (outside combat).</summary>
    [Export] public Godot.Collections.Array<Vector2I> Cells { get; set; } = [];

    /// <summary>The encounter it leads to (<c>res://…tres</c>; a path, so two maps can point at each other).</summary>
    [Export(PropertyHint.File, "*.tres")] public string Target { get; set; } = "";

    /// <summary>The <see cref="MapEntryResource.Id"/> of the target map the party arrives on.</summary>
    [Export] public string Entry { get; set; } = "";

    /// <summary>Hover text, e.g. "To the Ruined Village".</summary>
    [Export] public string Label { get; set; } = "";

    /// <summary>Opens only once no enemy lives on the map (the crypt's stairs after the boss).</summary>
    [Export] public bool OpensWhenCleared { get; set; }
}
