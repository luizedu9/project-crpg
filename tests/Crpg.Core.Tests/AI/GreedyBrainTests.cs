using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.AI;

/// <summary>The interim greedy brain (replaced by the §3.11 brains in M6).</summary>
public sealed class GreedyBrainTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly GreedyBrain Brain = new();

    [Fact]
    public void Brain_AttacksWeakestEnemyInRange()
    {
        var battle = Started([".b.", "Ac."], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Strike), P),
            ('b', TestContent.Dummy(hp: 9), E), ('c', TestContent.Dummy(hp: 4), E));

        var command = Brain.ChooseNext(new AiContext(battle.Engine));

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(1, 1)), command);
    }

    [Fact]
    public void Brain_MovesToCheapestAttackCell()
    {
        var battle = Started(["A.....c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Strike), P), ('c', TestContent.Dummy(), E));

        var command = Brain.ChooseNext(new AiContext(battle.Engine));

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(5, 0)), command);
    }

    [Fact]
    public void Brain_RangedUnitStepsAwayFromAdjacentEnemyToShoot()
    {
        var battle = Started(["Ac....", "......"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Bow), P), ('c', TestContent.Dummy(), E));
        var context = new AiContext(battle.Engine);

        var move = Assert.IsType<MoveCommand>(Brain.ChooseNext(context));
        battle.Engine.Execute(move);

        Assert.True(Octagonal.Distance(move.Destination, new GridPos(1, 0)) >= 2);
        Assert.IsType<UseAbilityCommand>(Brain.ChooseNext(context));
    }

    [Fact]
    public void Brain_EndsTurnAfterActing()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Dummy(abilities: TestContent.Strike), P), ('c', TestContent.Dummy(), E));
        var context = new AiContext(battle.Engine);
        battle.Engine.Execute(Brain.ChooseNext(context));

        Assert.Equal(new EndTurnCommand(Id('A')), Brain.ChooseNext(context));
    }

    [Fact]
    public void Brain_EndsTurnWhenEnemyIsUnreachable()
    {
        var battle = Started(["A#c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Strike), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(new EndTurnCommand(Id('A')), Brain.ChooseNext(new AiContext(battle.Engine)));
    }
}
