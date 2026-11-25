using Godot;

namespace Crpg.Game.Data;

/// <summary>An encounter edited as <c>content/encounters/*.tres</c>: a map scene plus unit spawns. Spawn order is the final initiative tie-break.</summary>
[GlobalClass]
public partial class EncounterResource : Resource
{
    /// <summary>UI name.</summary>
    [Export] public string Name { get; set; } = "";

    /// <summary>Map scene; must contain a <c>TileMapLayer</c> named <c>Terrain</c> authored from cell (0, 0).</summary>
    [Export] public PackedScene Map { get; set; } = null!;

    /// <summary>Cells that start wet (Flow, MAGIC_SPEC §7.29); each must be walkable.</summary>
    [Export] public Godot.Collections.Array<Vector2I> Water { get; set; } = [];

    /// <summary>
    /// True: the party starts out of combat and explores until enemies see it (PROJECT_SPEC §3.15); false: a plain battle.
    /// </summary>
    [Export] public bool Exploration { get; set; }

    /// <summary>Units in placement order.</summary>
    [Export] public Godot.Collections.Array<UnitSpawnResource> Spawns { get; set; } = [];
}
