using Crpg.Core.Grid;

namespace Crpg.Core.Tests.Grid;

/// <summary>Movement paths, costs, blocking and corner cutting (Rulebook §4.2, §4.3).</summary>
public sealed class PathfinderTests
{
    private static readonly Func<GridPos, bool> NoUnits = _ => false;

    [Fact]
    public void Move_OpenField_PathCostEqualsOctagonalDistance()
    {
        var map = TestMap.Open(12, 12);
        var from = new GridPos(5, 5);
        var reachable = new Pathfinder(map).FindReachable(from, 100, NoUnits);

        foreach (var cell in reachable.Cells)
        {
            Assert.Equal(Octagonal.Distance(from, cell), reachable.CostTo(cell));
        }

        Assert.Equal(12 * 12 - 1, reachable.Cells.Count);
    }

    [Fact]
    public void Move_ThreeDiagonals_Costs4()
    {
        var path = new Pathfinder(TestMap.Open(5, 5)).FindPath(new GridPos(0, 0), new GridPos(3, 3), 10, NoUnits);

        Assert.NotNull(path);
        Assert.Equal(4, path.Cost);
        Assert.Equal(3, path.StepCount);
        Assert.Equal(1, path.EndParity);
    }

    [Fact]
    public void Move_DiagonalParityCarriesOver_FirstDiagonalCosts2WhenParityIsOdd()
    {
        var pathfinder = new Pathfinder(TestMap.Open(5, 5));

        var even = pathfinder.FindPath(new GridPos(0, 0), new GridPos(1, 1), 10, NoUnits, startParity: 0);
        var odd = pathfinder.FindPath(new GridPos(0, 0), new GridPos(1, 1), 10, NoUnits, startParity: 1);

        Assert.Equal(1, even!.Cost);
        Assert.Equal(1, even.EndParity);
        Assert.Equal(2, odd!.Cost);
        Assert.Equal(0, odd.EndParity);
    }

    [Fact]
    public void Move_SplitMove_CostsSameAsSingleMove()
    {
        var pathfinder = new Pathfinder(TestMap.Open(8, 8));
        var whole = pathfinder.FindPath(new GridPos(0, 0), new GridPos(4, 4), 10, NoUnits)!;

        var first = pathfinder.FindPath(new GridPos(0, 0), new GridPos(1, 1), 10, NoUnits)!;
        var second = pathfinder.FindPath(new GridPos(1, 1), new GridPos(4, 4), 10, NoUnits, first.EndParity)!;

        Assert.Equal(whole.Cost, first.Cost + second.Cost);
    }

    [Fact]
    public void Move_CannotCutCornerBetweenWalls()
    {
        var parsed = TestMap.Parse(
            "A#",
            "#B");

        Assert.Null(new Pathfinder(parsed.Map).FindPath(parsed.At('A'), parsed.At('B'), 10, NoUnits));
    }

    [Fact]
    public void Move_CannotCutCorner_WhenOnlyOneSideIsWall()
    {
        var parsed = TestMap.Parse(
            "A#",
            ".B");

        var path = new Pathfinder(parsed.Map).FindPath(parsed.At('A'), parsed.At('B'), 10, NoUnits)!;

        Assert.Equal(new[] { parsed.At('A'), new GridPos(0, 1), parsed.At('B') }, path.Cells);
        Assert.Equal(2, path.Cost);
    }

    [Fact]
    public void Move_CannotCutCorner_AroundChasm()
    {
        var parsed = TestMap.Parse(
            "A~",
            "~B");

        Assert.Null(new Pathfinder(parsed.Map).FindPath(parsed.At('A'), parsed.At('B'), 10, NoUnits));
    }

    [Fact]
    public void Move_WallsBlock_PathGoesAround()
    {
        var parsed = TestMap.Parse(
            "A#B",
            ".#.",
            "...");

        var path = new Pathfinder(parsed.Map).FindPath(parsed.At('A'), parsed.At('B'), 10, NoUnits)!;

        // Both diagonals around the wall end are corner cuts, so the path is six orthogonal steps.
        Assert.DoesNotContain(path.Cells, c => !parsed.Map.IsWalkable(c));
        Assert.Equal(6, path.Cost);
    }

    [Fact]
    public void Move_CannotEnterOccupiedCell()
    {
        var parsed = TestMap.Parse("A.U");
        var occupied = parsed.All('U').ToHashSet();

        Assert.Null(new Pathfinder(parsed.Map).FindPath(parsed.At('A'), parsed.At('U'), 10, occupied.Contains));
    }

    [Fact]
    public void Move_CannotPassThroughUnits()
    {
        var parsed = TestMap.Parse(
            "#####",
            "AU..B",
            "#####");
        var occupied = parsed.All('U').ToHashSet();

        Assert.Null(new Pathfinder(parsed.Map).FindPath(parsed.At('A'), parsed.At('B'), 20, occupied.Contains));
    }

    [Fact]
    public void Move_UnitsInTheWay_PathGoesAround()
    {
        var parsed = TestMap.Parse(
            ".....",
            "AUUUB",
            ".....");
        var occupied = parsed.All('U').ToHashSet();

        var path = new Pathfinder(parsed.Map).FindPath(parsed.At('A'), parsed.At('B'), 20, occupied.Contains)!;

        Assert.DoesNotContain(path.Cells, occupied.Contains);
        Assert.Equal(5, path.Cost);
    }

    [Fact]
    public void Move_CostAboveBudget_IsUnreachable()
    {
        var pathfinder = new Pathfinder(TestMap.Open(10, 1));

        Assert.NotNull(pathfinder.FindPath(new GridPos(0, 0), new GridPos(6, 0), 6, NoUnits));
        Assert.Null(pathfinder.FindPath(new GridPos(0, 0), new GridPos(7, 0), 6, NoUnits));
    }

    [Fact]
    public void Move_ToOwnCell_IsNotAPath()
    {
        Assert.Null(new Pathfinder(TestMap.Open(3, 3)).FindPath(new GridPos(1, 1), new GridPos(1, 1), 6, NoUnits));
    }

    [Fact]
    public void Move_UnlimitedBudget_DoesNotOverflow()
    {
        var path = new Pathfinder(TestMap.Open(4, 4)).FindPath(new GridPos(0, 0), new GridPos(3, 3), int.MaxValue, NoUnits);

        Assert.Equal(4, path!.Cost);
    }

    [Fact]
    public void Move_InvalidStartParity_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Pathfinder(TestMap.Open(3, 3)).FindReachable(new GridPos(0, 0), 6, NoUnits, startParity: 2));
    }
}
