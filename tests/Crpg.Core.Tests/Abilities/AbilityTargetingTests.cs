using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Tests.Grid;

namespace Crpg.Core.Tests.Abilities;

/// <summary>Ability range uses octagonal distance (Rulebook §4.2, PROJECT_SPEC §4.2).</summary>
public sealed class AbilityTargetingTests
{
    [Fact]
    public void MeleeRange1_IncludesDiagonals()
    {
        var cells = AbilityTargeting.RangeCells(TestMap.Open(5, 5), TestContent.Strike, new GridPos(2, 2));

        Assert.Equal(8, cells.Count);
        Assert.Contains(new GridPos(1, 1), cells);
        Assert.DoesNotContain(new GridPos(2, 2), cells);
    }

    [Fact]
    public void RangedMinRange_ExcludesCloserCells()
    {
        var from = new GridPos(10, 10);

        Assert.False(AbilityTargeting.IsInRange(TestContent.Bow, from, new GridPos(11, 11)));
        Assert.True(AbilityTargeting.IsInRange(TestContent.Bow, from, new GridPos(12, 10)));
        Assert.True(AbilityTargeting.IsInRange(TestContent.Bow, from, new GridPos(16, 10)));
        Assert.False(AbilityTargeting.IsInRange(TestContent.Bow, from, new GridPos(17, 10)));
    }

    [Fact]
    public void RangeCells_UseOctagonalDistance()
    {
        var from = new GridPos(6, 6);

        var cells = AbilityTargeting.RangeCells(TestMap.Open(13, 13), TestContent.Bow, from);

        Assert.All(cells, c => Assert.InRange(Octagonal.Distance(from, c), 2, 6));
        Assert.Contains(new GridPos(10, 10), cells);      // 4 diagonals = 6
        Assert.DoesNotContain(new GridPos(11, 11), cells); // 5 diagonals = 7
    }

    [Fact]
    public void RangeCells_AreClippedToTheMap()
    {
        var cells = AbilityTargeting.RangeCells(TestMap.Open(3, 3), TestContent.Bow, new GridPos(0, 0));

        Assert.All(cells, c => Assert.True(c.X is >= 0 and < 3 && c.Y is >= 0 and < 3));
        Assert.Equal(5, cells.Count);
    }
}
