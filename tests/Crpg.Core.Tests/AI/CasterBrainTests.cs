using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.AI;

/// <summary>
/// Caster brain scenarios (spec §3.11, MAGIC_SPEC §10). Unit A (the test mage: Finesse 0, Resilience 0, 10 mana; Fire
/// Bolt at 2–6, Ice Grasp at 1) acts first; c is a 30 HP dummy.
/// </summary>
public sealed class CasterBrainTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly CasterBrain Brain = new();

    private static ICommand Decide(TestBattle battle) => Brain.ChooseNext(new AiContext(battle.Engine));

    private static TestBattle MageVsDummy(string[] rows, int maxMana = 10, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('A', TestContent.Mage(maxMana: maxMana), E), ('c', TestContent.Dummy(hp: 30), P));

    [Fact]
    public void OutOfMana_NextToAnEnemy_StaysAndEndsItsTurn()
    {
        // No mana and no weapon: the melee fallback can't attack, but it is already beside c, so it must not step from
        // one enemy-adjacent cell to the next (it used to pace until its movement ran out).
        var battle = MageVsDummy([".....", ".Ac..", "....."], maxMana: 0);

        Assert.Equal(new EndTurnCommand(Id('A')), Decide(battle));
    }

    [Fact]
    public void OutOfMana_AwayFromEnemies_StillWalksUpToThem_OnceThenStops()
    {
        var battle = MageVsDummy(["A.......c"], maxMana: 0);

        var events = AiDriver.PlayTurn(battle.Engine, _ => Brain, () => { });

        Assert.Single(events.OfType<Crpg.Core.Battle.Events.UnitMoved>());
        Assert.Equal(new GridPos(6, 0), battle.UnitOf('A').Position);
    }

    [Fact]
    public void EnemyAtRange_CastsFireBolt()
    {
        var battle = MageVsDummy(["A...c"]);

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.FireBolt.Id, new GridPos(4, 0)), Decide(battle));
    }

    [Fact]
    public void AdjacentEnemy_CastsIceGrasp()
    {
        var battle = MageVsDummy(["Ac..."]);

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.IceGrasp.Id, new GridPos(1, 0)), Decide(battle));
    }

    [Fact]
    public void OutOfRange_ApproachesToTheCheapestCastingCell()
    {
        var battle = MageVsDummy(["A..........c"]);

        var move = Assert.IsType<MoveCommand>(Decide(battle));

        Assert.Equal(new GridPos(5, 0), move.Destination); // 6 cells from c: Fire Bolt range, cheaper than touching it
    }

    [Fact]
    public void HotTarget_IsPreferredOverTheWeakest()
    {
        // Turn 1: Fire Bolt on c (+2, decays to +1). Turn 2: another bolt on c pushes it further the way it leans, which
        // outweighs d having less HP.
        var battle = Started(["A...c", ".....", "....d"], new FixedDiceRoller(20, 1, 1, 15, 3),
            ('A', TestContent.Mage(), E), ('c', TestContent.Dummy(hp: 30), P), ('d', TestContent.Dummy(hp: 10), P));
        battle.Use('A', TestContent.FireBolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('d');

        var second = Assert.IsType<UseAbilityCommand>(Decide(battle));

        Assert.Equal(1, battle.UnitOf('c').Thermal.Value);
        Assert.Equal((TestContent.FireBolt.Id, battle.UnitOf('c').Position), (second.Ability, second.Target));
    }

    [Fact]
    public void NoManaLeft_FallsBackToTheMeleeBrain()
    {
        var battle = MageVsDummy(["A.....c"], maxMana: 0);

        Assert.IsType<MoveCommand>(Decide(battle));
    }

    [Fact]
    public void ActionSpent_EndsTheTurn()
    {
        var battle = MageVsDummy(["A...c"], rolls: 2);
        battle.Engine.Execute(Decide(battle));

        Assert.IsType<EndTurnCommand>(Decide(battle));
    }
}
