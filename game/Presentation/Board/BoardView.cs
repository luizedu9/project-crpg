using Crpg.Core.Battle;
using Crpg.Core.Units;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;
using Godot;
using GridMap = Crpg.Core.Grid.GridMap;

namespace Crpg.Game.Presentation.Board;

/// <summary>The board: the encounter's map, the cell ↔ pixel layout, unit views and the camera framing it.</summary>
public partial class BoardView : Node2D
{
    /// <summary>Name of the terrain <c>TileMapLayer</c> inside every map scene.</summary>
    public const string TerrainNodeName = "Terrain";

    /// <summary>Parent node for spawned unit views.</summary>
    [Export]
    public Node2D UnitsRoot { get; set; } = null!;

    /// <summary>Scene instantiated for each unit (root must be <see cref="UnitView"/>).</summary>
    [Export]
    public PackedScene UnitViewScene { get; set; } = null!;

    /// <summary>Camera centered on the board.</summary>
    [Export]
    public Camera2D Camera { get; set; } = null!;

    /// <summary>Cell highlights drawn under the units.</summary>
    [Export]
    public HighlightLayer Highlights { get; set; } = null!;

    /// <summary>Floating numbers and ability effects, drawn above the units.</summary>
    [Export]
    public FeedbackLayer Feedback { get; set; } = null!;

    /// <summary>Terrain of the loaded map (tiles carry <c>walkable</c> / <c>blocks_sight</c>); available after <see cref="LoadMap"/>.</summary>
    public TileMapLayer Terrain { get; private set; } = null!;

    /// <summary>The cell ↔ pixel mapper; available after <see cref="Initialize"/>.</summary>
    public GridLayout Layout { get; private set; } = null!;

    /// <summary>Spawned unit views by id.</summary>
    public UnitViewRegistry Units { get; } = new();

    /// <summary>Instances <paramref name="mapScene"/> as the bottom child (under highlights and units) and finds its terrain.</summary>
    public void LoadMap(PackedScene mapScene)
    {
        ArgumentNullException.ThrowIfNull(mapScene);
        var map = mapScene.Instantiate();
        map.Name = "Map";
        AddChild(map);
        MoveChild(map, 0);
        Terrain = map.GetNodeOrNull<TileMapLayer>(TerrainNodeName)
            ?? throw new InvalidOperationException($"Map '{mapScene.ResourcePath}' has no TileMapLayer named '{TerrainNodeName}'.");
    }

    /// <summary>Builds the layout from the terrain, prepares highlights and centers the camera on <paramref name="map"/>.</summary>
    public void Initialize(GridMap map)
    {
        Layout = GridLayout.FromTileMapLayer(Terrain);
        Highlights.Initialize(Layout);
        Camera.Position = Layout.WorldBounds(map).GetCenter();
    }

    /// <summary>
    /// Creates one view per unit at its current cell, using <paramref name="visuals"/> (null = the view's default), with
    /// its equipped weapon's sprite in hand.
    /// </summary>
    public void SpawnUnits(
        IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, PackedScene?> visuals, WeaponSprites weaponSprites)
    {
        foreach (var unit in state.Units)
        {
            var view = UnitViewScene.Instantiate<UnitView>();
            UnitsRoot.AddChild(view);
            var position = Layout.CellCenter(unit.Position);
            view.Setup(unit.Id, unit.Faction, unit.Definition.Name, unit.Hp, unit.Definition.MaxHp, position,
                visuals.GetValueOrDefault(unit.Id));
            view.Visual.SetWeapon(weaponSprites.For(unit.EquippedWeapon?.Id));
            Units.Add(view);
        }
    }
}
