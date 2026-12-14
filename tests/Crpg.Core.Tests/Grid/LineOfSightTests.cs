using Crpg.Core.Grid;

namespace Crpg.Core.Tests.Grid;

/// <summary>Line of sight with a supercover line (Rulebook §4.5).</summary>
public sealed class LineOfSightTests
{
    [Fact]
    public void Los_OpenField_IsClear()
    {
        var map = TestMap.Open(10, 10);

        Assert.True(LineOfSight.HasLineOfSight(map, new GridPos(0, 0), new GridPos(9, 4)));
    }

    [Fact]
    public void Los_WallBetween_Blocks()
    {
        var parsed = TestMap.Parse("A.#.B");

        Assert.False(LineOfSight.HasLineOfSight(parsed.Map, parsed.At('A'), parsed.At('B')));
    }

    [Fact]
    public void Los_ChasmBetween_DoesNotBlock()
    {
        var parsed = TestMap.Parse("A.~.B");

        Assert.True(LineOfSight.HasLineOfSight(parsed.Map, parsed.At('A'), parsed.At('B')));
    }

    [Fact]
    public void Los_WalkableSightBlocker_Blocks()
    {
        var parsed = TestMap.Parse("A.|.B");

        Assert.False(LineOfSight.HasLineOfSight(parsed.Map, parsed.At('A'), parsed.At('B')));
    }

    [Fact]
    public void Los_EndpointCells_DoNotBlockThemselves()
    {
        var parsed = TestMap.Parse("|..|");

        Assert.True(LineOfSight.HasLineOfSight(parsed.Map, new GridPos(0, 0), new GridPos(3, 0)));
    }

    [Fact]
    public void Los_OrthogonallyAdjacent_AlwaysClear()
    {
        var parsed = TestMap.Parse(
            "###",
            "AB#",
            "###");

        Assert.True(LineOfSight.HasLineOfSight(parsed.Map, parsed.At('A'), parsed.At('B')));
    }

    [Fact]
    public void Los_DiagonalPastASingleWallCorner_IsClear()
    {
        var oneSide = TestMap.Parse(
            "A#",
            ".B");
        var bothOpen = TestMap.Parse(
            "A.",
            ".B");

        Assert.True(LineOfSight.HasLineOfSight(oneSide.Map, oneSide.At('A'), oneSide.At('B')));
        Assert.True(LineOfSight.HasLineOfSight(bothOpen.Map, bothOpen.At('A'), bothOpen.At('B')));
    }

    [Fact]
    public void Los_DiagonalBetweenTwoWallCorners_IsBlocked()
    {
        var parsed = TestMap.Parse(
            "A#",
            "#B");

        Assert.False(LineOfSight.HasLineOfSight(parsed.Map, parsed.At('A'), parsed.At('B')));
    }

    [Fact]
    public void Los_LongLineThroughCornerGap_BlockedOnlyWhenBothSidesBlock()
    {
        // A→B passes two corners: between (1,0)/(0,1) and between (2,1)/(1,2), and crosses (1,1) itself.
        var oneWallPerCorner = TestMap.Parse(
            "A#.",
            "...",
            ".#B");
        var bothWallsAtFirstCorner = TestMap.Parse(
            "A#.",
            "#..",
            "..B");
        var wallOnTheLine = TestMap.Parse(
            "A..",
            ".#.",
            "..B");

        Assert.True(LineOfSight.HasLineOfSight(oneWallPerCorner.Map, oneWallPerCorner.At('A'), oneWallPerCorner.At('B')));
        Assert.False(LineOfSight.HasLineOfSight(
            bothWallsAtFirstCorner.Map, bothWallsAtFirstCorner.At('A'), bothWallsAtFirstCorner.At('B')));
        Assert.False(LineOfSight.HasLineOfSight(wallOnTheLine.Map, wallOnTheLine.At('A'), wallOnTheLine.At('B')));
    }

    [Fact]
    public void Los_AdjacentDiagonal_PastWallWithUnitOnOtherSide_IsClear()
    {
        // The screenshot case: unit above, wall to the right — units never block, one wall corner doesn't either.
        var parsed = TestMap.Parse(
            "wG",
            "F#");

        Assert.True(LineOfSight.HasLineOfSight(parsed.Map, parsed.At('F'), parsed.At('G')));
    }

