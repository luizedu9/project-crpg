using Crpg.Core.Grid;
using Godot;
using GridMap = Crpg.Core.Grid.GridMap;

namespace Crpg.Game.Presentation.Board;

/// <summary>The single cell ↔ pixel mapper (PROJECT_SPEC §3.1 rule 5, PROJECT_SPEC §10). Cell (0, 0)'s top-left corner is <see cref="Origin"/>.</summary>
public sealed class GridLayout
{
    /// <summary>Creates a layout with world-space <paramref name="origin"/> and <paramref name="cellSize"/> in pixels.</summary>
    public GridLayout(Vector2 origin, Vector2 cellSize)
    {
        if (cellSize.X <= 0 || cellSize.Y <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cellSize), cellSize, "Cell size must be positive.");
        }

        Origin = origin;
        CellSize = cellSize;
    }

    /// <summary>World position of the top-left corner of cell (0, 0).</summary>
    public Vector2 Origin { get; }

    /// <summary>Size of one cell in world pixels.</summary>
    public Vector2 CellSize { get; }

    /// <summary>A layout matching a terrain layer's position and tile size.</summary>
    public static GridLayout FromTileMapLayer(TileMapLayer terrain)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        var tileSet = terrain.TileSet ?? throw new InvalidOperationException($"'{terrain.Name}' has no TileSet.");
        return new GridLayout(terrain.GlobalPosition, tileSet.TileSize);
    }

    /// <summary>World position of the center of <paramref name="cell"/>.</summary>
    public Vector2 CellCenter(GridPos cell) => Origin + (new Vector2(cell.X + 0.5f, cell.Y + 0.5f) * CellSize);

    /// <summary>The cell containing world point <paramref name="world"/> (may be outside the map).</summary>
    public GridPos WorldToCell(Vector2 world)
    {
        var local = (world - Origin) / CellSize;
        return new GridPos(Mathf.FloorToInt(local.X), Mathf.FloorToInt(local.Y));
    }

    /// <summary>Cell centers for each cell of <paramref name="path"/>.</summary>
    public IReadOnlyList<Vector2> PathToWorld(IReadOnlyList<GridPos> path) => path.Select(CellCenter).ToList();

    /// <summary>World rectangle covered by <paramref name="map"/>.</summary>
    public Rect2 WorldBounds(GridMap map) => new(Origin, new Vector2(map.Width, map.Height) * CellSize);
}
