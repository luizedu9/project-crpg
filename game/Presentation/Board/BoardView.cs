using Crpg.Core.Battle;
using Crpg.Core.Conditions;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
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

    /// <summary>Name of the optional props <c>TileMapLayer</c> (objects drawn over the floor) inside a map scene.</summary>
    public const string PropsNodeName = "Props";

    /// <summary>Parent node for spawned unit views.</summary>
    [Export]
    public Node2D UnitsRoot { get; set; } = null!;

    /// <summary>Scene instantiated for each unit (root must be <see cref="UnitView"/>).</summary>
    [Export]
    public PackedScene UnitViewScene { get; set; } = null!;

    /// <summary>
    /// Visual scene per object content id (e.g. <c>stone_wall</c> → <c>StoneObjectVisual.tscn</c>); objects without an
    /// entry use the view's default visual.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<string, PackedScene> ObjectVisuals { get; set; } = new();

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

    /// <summary>
    /// Props of the loaded map, drawn over the terrain (tiles carry <c>walkable</c> / <c>blocks_sight</c> too); null when
    /// the map has none. Available after <see cref="LoadMap"/>.
    /// </summary>
    public TileMapLayer? Props { get; private set; }

    /// <summary>The cell ↔ pixel mapper; available after <see cref="Initialize"/>.</summary>
    public GridLayout Layout { get; private set; } = null!;

    /// <summary>Wet cells (and steam) drawn over the terrain, under the highlights; available after <see cref="Initialize"/>.</summary>
    public GroundLayer Ground { get; private set; } = null!;

    /// <summary>Vision cones of enemies outside combat, above the water; available after <see cref="Initialize"/>.</summary>
    public VisionLayer Vision { get; private set; } = null!;

    /// <summary>Debug view of a fight's combat range, above the cones; available after <see cref="Initialize"/>.</summary>
    public CombatRangeLayer CombatRange { get; private set; } = null!;

    /// <summary>Markers on the cells holding drops (Rulebook §8.6), above the ground tints.</summary>
    public DropLayer Drops { get; private set; } = null!;

    /// <summary>The open exits of a campaign map (Rulebook §18), above the drops; available after <see cref="Initialize"/>.</summary>
    public ExitLayer Exits { get; private set; } = null!;

    /// <summary>Spawned unit views by id.</summary>
    public UnitViewRegistry Units { get; } = new();

    /// <summary>Instances <paramref name="mapScene"/> as the bottom child (under highlights and units) and finds its terrain and props.</summary>
    public void LoadMap(PackedScene mapScene)
    {
        ArgumentNullException.ThrowIfNull(mapScene);
        var map = mapScene.Instantiate();
        map.Name = "Map";
        AddChild(map);
        MoveChild(map, 0);
        Terrain = map.GetNodeOrNull<TileMapLayer>(TerrainNodeName)
            ?? throw new InvalidOperationException($"Map '{mapScene.ResourcePath}' has no TileMapLayer named '{TerrainNodeName}'.");
        Props = map.GetNodeOrNull<TileMapLayer>(PropsNodeName);
    }

    /// <summary>
    /// Builds the layout from the terrain, adds the water and vision layers above the map, prepares highlights and centers the camera
    /// on <paramref name="map"/>.
    /// </summary>
    public void Initialize(GridMap map)
    {
        Layout = GridLayout.FromTileMapLayer(Terrain);
        Ground = new GroundLayer { Name = "Ground" };
        AddChild(Ground);
        MoveChild(Ground, Terrain.GetParent().GetIndex() + 1);
        Ground.Initialize(Layout);
        Vision = new VisionLayer { Name = "Vision" };
        AddChild(Vision);
        MoveChild(Vision, Ground.GetIndex() + 1);
        Vision.Initialize(Layout);
        CombatRange = new CombatRangeLayer { Name = "CombatRange" };
        AddChild(CombatRange);
        MoveChild(CombatRange, Vision.GetIndex() + 1);
        CombatRange.Initialize(Layout);
        Drops = new DropLayer { Name = "Drops" };
        AddChild(Drops);
        MoveChild(Drops, CombatRange.GetIndex() + 1);
        Drops.Initialize(Layout);
        Exits = new ExitLayer { Name = "Exits" };
        AddChild(Exits);
        MoveChild(Exits, Drops.GetIndex() + 1);
        Exits.Initialize(Layout);
        Highlights.Initialize(Layout);
        Camera.Position = Layout.WorldBounds(map).GetCenter();
    }

    /// <summary>
    /// Creates one view per unit at its current cell, using <paramref name="visuals"/> (null = the view's default), with
    /// its equipped weapon's sprite in hand. A map returned to (the campaign, Rulebook §18) may hold the dead — their
    /// views are made but hidden — and Unconscious heroes, shown lying on their cells (Rulebook §3.3), and objects raised in an earlier fight (Stone Pillars), shown with their object
    /// visual. Ambushers lying hidden (Rulebook §18) start hidden.
    /// </summary>
    public void SpawnUnits(
        IReadOnlyBattleState state, IReadOnlyDictionary<UnitId, PackedScene?> visuals, ItemSprites itemSprites)
    {
        ArgumentNullException.ThrowIfNull(state);
        foreach (var unit in state.Units)
        {
            if (unit.IsObject)
            {
                if (unit.IsAlive)
                {
                    SpawnObject(unit.Id, unit.Definition.Id, unit.Definition.Name, unit.Cells, unit.Hp, unit.MaxHp);
                }

                continue;
            }

            var view = UnitViewScene.Instantiate<UnitView>();
            UnitsRoot.AddChild(view);
            var position = Layout.CellCenter(unit.Position);
            view.Setup(unit.Id, unit.Faction, unit.Definition.Name, unit.Hp, unit.MaxHp, position,
                visuals.GetValueOrDefault(unit.Id));
            view.Visual.SetWeapon(itemSprites.For(unit.EquippedWeapon?.Id));
            var (dx, dy) = unit.Facing.Step();
            view.Visual.SetFacing(new Vector2(dx, dy));
            if (unit.HasPool(PoolKind.Heat))
            {
                view.Visual.SetHeat(HeatStages.Of(unit.Heat.Value, unit.Heat.Max));
            }

            view.Visible = unit.IsOnBoard && !unit.IsHidden;
            if (unit.IsDowned || unit.IsUnconscious)
            {
                view.Visual.ShowLying();
            }

            foreach (var condition in unit.Conditions) // a combat loaded from a save (PROJECT_SPEC §4.11)
            {
                if (condition.Definition.Id == ConditionCatalog.Default.Charged.Id)
                {
                    view.SetCharged(true);
                }
                else if (condition.Definition.Id == ConditionCatalog.Default.Wet.Id)
                {
                    view.SetWet(true);
                }

                view.SetCondition(condition.Definition.Id, condition.Definition.Name, condition.Stacks);
            }

            Units.Add(view);
        }
    }

    /// <summary>
    /// Creates the view of an object raised during the battle (Solidify's Stone Wall, Rulebook §17) at its first cell, covering
    /// <paramref name="cells"/>; <paramref name="maxHp"/> defaults to <paramref name="hp"/> (a new object).
    /// </summary>
    public UnitView SpawnObject(
        UnitId id, string contentId, string name, IReadOnlyList<Core.Grid.GridPos> cells, int hp, int? maxHp = null)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var view = UnitViewScene.Instantiate<UnitView>();
        UnitsRoot.AddChild(view);
        var origin = Layout.CellCenter(cells[0]);
        view.Setup(id, Faction.Neutral, name, hp, maxHp ?? hp, origin, ObjectVisuals.GetValueOrDefault(contentId));
        if (view.Visual is ObjectBlockVisual wall)
        {
            wall.SetCells(cells.Select(c => Layout.CellCenter(c) - origin), Layout.CellSize);
        }

        Units.Add(view);
        return view;
    }
}
