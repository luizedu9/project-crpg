using Crpg.Core.Grid;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Where the party stands when it arrives on a campaign map through an exit (Rulebook §18).</summary>
[GlobalClass]
public partial class MapEntryResource : Resource
{
    /// <summary>The name exits use to arrive here (<see cref="MapExitResource.Entry"/>).</summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>The cells the living heroes take, in party order (a taken cell gives the nearest free one).</summary>
    [Export] public Godot.Collections.Array<Vector2I> Cells { get; set; } = [];

    /// <summary>Where the party looks on arrival.</summary>
    [Export] public Facing Facing { get; set; } = Facing.East;
}
