using Crpg.Core.Battle;
using Crpg.Game.Presentation.Feedback;
using Crpg.Game.Presentation.Units;
using Godot;
using GridMap = Crpg.Core.Grid.GridMap;

namespace Crpg.Game.Presentation.Board;

/// <summary>The board: terrain, the cell ↔ pixel layout, unit views and the camera framing it.</summary>
public partial class BoardView : Node2D
{
    /// <summary>Terrain layer (tiles carry <c>walkable</c> / <c>blocks_sight</c> custom data).</summary>
    [Export]
    public TileMapLayer Terrain { get; set; } = null!;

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

    /// <summary>The cell ↔ pixel mapper; available after <see cref="Initialize"/>.</summary>
    public GridLayout Layout { get; private set; } = null!;

    /// <summary>Spawned unit views by id.</summary>
    public UnitViewRegistry Units { get; } = new();

    /// <summary>Builds the layout from the terrain, prepares highlights and centers the camera on <paramref name="map"/>.</summary>
    public void Initialize(GridMap map)
    {
        Layout = GridLayout.FromTileMapLayer(Terrain);
        Highlights.Initialize(Layout);
        Camera.Position = Layout.WorldBounds(map).GetCenter();
    }

    /// <summary>Creates one view per unit at its current cell.</summary>
    public void SpawnUnits(IReadOnlyBattleState state)
    {
        foreach (var unit in state.Units)
        {
            var view = UnitViewScene.Instantiate<UnitView>();
            UnitsRoot.AddChild(view);
            view.Setup(unit.Id, unit.Faction, unit.Definition.Name, unit.Hp, unit.Definition.MaxHp, Layout.CellCenter(unit.Position));
            Units.Add(view);
        }
    }
}
