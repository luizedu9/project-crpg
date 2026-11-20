using Crpg.Core.Grid;
using Godot;
using GridMap = Crpg.Core.Grid.GridMap;

namespace Crpg.Game.Data;

/// <summary>Converts Godot content into Core definitions (spec §7.8).</summary>
public static class ContentMapper
{
    /// <summary>Tile custom-data layer that marks walkable tiles.</summary>
    public const string WalkableLayer = "walkable";

    /// <summary>Tile custom-data layer that marks sight-blocking tiles.</summary>
    public const string BlocksSightLayer = "blocks_sight";

    /// <summary>
    /// Builds a <see cref="GridMap"/> from a terrain layer authored from cell (0, 0). Cell (x, y) of the layer is
    /// <see cref="GridPos"/>(x, y); empty cells are not walkable and do not block sight.
    /// </summary>
    public static GridMap ToGridMap(TileMapLayer terrain)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        var used = terrain.GetUsedRect();
        if (used.Position.X < 0 || used.Position.Y < 0 || used.Size.X == 0)
        {
            throw new InvalidOperationException(
                $"Terrain '{terrain.Name}' must be non-empty and start at cell (0, 0); used rect is {used}.");
        }

        var width = used.End.X;
        var height = used.End.Y;
        var cells = new List<CellFlags>(width * height);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                cells.Add(ReadFlags(terrain.GetCellTileData(new Vector2I(x, y))));
            }
        }

        return new GridMap(width, height, cells);
    }

    private static CellFlags ReadFlags(TileData? tile)
    {
        if (tile is null)
        {
            return CellFlags.None;
        }

        var flags = CellFlags.None;
        if (tile.GetCustomData(WalkableLayer).AsBool())
        {
            flags |= CellFlags.Walkable;
        }

        if (tile.GetCustomData(BlocksSightLayer).AsBool())
        {
            flags |= CellFlags.BlocksSight;
        }

        return flags;
    }
}
