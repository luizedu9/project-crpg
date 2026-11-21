using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>The Move command (spec §3.4, §3.9).</summary>
public sealed class MoveTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly string[] Field = ["A.......", "........", "........", "...#...c"];

    private static TestBattle Battle(string[]? rows = null, int speed = 6) =>
        Started(rows ?? Field, new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(speed: speed), P), ('c', TestContent.Dummy(), E));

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
    public void Move_BeyondRemainingPoints_IsRejectedAndSpendsNothing()
    {
        var battle = Battle(speed: 4);
        battle.Move('A', new GridPos(2, 0));

        var result = battle.Move('A', new GridPos(5, 0));

        Assert.False(result.IsAccepted);
        Assert.Equal(ValidationReason.Unreachable, result.Reason);
        Assert.Empty(result.Events);
        Assert.Equal(new GridPos(2, 0), battle.UnitOf('A').Position);
        Assert.Equal(2, battle.UnitOf('A').Resources.MovePoints);
    }

    [Fact]
    public void Move_WithNoPointsLeft_IsRejected()
    {
        var battle = Battle(speed: 2);
        battle.Move('A', new GridPos(2, 0));

        Assert.Equal(ValidationReason.NoMovementLeft, battle.Move('A', new GridPos(3, 0)).Reason);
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
        var battle = Battle(speed: 3);
        battle.Move('A', new GridPos(1, 1));

        var area = battle.Engine.GetReachable(Id('A'));

        Assert.Equal(2, area.MaxCost);
        Assert.Equal(1, area.StartParity);
        Assert.Equal(2, area.CostTo(new GridPos(2, 2)));
        Assert.False(area.CanReach(new GridPos(4, 1)));
    }
}
