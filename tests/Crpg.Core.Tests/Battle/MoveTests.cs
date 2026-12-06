using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>The Move command (Rulebook §4.3, §5).</summary>
public sealed class MoveTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly string[] Field = ["A.......", "........", "........", "...#...c"];

    private static TestBattle Battle(string[]? rows = null, int stride = 6) =>
        Started(rows ?? Field, new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(stride: stride), P), ('c', TestContent.Dummy(), E));

    [Fact]
    public void Move_SpendsPathCost_AndEmitsPath()
    {
        var battle = Battle();

        var result = battle.Move('A', new GridPos(3, 0));

        var moved = Assert.IsType<UnitMoved>(result.Events[0]);
        Assert.Single(result.Events.OfType<UnitMoved>());
        Assert.Equal(4, moved.Path.Count);
        Assert.Equal(3, moved.CostSpent);
        Assert.Equal(new GridPos(3, 0), battle.UnitOf('A').Position);
        Assert.Equal(3, battle.UnitOf('A').Resources.MovePoints);
    }

    [Fact]
    public void Move_CanBeSplit_AndDiagonalParityContinues()
    {
        var battle = Battle();

        var first = battle.Move('A', new GridPos(1, 1));
        var second = battle.Move('A', new GridPos(2, 2));

        Assert.Equal(1, Assert.IsType<UnitMoved>(first.Events[0]).CostSpent);
        Assert.Equal(2, Assert.IsType<UnitMoved>(second.Events[0]).CostSpent);
        Assert.Equal(3, battle.UnitOf('A').Resources.MovePoints);
    }

    [Fact]
    public void Move_DiagonalParity_ResetsAtTurnStart()
    {
        var battle = Battle();
        battle.Move('A', new GridPos(1, 1));
        battle.EndTurn('A');
        battle.EndTurn('c');

        var result = battle.Move('A', new GridPos(2, 2));

        Assert.Equal(1, Assert.IsType<UnitMoved>(result.Events[0]).CostSpent);
    }

    [Fact]
    public void Move_BeyondThePointsAndTokensLeft_IsRejectedAndSpendsNothing()
    {
        var battle = Battle(["A..............c"], stride: 4);
        battle.Move('A', new GridPos(2, 0)); // 1 token: 2 of 4 points left, 2 tokens

        var result = battle.Move('A', new GridPos(13, 0)); // 11 > 2 + 2 × 4

        Assert.False(result.IsAccepted);
        Assert.Equal(ValidationReason.Unreachable, result.Reason);
        Assert.Empty(result.Events);
        Assert.Equal(new GridPos(2, 0), battle.UnitOf('A').Position);
        Assert.Equal(new TurnResources(2, 2, 0) { TurnTokens = 3, StrideGained = true }, battle.UnitOf('A').Resources);
    }

    [Fact]
    public void Move_LongerThanTheStrideLeft_StartsNewStrideActions_AndTheOldPointsAreLost()
    {
        var battle = Battle(["A..........c"], stride: 4);
        battle.Move('A', new GridPos(3, 0)); // 1 token: 1 point left

        var result = battle.Move('A', new GridPos(7, 0)); // 1 step on the old point, then a new Stride for 3 more

        Assert.True(result.IsAccepted);
        Assert.Equal(new TurnResources(1, 1, 0) { TurnTokens = 3, StrideOrigin = new GridPos(4, 0), StrideGained = true }, battle.UnitOf('A').Resources);
    }

    [Fact]
    public void Move_WithNoPointsAndNoTokensLeft_IsRejected()
    {
        var battle = Battle(["A.........c"], stride: 2);
        battle.Move('A', new GridPos(2, 0));
        battle.Move('A', new GridPos(4, 0));
        battle.Move('A', new GridPos(6, 0));

        Assert.Equal(new TurnResources(0, 0, 0) { TurnTokens = 3, StrideOrigin = new GridPos(4, 0), StrideGained = true }, battle.UnitOf('A').Resources);
        Assert.Equal(ValidationReason.NoTokensLeft, battle.Move('A', new GridPos(7, 0)).Reason);
    }

    [Fact]
    public void Move_OntoOccupiedCell_IsRejected()
    {
        var battle = Battle(["Ac......"]);

        Assert.Equal(ValidationReason.Occupied, battle.Move('A', new GridPos(1, 0)).Reason);
    }

    [Fact]
    public void Move_CannotPassThroughUnits()
    {
        var battle = Battle(["#####", "Ac..B", "#####"]);

        Assert.Equal(ValidationReason.Unreachable, battle.Move('A', new GridPos(4, 1)).Reason);
    }

    [Fact]
    public void Move_CannotCutCornerBetweenWalls()
    {
        var battle = Battle(["A#.", "#..", "..c"]);

        Assert.Equal(ValidationReason.Unreachable, battle.Move('A', new GridPos(1, 1)).Reason);
    }

    [Theory]
    [InlineData(3, 3, ValidationReason.NotWalkable)]
    [InlineData(9, 0, ValidationReason.OutsideMap)]
    [InlineData(0, 0, ValidationReason.AlreadyThere)]
    public void Move_InvalidDestination_IsRejected(int x, int y, ValidationReason expected)
    {
        Assert.Equal(expected, Battle().Move('A', new GridPos(x, y)).Reason);
    }

    [Fact]
    public void Move_OnAnotherUnitsTurn_IsRejected()
    {
        Assert.Equal(ValidationReason.NotYourTurn, Battle().Move('c', new GridPos(6, 3)).Reason);
    }

    [Fact]
    public void GetReachable_UsesRemainingPointsAndParity()
    {
        var battle = Battle(stride: 3);
        battle.Move('A', new GridPos(1, 1));

        var area = battle.Engine.GetReachable(Id('A'));

        Assert.Equal(2 + (2 * 3), area.MaxCost); // the points left and two more Stride actions
        Assert.Equal(1, area.StartParity);
        Assert.Equal(2, area.CostTo(new GridPos(2, 2)));
        Assert.True(area.CanReach(new GridPos(4, 1))); // beyond the points left: a new Stride
    }
}
