using Crpg.Core.Grid;

namespace Crpg.Core.Tests.Grid;

/// <summary>Reachable-area queries used for movement highlights (Rulebook §4.3, PROJECT_SPEC §5).</summary>
public sealed class ReachableAreaTests
{
    private static readonly string[] Cluttered =
    [
        "..........",
        "..#....~..",
        "..#.U..~..",
        "..#....|..",
        "....A.....",
        ".###...U..",
        "......#...",
        "..~...#...",
    ];

    [Fact]
    public void Reachable_ExcludesOriginWallsAndOccupiedCells()
    {
        var parsed = TestMap.Parse(Cluttered);
        var occupied = parsed.All('U').ToHashSet();

        var area = new Pathfinder(parsed.Map).FindReachable(parsed.At('A'), 6, occupied.Contains);

        Assert.False(area.CanReach(parsed.At('A')));
        Assert.All(area.Cells, c => Assert.True(parsed.Map.IsWalkable(c)));
        Assert.All(occupied, c => Assert.False(area.CanReach(c)));
    }

    [Fact]
    public void Reachable_EveryPathIsLegalAndWithinBudget()
    {
        var parsed = TestMap.Parse(Cluttered);
        var occupied = parsed.All('U').ToHashSet();
        const int budget = 6;

        var area = new Pathfinder(parsed.Map).FindReachable(parsed.At('A'), budget, occupied.Contains);

        foreach (var cell in area.Cells)
        {
            var path = area.PathTo(cell);
            Assert.Equal(parsed.At('A'), path.Start);
            Assert.Equal(cell, path.Destination);
            Assert.InRange(path.Cost, 1, budget);
            Assert.Equal(path.Cost, ReplayCost(parsed.Map, path, occupied));
        }
    }

    [Fact]
    public void Reachable_CostsMatchFindPath()
    {
        var parsed = TestMap.Parse(Cluttered);
        var occupied = parsed.All('U').ToHashSet();
        var pathfinder = new Pathfinder(parsed.Map);

        var area = pathfinder.FindReachable(parsed.At('A'), 6, occupied.Contains, startParity: 1);

        foreach (var cell in area.Cells)
        {
            var path = pathfinder.FindPath(parsed.At('A'), cell, 6, occupied.Contains, startParity: 1);
            Assert.Equal(path!.Cost, area.CostTo(cell));
        }
    }

    [Fact]
    public void Reachable_IsDeterministic()
    {
        var parsed = TestMap.Parse(Cluttered);
        var pathfinder = new Pathfinder(parsed.Map);

        var a = pathfinder.FindReachable(parsed.At('A'), 6, _ => false);
        var b = pathfinder.FindReachable(parsed.At('A'), 6, _ => false);

        Assert.Equal(a.Cells.Order(Comparer), b.Cells.Order(Comparer));
        Assert.All(a.Cells, c => Assert.Equal(a.PathTo(c).Cells, b.PathTo(c).Cells));
    }

    [Fact]
    public void Reachable_UnreachableCell_ThrowsOnCostAndPath()
    {
        var area = new Pathfinder(TestMap.Open(10, 1)).FindReachable(new GridPos(0, 0), 2, _ => false);

        Assert.Null(area.TryGetPath(new GridPos(5, 0)));
        Assert.Throws<InvalidOperationException>(() => area.CostTo(new GridPos(5, 0)));
        Assert.Throws<InvalidOperationException>(() => area.PathTo(new GridPos(5, 0)));
    }

    private static readonly Comparer<GridPos> Comparer =
        Comparer<GridPos>.Create((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));

    /// <summary>Re-walks a path step by step applying the rules independently of the pathfinder.</summary>
    private static int ReplayCost(GridMap map, GridPath path, HashSet<GridPos> occupied)
    {
        int cost = 0, diagonals = 0; // these areas start with parity 0
        for (var i = 1; i < path.Cells.Count; i++)
        {
            GridPos from = path.Cells[i - 1], to = path.Cells[i];
            Assert.Equal(1, Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)));
            Assert.True(map.IsWalkable(to));
            Assert.DoesNotContain(to, occupied);
            if (Octagonal.IsDiagonal(from, to))
            {
                Assert.True(map.IsWalkable(new GridPos(to.X, from.Y)) && map.IsWalkable(new GridPos(from.X, to.Y)));
                cost += Octagonal.DiagonalStepCost(diagonals++);
            }
            else
            {
                cost += Octagonal.OrthogonalStepCost;
            }
        }

        Assert.Equal(diagonals % 2, path.EndParity);
        return cost;
    }
}
