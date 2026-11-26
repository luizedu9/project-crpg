using Crpg.Core.Grid;

namespace Crpg.Core.Tests.Grid;

/// <summary>Octagonal distance and step costs (Rulebook §4.2).</summary>
public sealed class OctagonalTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, 0, 3)]
    [InlineData(0, 5, 5)]
    [InlineData(1, 1, 1)]
    [InlineData(2, 2, 3)]
    [InlineData(3, 3, 4)]
    [InlineData(4, 4, 6)]
    [InlineData(5, 2, 6)]
    [InlineData(2, 7, 8)]
    public void Octagonal_Distance_IsMaxPlusHalfMin(int dx, int dy, int expected)
    {
        Assert.Equal(expected, Octagonal.Distance(new GridPos(10, 10), new GridPos(10 + dx, 10 - dy)));
    }

    [Fact]
    public void Octagonal_ThreeDiagonals_Costs4()
    {
        Assert.Equal(4, Octagonal.Distance(new GridPos(0, 0), new GridPos(3, 3)));
    }

    [Fact]
    public void Octagonal_OrthogonalSteps_Cost1Each()
    {
        Assert.Equal(7, Octagonal.Distance(new GridPos(2, 4), new GridPos(9, 4)));
        Assert.Equal(1, Octagonal.OrthogonalStepCost);
    }

    [Fact]
    public void Octagonal_DiagonalStepCost_Alternates1And2()
    {
        var costs = Enumerable.Range(0, 6).Select(Octagonal.DiagonalStepCost);
        Assert.Equal(new[] { 1, 2, 1, 2, 1, 2 }, costs);
    }

    [Fact]
    public void Octagonal_AllEightNeighbours_AreDistance1()
    {
        var center = new GridPos(5, 5);
        for (var dx = -1; dx <= 1; dx++)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                if (dx != 0 || dy != 0)
                {
                    Assert.Equal(1, Octagonal.Distance(center, center.Offset(dx, dy)));
                }
            }
        }
    }

    [Fact]
    public void Octagonal_Distance_IsSymmetric()
    {
        var cells = from x in Enumerable.Range(0, 6) from y in Enumerable.Range(0, 6) select new GridPos(x, y);
        var all = cells.ToList();
        foreach (var a in all)
        {
            foreach (var b in all)
            {
                Assert.Equal(Octagonal.Distance(a, b), Octagonal.Distance(b, a));
            }
        }
    }

    [Theory]
    [InlineData(0, 0, 1, 1, true)]
    [InlineData(0, 0, 1, 0, false)]
    [InlineData(0, 0, 0, 1, false)]
    [InlineData(3, 3, 2, 4, true)]
    public void Octagonal_IsDiagonal_WhenBothAxesChange(int x1, int y1, int x2, int y2, bool expected)
    {
        Assert.Equal(expected, Octagonal.IsDiagonal(new GridPos(x1, y1), new GridPos(x2, y2)));
    }
}