    [Fact]
    public void Los_SupercoverLine_IncludesBothCellsAtExactCorner()
    {
        var line = LineOfSight.SupercoverLine(new GridPos(0, 0), new GridPos(2, 2));

        GridPos[] expected = [new(0, 0), new(1, 0), new(0, 1), new(1, 1), new(2, 1), new(1, 2), new(2, 2)];
        Assert.Equal(expected, line);
    }

    [Fact]
    public void Los_SupercoverLine_TouchesEveryCrossedCell()
    {
        // Center (0.5,0.5) → (3.5,1.5) crosses border x=1 inside row 0, then passes exactly through corner (2,1).
        var line = LineOfSight.SupercoverLine(new GridPos(0, 0), new GridPos(3, 1));

        GridPos[] expected = [new(0, 0), new(1, 0), new(2, 0), new(1, 1), new(2, 1), new(3, 1)];
        Assert.Equal(expected, line);
    }

    [Fact]
    public void Los_IsSymmetric()
    {
        var parsed = TestMap.Parse(
            "........",
            "..#.....",
            "....|...",
            ".#......",
            "......#.",
            "...#....");
        var map = parsed.Map;
        var cells = (from x in Enumerable.Range(0, map.Width)
                     from y in Enumerable.Range(0, map.Height)
                     select new GridPos(x, y)).ToList();

        foreach (var a in cells)
        {
            foreach (var b in cells)
            {
                Assert.Equal(LineOfSight.HasLineOfSight(map, a, b), LineOfSight.HasLineOfSight(map, b, a));
                Assert.Equal(
                    LineOfSight.SupercoverLine(a, b).ToHashSet(),
                    LineOfSight.SupercoverLine(b, a).ToHashSet());
            }
        }
    }

    [Fact]
    public void FirstBlocker_WallsBetween_IsTheNearestWall()
    {
        var parsed = TestMap.Parse("A.#.#B");

        Assert.Equal(new GridPos(2, 0), LineOfSight.FirstBlocker(parsed.Map, parsed.At('A'), parsed.At('B')));
        Assert.Equal(new GridPos(4, 0), LineOfSight.FirstBlocker(parsed.Map, parsed.At('B'), parsed.At('A')));
    }

    [Fact]
    public void FirstBlocker_ClearLine_IsNull()
    {
        var parsed = TestMap.Parse("A.~.B");

        Assert.Null(LineOfSight.FirstBlocker(parsed.Map, parsed.At('A'), parsed.At('B')));
    }

    [Fact]
    public void FirstBlocker_BlockedCorner_IsASideCell()
    {
        var parsed = TestMap.Parse(
            "A#",
            "#B");

        Assert.Equal(new GridPos(1, 0), LineOfSight.FirstBlocker(parsed.Map, parsed.At('A'), parsed.At('B')));
    }

    [Fact]
    public void Los_CellOutsideMap_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => LineOfSight.HasLineOfSight(TestMap.Open(3, 3), new GridPos(0, 0), new GridPos(5, 0)));
    }

    [Fact]
    public void Ray_GoesThroughTheClickedCellAtAnyAngle_OneCellPerStep_WithinTheRadius()
    {
        var map = TestMap.Open(20, 10);
        var from = new GridPos(0, 0);

        var ray = LineOfSight.Ray(map, from, new GridPos(2, 1), 10);

        Assert.DoesNotContain(from, ray);
        Assert.Contains(new GridPos(2, 1), ray);
        Assert.Contains(new GridPos(6, 3), ray); // past the clicked cell, on the same line
        Assert.All(ray, c => Assert.True(Octagonal.Distance(from, c) <= 10));
        Assert.All(ray.Zip(ray.Skip(1)), p => Assert.True(
            Math.Max(Math.Abs(p.First.X - p.Second.X), Math.Abs(p.First.Y - p.Second.Y)) == 1)); // thin: one cell a step
    }

    [Fact]
    public void Ray_StopsBeforeAWall()
    {
        var map = TestMap.Parse("...#..").Map;

        Assert.Equal([new GridPos(1, 0), new GridPos(2, 0)], LineOfSight.Ray(map, new GridPos(0, 0), new GridPos(1, 0), 10));
    }
}
