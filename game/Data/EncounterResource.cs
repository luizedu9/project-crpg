using Godot;

namespace Crpg.Game.Data;

/// <summary>An encounter edited as <c>content/encounters/*.tres</c>: a map scene plus unit spawns. Spawn order is the final initiative tie-break.</summary>
[GlobalClass]
public partial class EncounterResource : Resource
{
    /// <summary>
    /// The map's stable id: saved games name the map by it (PROJECT_SPEC §4.11), so the file may move or be renamed. Never
    /// change it once released — add an alias in <c>content/settings/save_aliases.tres</c> instead.
    /// </summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>UI name.</summary>
    [Export] public string Name { get; set; } = "";

    /// <summary>
    /// Map scene; must contain a <c>TileMapLayer</c> named <c>Terrain</c> (the floor) authored from cell (0, 0), and may
    /// contain one named <c>Props</c> (objects drawn over the floor).
    /// </summary>
    [Export] public PackedScene Map { get; set; } = null!;

    /// <summary>Cells that start wet (Rulebook §4.9); each must be walkable.</summary>
    [Export] public Godot.Collections.Array<Vector2I> Water { get; set; } = [];

    /// <summary>Cells that start oiled (Rulebook §4.9); each must be walkable.</summary>
    [Export] public Godot.Collections.Array<Vector2I> Oil { get; set; } = [];

    /// <summary>
    /// True: the party starts out of combat and explores until enemies see it (Rulebook §18); false: a plain battle.
    /// </summary>
    [Export] public bool Exploration { get; set; }

    /// <summary>Units in placement order.</summary>
    [Export] public Godot.Collections.Array<UnitSpawnResource> Spawns { get; set; } = [];

    /// <summary>Campaign maps (Rulebook §18): the ways to other maps; ignored outside a campaign.</summary>
    [Export] public Godot.Collections.Array<MapExitResource> Exits { get; set; } = [];

    /// <summary>Campaign maps: where the party arrives from other maps (by <see cref="MapEntryResource.Id"/>).</summary>
    [Export] public Godot.Collections.Array<MapEntryResource> Entries { get; set; } = [];

    /// <summary>Signs to read (Rulebook §18).</summary>
    [Export] public Godot.Collections.Array<SignResource> Signs { get; set; } = [];

    /// <summary>Campaign maps: clearing this map completes the campaign (the boss's lair).</summary>
    [Export] public bool CompletesCampaign { get; set; }

    /// <summary>
    /// The level every hero starts this encounter at (Rulebook §3.4), 1–12; 1 by default. A test bed for tiered spells:
    /// a saved game keeps its own levels.
    /// </summary>
    [Export(PropertyHint.Range, "1,12")] public int HeroLevel { get; set; } = 1;
}
