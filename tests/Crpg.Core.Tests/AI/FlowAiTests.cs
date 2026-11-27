using Crpg.Core.Abilities;
using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.AI;

/// <summary>
/// The caster brain with Flow spells (PROJECT_SPEC §4.8, Rulebook §4.9). Unit A is an enemy test mage (Might 2, Finesse 0, 10 mana)
/// knowing the given spells and acting first; the other letters are 30 HP player dummies. <c>,</c> is a wet cell.
/// </summary>
public sealed class FlowAiTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly CasterBrain Brain = new();

    private static ICommand Decide(TestBattle battle) => Brain.ChooseNext(new AiContext(battle.Engine));

    private static (char, UnitDefinition, Faction) Caster(params AbilityDefinition[] spells) =>
        ('A', TestContent.Arcwright() with { Spells = spells }, E);

    private static (char, UnitDefinition, Faction) Foe(char marker) => (marker, TestContent.Dummy(hp: 30), P);

    [Fact]
    public void WithWaterInReach_ItLashes()
    {
        var battle = Started(["A,..c"], new FixedDiceRoller(20, 1), Caster(TestContent.WaterLash), Foe('c'));

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.WaterLash.Id, new GridPos(4, 0)), Decide(battle));
    }

    [Fact]
    public void WithNoWaterInReach_ItWalksToTheNearestCellWithWaterInReach()
    {
        var battle = Started(["A.....,.c"], new FixedDiceRoller(20, 1), Caster(TestContent.WaterLash), Foe('c'));

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(3, 0)), Decide(battle));
    }

    [Fact]
    public void ItGustsAnEnemyIntoAWall()
    {
        var battle = Started(["A.c#", "...."], new FixedDiceRoller(20, 1, 15, 1, 3), Caster(TestContent.Gust), Foe('c'));

        var command = Assert.IsType<UseAbilityCommand>(Decide(battle));

        Assert.Equal(TestContent.Gust.Id, command.Ability);
        Assert.True(battle.Engine.Execute(command).IsAccepted);
    }

    [Fact]
    public void ItGusts_ForTheDamage_EvenIntoOpenGround()
    {
        // Gust deals 1d4 + Might (Rulebook §13), so it is worth casting without a collision
        var battle = Started(["A.c....", "......."], new FixedDiceRoller(20, 1), Caster(TestContent.Gust), Foe('c'));

        Assert.Equal(TestContent.Gust.Id, Assert.IsType<UseAbilityCommand>(Decide(battle)).Ability);
    }

    [Fact]
    public void ABlindShooterInTheSteam_WalksOutOfItToShoot()
    {
        var pyromancer = TestContent.Arcwright() with { Spells = [TestContent.ThermalBolt] };
        var battle = Started(["A.....,c", "........"], new FixedDiceRoller(20, 1, 15, 3),
            ('A', pyromancer, P), ('c', TestContent.Dummy(hp: 30), E));
        battle.EndTurn('A');
        battle.Engine.Execute(new MoveCommand(Id('c'), new GridPos(6, 0)));
        battle.EndTurn('c');
        battle.Engine.Execute(new UseAbilityCommand(Id('A'), TestContent.ThermalBolt.Id, new GridPos(6, 0))); // steam 5..7
        battle.EndTurn('A');
        Assert.True(battle.UnitOf('c').HasCondition("blind"));

        var move = Assert.IsType<MoveCommand>(new RangedBrain().ChooseNext(new AiContext(battle.Engine)));

        Assert.DoesNotContain(move.Destination, battle.State.Steam);
        Assert.True(battle.Engine.Execute(move).IsAccepted);
        Assert.False(battle.UnitOf('c').HasCondition("blind"));
    }

    [Fact]
    public void AfterItsAction_ItDrawsWaterUnderADryEnemy()
    {
        var battle = Started(["A,,c", "...d"], new FixedDiceRoller(20, 1, 1, 15, 5),
            Caster(TestContent.WaterLash, TestContent.DrawWater), Foe('c'), Foe('d'));
        var lash = Decide(battle);
        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.WaterLash.Id, new GridPos(3, 0)), lash);
        battle.Engine.Execute(lash);

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.DrawWater.Id, new GridPos(3, 1)), Decide(battle));
    }
}
