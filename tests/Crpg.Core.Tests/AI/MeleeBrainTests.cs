using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.AI;

/// <summary>Melee brain scenarios (PROJECT_SPEC §4.8). Unit A acts first in every battle.</summary>
public sealed class MeleeBrainTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly MeleeBrain Brain = new();

    private static ICommand Decide(TestBattle battle) => Brain.ChooseNext(new AiContext(battle.Engine));

    [Fact]
    public void Melee_EnemiesInRange_AttacksLowestHp()
    {
        var battle = Started([".b.", "Ac."], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Strike), E),
            ('b', TestContent.Dummy(hp: 9), P), ('c', TestContent.Dummy(hp: 4), P));

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(1, 1)), Decide(battle));
    }

    [Fact]
    public void Melee_EqualHp_AttacksNearest()
    {
        var battle = Started(["A.b...c"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Spear), E),
            ('b', TestContent.Dummy(hp: 5), P), ('c', TestContent.Dummy(hp: 5), P));

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.Spear.Id, new GridPos(2, 0)), Decide(battle));
    }

    [Fact]
    public void Melee_SkipsAdjacentCellsWithoutSight_AndNeverWalksBack()
    {
        // (1, 1) touches b diagonally, but both cells beside that corner are walls: no line of sight, no attack from
        // there. The Ash-Kin Marauder must head for a cell it can strike from and never revisit a cell during its turn.
        var battle = Started(["g.....", "..#...", ".#b...", "......"], new FixedDiceRoller(20, 1, 15, 3),
            ('g', TestContent.AshKinMarauder, E), ('b', TestContent.Dummy(hp: 30), P));

        Assert.NotEqual(new MoveCommand(Id('g'), new GridPos(1, 1)), Decide(battle));
        var visited = new List<GridPos> { battle.UnitOf('g').Position };
        var events = AiDriver.PlayTurn(battle.Engine, _ => Brain, () => visited.Add(battle.UnitOf('g').Position));

        var moves = events.OfType<Crpg.Core.Battle.Events.UnitMoved>().Select(m => m.Path[^1]).ToList();
        Assert.Equal(moves.Count, moves.Distinct().Count());
        Assert.DoesNotContain(visited[0], moves);
        Assert.Contains(events, e => e is Crpg.Core.Battle.Events.AttackRolled);
    }

    [Fact]
    public void Melee_NearestEnemyIsByPathCost_NotDistance()
    {
        // b is 2 cells away but behind a wall (path cost 7); c is 5 away in a straight line (path cost 4).
        var battle = Started(["A#b", ".#.", ".#.", "...", "...", "c.."], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Strike), E),
            ('b', TestContent.Dummy(hp: 3), P), ('c', TestContent.Dummy(hp: 10), P));

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(0, 4)), Decide(battle));
    }

    [Fact]
    public void Melee_EnemyTooFar_WalksAsFarAsMovementAllows()
    {
        var battle = Started(["A.........................c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(stride: 6, abilities: TestContent.Strike), E), ('c', TestContent.Dummy(), P));

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(18, 0)), Decide(battle)); // 3 Strides of 6
    }

    [Fact]
    public void Melee_MovesAdjacent_ThenAttacks_ThenEndsTurnWithoutRetreating()
    {
        var battle = Started(["A.....c"], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Dummy(abilities: TestContent.Strike), E), ('c', TestContent.Dummy(), P));

        var move = Decide(battle);
        battle.Engine.Execute(move);
        var attack = Decide(battle);
        battle.Engine.Execute(attack);

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(5, 0)), move);
        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(6, 0)), attack);
        Assert.Equal(new EndTurnCommand(Id('A')), Decide(battle));
    }

    [Fact]
    public void Melee_GoesAroundWalls_AndArrivesOverTurns()
    {
        var battle = Started(["A#....", ".#.##.", ".#.#c.", "...#..", "......"], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Dummy(stride: 4, abilities: TestContent.Strike), E), ('c', TestContent.Dummy(), P));
        var context = new AiContext(battle.Engine);

        for (var turn = 0; turn < 6 && battle.UnitOf('A').Resources.WeaponAttacks == 0; turn++)
        {
            ICommand command;
            while ((command = Brain.ChooseNext(context)) is MoveCommand)
            {
                Assert.True(battle.Engine.Execute(command).IsAccepted);
            }

            if (command is UseAbilityCommand)
            {
                Assert.True(battle.Engine.Execute(command).IsAccepted);
                break;
            }

            battle.EndTurn('A');
            battle.EndTurn('c');
        }

        Assert.Equal(1, Octagonal.Distance(battle.UnitOf('A').Position, battle.UnitOf('c').Position));
        Assert.Equal(1, battle.UnitOf('A').Resources.WeaponAttacks);
    }

    [Fact]
    public void Melee_NoPathToAnyEnemy_EndsTurn()
    {
        var battle = Started(["A#c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(abilities: TestContent.Strike), E), ('c', TestContent.Dummy(), P));

        Assert.Equal(new EndTurnCommand(Id('A')), Decide(battle));
    }
}
