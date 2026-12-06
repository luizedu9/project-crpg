using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Initiative and turn structure (Rulebook §5).</summary>
public sealed class TurnTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly string[] Field = ["A.B.....", "........", "......cd"];

    [Fact]
    public void Initiative_SortedByRollPlusFinesseDescending()
    {
        var battle = Started(Field, new FixedDiceRoller(5, 12, 18, 9),
            ('A', TestContent.Dummy(finesse: 4), P), ('B', TestContent.Dummy(), P),
            ('c', TestContent.Dummy(), E), ('d', TestContent.Dummy(finesse: 2), E));

        // Totals: A 9, B 12, c 18, d 11.
        Assert.Equal(new[] { Id('c'), Id('B'), Id('d'), Id('A') }, battle.State.TurnOrder);
    }

    [Fact]
    public void Initiative_Tie_HigherFinesseThenPlayerThenPlacementOrder()
    {
        var battle = Started(Field, new FixedDiceRoller(10, 12, 12, 12),
            ('A', TestContent.Dummy(finesse: 2), P), ('c', TestContent.Dummy(), E),
            ('B', TestContent.Dummy(), P), ('d', TestContent.Dummy(), E));

        // All total 12: A wins on Finesse; B (Player) before c, d (Enemy); c before d by placement.
        Assert.Equal(new[] { Id('A'), Id('B'), Id('c'), Id('d') }, battle.State.TurnOrder);
    }

    [Fact]
    public void Start_EmitsBattleRoundAndTurnStarted_AndRefreshesResources()
    {
        var battle = Create(Field, new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(stride: 5), P), ('c', TestContent.Dummy(), E));

        var events = battle.Engine.Start();

        Assert.Equal(
            new[]
            {
                "InitiativeRolling [A, c]",
                "DiceRolled A Initiative [d20 20] +0 = 20",
                "DiceRolled c Initiative [d20 1] +0 = 1",
                "BattleStarted [A, c]",
                "RoundStarted { Round = 1 }",
                "TurnStarted { Unit = A }",
            },
            events.Select(EventText.Describe));
        Assert.Equal(new TurnResources(0, 3, 0) { TurnTokens = 3 }, battle.UnitOf('A').Resources);
        Assert.Equal(TurnResources.None, battle.UnitOf('c').Resources);
        Assert.Equal(1, battle.State.Round);
    }

    [Fact]
    public void Start_Twice_Throws()
    {
        var battle = Started(Field, new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        Assert.Throws<InvalidOperationException>(() => battle.Engine.Start());
    }

    [Fact]
    public void Commands_BeforeStart_AreRejected()
    {
        var battle = Create(Field, new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.BattleNotStarted, battle.EndTurn('A').Reason);
        Assert.Equal(BattlePhase.NotStarted, battle.State.Phase);
    }

    [Fact]
    public void EndTurn_StartsNextUnit_AndNewRoundAfterLast()
    {
        var battle = Started(Field, new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        var first = battle.EndTurn('A');
        var second = battle.EndTurn('c');

        Assert.Equal(new[] { "TurnEnded { Unit = A }", "TurnStarted { Unit = c }" }, first.Events.Select(EventText.Describe));
        Assert.Equal(
            new[] { "TurnEnded { Unit = c }", "RoundStarted { Round = 2 }", "TurnStarted { Unit = A }" },
            second.Events.Select(EventText.Describe));
        Assert.Equal(2, battle.State.Round);
    }

    [Fact]
    public void EndTurn_ClearsResourcesOfFinishedUnit()
    {
        var battle = Started(Field, new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        battle.EndTurn('A');

        Assert.Equal(TurnResources.None, battle.UnitOf('A').Resources);
        Assert.Equal(new TurnResources(0, 3, 0) { TurnTokens = 3 }, battle.UnitOf('c').Resources);
    }

    [Fact]
    public void Turn_DoesNotAutoEnd_WhenMoveAndActionAreSpent()
    {
        var battle = Started(["Ac....."], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Dummy(stride: 0), P), ('c', TestContent.Dummy(), E));

        Assert.True(battle.Use('A', TestContent.Strike, 'c').IsAccepted);

        Assert.Equal(Id('A'), battle.State.ActiveUnit);
    }

    [Fact]
    public void Commands_ForAnotherUnit_AreRejectedAsNotYourTurn()
    {
        var battle = Started(Field, new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.NotYourTurn, battle.EndTurn('c').Reason);
        Assert.Equal(ValidationReason.UnknownUnit, battle.EndTurn('Z').Reason);
        Assert.Equal(Id('A'), battle.State.ActiveUnit);
    }

    [Fact]
    public void Events_AreImmutableRecordsWithValues()
    {
        IBattleEvent e = new RoundStarted(3);

        Assert.Equal(new RoundStarted(3), e);
    }
}
