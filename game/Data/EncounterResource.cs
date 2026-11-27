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

    /// <summary>Cells that start wet (Flow, Rulebook §4.9); each must be walkable.</summary>
    [Export] public Godot.Collections.Array<Vector2I> Water { get; set; } = [];

    /// <summary>Cells that start oiled (Rulebook §4.9); each must be walkable.</summary>
    [Export] public Godot.Collections.Array<Vector2I> Oil { get; set; } = [];

    /// <summary>Cells that start as rubble (Rulebook §4.9); each must be walkable.</summary>
    [Export] public Godot.Collections.Array<Vector2I> Rubble { get; set; } = [];

    /// <summary>
    /// True: the party starts out of combat and explores until enemies see it (Rulebook §18); false: a plain battle.
    /// </summary>
    [Export] public bool Exploration { get; set; }

    /// <summary>Units in placement order.</summary>
    [Export] public Godot.Collections.Array<UnitSpawnResource> Spawns { get; set; } = [];
}
