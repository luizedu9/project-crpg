using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.AI;

/// <summary>Ranged brain scenarios (PROJECT_SPEC §4.8). Unit A acts first in every battle; Bow is range 2–6.</summary>
public sealed class RangedBrainTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly RangedBrain Brain = new();

    private static ICommand Decide(TestBattle battle) => Brain.ChooseNext(new AiContext(battle.Engine));

    private static TestBattle Emberwarden(string[] rows, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('A', TestContent.Dummy(abilities: TestContent.Bow), E), ('c', TestContent.Dummy(), P));

    [Fact]
    public void Ranged_TargetsInRangeWithLos_ShootsLowestHp()
    {
        var battle = Started(["A..b.c"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Bow), E),
            ('b', TestContent.Dummy(hp: 9), P), ('c', TestContent.Dummy(hp: 4), P));

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.Bow.Id, new GridPos(5, 0)), Decide(battle));
    }

    [Fact]
    public void Ranged_NoLos_MovesToCheapestFiringCell_PreferringFarthestFromEnemies()
    {
        // (1,0) is blocked by the wall; (0,1) and (1,1) both cost 1 and see c; (0,1) is farther from it.
        var battle = Emberwarden(["A.#...c", "......."]);

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(0, 1)), Decide(battle));
    }

    [Fact]
    public void Ranged_AdjacentWithBowOnly_StepsAwayProvoking_ThenShoots()
    {
        var battle = Emberwarden(["Ac....", "......"], 1); // the opportunity attack misses

        var move = Assert.IsType<MoveCommand>(Decide(battle));
        var events = battle.Engine.Execute(move).Events;

        Assert.Single(events.OfType<OpportunityAttackMade>());

        Assert.InRange(Octagonal.Distance(move.Destination, battle.UnitOf('c').Position), 2, 6);
        Assert.IsType<UseAbilityCommand>(Decide(battle));
    }

    [Fact]
    public void Ranged_AdjacentWithBackupMelee_UsesIt()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(abilities: [TestContent.Bow, TestContent.Strike]), E), ('c', TestContent.Dummy(), P));

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(1, 0)), Decide(battle));
    }

    [Fact]
    public void Ranged_NoFiringCellThisTurn_ApproachesTheCheapestOne()
    {
        var battle = Emberwarden(["A..............................c"]);

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(18, 0)), Decide(battle)); // 3 Strides of 6
    }

    [Fact]
    public void Ranged_AfterShooting_EndsTurnWithoutRetreating()
    {
        var battle = Emberwarden(["A...c"], 2, 2);
        battle.Engine.Execute(Decide(battle)); // 1 token
        battle.Engine.Execute(Decide(battle)); // the second shot: 2 tokens

        Assert.Equal(new EndTurnCommand(Id('A')), Decide(battle));
    }

    [Fact]
    public void Ranged_NoFiringCellAnywhere_EndsTurn()
    {
        Assert.Equal(new EndTurnCommand(Id('A')), Decide(Emberwarden(["A#c"])));
    }
}
