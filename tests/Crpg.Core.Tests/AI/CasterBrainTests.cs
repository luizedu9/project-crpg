using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.AI;

/// <summary>
/// Caster brain scenarios (PROJECT_SPEC §4.8). Unit A (the test mage: Finesse 0, Resilience 0, 10 mana; Fire
/// Bolt at 2–6, Ice Grasp at 1) acts first; c is a 30 HP dummy.
/// </summary>
public sealed class CasterBrainTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly CasterBrain Brain = new();

    private static ICommand Decide(TestBattle battle) => Brain.ChooseNext(new AiContext(battle.Engine));

    private static TestBattle ArcwrightVsDummy(string[] rows, int maxMana = 10, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('A', TestContent.Arcwright(maxMana: maxMana), E), ('c', TestContent.Dummy(hp: 30), P));

    [Fact]
    public void OutOfMana_NextToAnEnemy_StrikesUnarmed()
    {
        // No mana and no weapon: the melee fallback strikes unarmed (Rulebook §8.1) where it stands.
        var battle = ArcwrightVsDummy([".....", ".Ac..", "....."], maxMana: 0);

        Assert.Equal(
            new UseAbilityCommand(Id('A'), battle.State.Rules.UnarmedStrike.Id, new GridPos(2, 1)), Decide(battle));
    }

    [Fact]
    public void OutOfMana_AwayFromEnemies_WalksUpToThem_OnceThenStrikesUnarmed()
    {
        var battle = ArcwrightVsDummy(["A.......c"], maxMana: 0, 1); // the Strike misses (natural 1)

        var events = AiDriver.PlayTurn(battle.Engine, _ => Brain, () => { });

        Assert.Single(events.OfType<Crpg.Core.Battle.Events.UnitMoved>());
        Assert.Equal(new GridPos(7, 0), battle.UnitOf('A').Position); // two Strides: right beside it
        Assert.Single(events.OfType<Crpg.Core.Battle.Events.AttackRolled>()); // its last token: Strike (Rulebook §8.1)
    }

    [Fact]
    public void EnemyAtRange_CastsThermalBolt()
    {
        var battle = ArcwrightVsDummy(["A...c"]);

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.ThermalBolt.Id, new GridPos(4, 0)), Decide(battle));
    }

    [Fact]
    public void AdjacentEnemy_CastsIceGrasp()
    {
        var battle = ArcwrightVsDummy(["Ac..."]);

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.IceGrasp.Id, new GridPos(1, 0)), Decide(battle));
    }

    [Fact]
    public void OutOfRange_ApproachesToTheCheapestCastingCell()
    {
        var battle = ArcwrightVsDummy(["A..........c"]);

        var move = Assert.IsType<MoveCommand>(Decide(battle));

        Assert.Equal(new GridPos(5, 0), move.Destination); // 6 cells from c: Thermal Bolt range, cheaper than touching it
    }

    [Fact]
    public void HotTarget_IsPreferredOverTheWeakest()
    {
        // Turn 1: Thermal Bolt on c (+3, decays to +2). Turn 2: another bolt on c pushes it further the way it leans, which
        // outweighs d having less HP.
        var battle = Started(["A...c", ".....", "....d"], new FixedDiceRoller(20, 1, 1, 15, 3),
            ('A', TestContent.Arcwright(), E), ('c', TestContent.Dummy(hp: 30), P), ('d', TestContent.Dummy(hp: 10), P));
        battle.Use('A', TestContent.ThermalBolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('d');

        var second = Assert.IsType<UseAbilityCommand>(Decide(battle));

        Assert.Equal(2, battle.UnitOf('c').Thermal.Value);
        Assert.Equal((TestContent.ThermalBolt.Id, battle.UnitOf('c').Position), (second.Ability, second.Target));
    }

    [Fact]
    public void NoManaLeft_FallsBackToTheMeleeBrain()
    {
        var battle = ArcwrightVsDummy(["A.....c"], maxMana: 0);

        Assert.IsType<MoveCommand>(Decide(battle));
    }

    [Fact]
    public void TooFewTokensForAnotherCast_EndsTheTurn_WithoutWalkingAway()
    {
        var battle = ArcwrightVsDummy(["A...c"], rolls: 2);
        battle.Engine.Execute(Decide(battle)); // Thermal Bolt: 2 tokens, 1 left

        Assert.IsType<EndTurnCommand>(Decide(battle));
    }
}
