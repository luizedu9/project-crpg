using Crpg.Core.Grid;

namespace Crpg.Core.Tests.Grid;

/// <summary>Map storage and terrain flags (Rulebook §4.2).</summary>
public sealed class GridMapTests
{
    [Fact]
    public void GridMap_ReportsTerrainFlagsPerCell()
    {
        var parsed = TestMap.Parse(
            ".#",
            "~|");
        var map = parsed.Map;

        Assert.True(map.IsWalkable(new GridPos(0, 0)));
        Assert.False(map.BlocksSight(new GridPos(0, 0)));
        Assert.False(map.IsWalkable(new GridPos(1, 0)));
        Assert.True(map.BlocksSight(new GridPos(1, 0)));
        Assert.False(map.IsWalkable(new GridPos(0, 1)));
        Assert.False(map.BlocksSight(new GridPos(0, 1)));
        Assert.True(map.IsWalkable(new GridPos(1, 1)));
        Assert.True(map.BlocksSight(new GridPos(1, 1)));
    }

    [Fact]
    public void GridMap_SizeIsDefinedPerMap()
    {
        var map = TestMap.Open(40, 25);

        Assert.Equal(40, map.Width);
        Assert.Equal(25, map.Height);
        Assert.True(map.Contains(new GridPos(39, 24)));
        Assert.False(map.Contains(new GridPos(40, 0)));
        Assert.False(map.Contains(new GridPos(0, -1)));
    }

    [Fact]
    public void GridMap_OutsideCells_AreNotWalkable()
    {
        Assert.False(TestMap.Open(3, 3).IsWalkable(new GridPos(-1, 1)));
    }

    [Fact]
    public void GridMap_GetFlagsOutside_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TestMap.Open(3, 3).GetFlags(new GridPos(3, 0)));
    }

    [Fact]
    public void GridMap_WrongCellCount_Throws()
    {
        Assert.Throws<ArgumentException>(() => new GridMap(2, 2, [CellFlags.Walkable]));
    }
}
