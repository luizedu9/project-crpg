using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.AI;

/// <summary>How brains choose between carried weapons (PROJECT_SPEC §4.8, Rulebook §8). Unit A acts first.</summary>
public sealed class WeaponChoiceTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static ICommand Decide(IAiBrain brain, TestBattle battle) => brain.ChooseNext(new AiContext(battle.Engine));

    private static TestBattle AshKinMarauder(string[] rows, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]), ('A', TestContent.AshKinMarauder, E), ('c', TestContent.Dummy(hp: 30), P));

    [Fact]
    public void Melee_EnemyReachableThisTurn_KeepsTheScimitar()
    {
        var battle = AshKinMarauder(["A.....c"]);

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(5, 0)), Decide(new MeleeBrain(), battle));
    }

    [Fact]
    public void Melee_EnemyOutOfReach_EquipsJavelinThrowsIt_ThenRearmsNextTurn()
    {
        // Enemy across a chasm (no melee path), 7 cells away: in throw range (2–6) after one step.
        var battle = AshKinMarauder(["A..~~~~c"], 15, 3);
        var brain = new MeleeBrain();

        Assert.Equal(new EquipItemCommand(Id('A'), "javelin", EquipmentSlot.RightHand), Decide(brain, battle));
        battle.Engine.Execute(Decide(brain, battle));
        var move = Assert.IsType<MoveCommand>(Decide(brain, battle));
        battle.Engine.Execute(move);
        var throwCommand = Assert.IsType<UseAbilityCommand>(Decide(brain, battle));
        battle.Engine.Execute(throwCommand);

        Assert.Equal(1, move.Destination.X);
        Assert.Equal("hurl", throwCommand.Ability.Value);
        Assert.Null(battle.UnitOf('A').EquippedWeapon);
        Assert.IsType<EndTurnCommand>(Decide(brain, battle));

        battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.Equal(new EquipItemCommand(Id('A'), "scimitar", EquipmentSlot.RightHand), Decide(brain, battle));
    }

    [Fact]
    public void Melee_InThrowRangeWithoutMoving_ThrowsFromWhereItStands()
    {
        // A chasm cuts off melee, but c is 6 cells away: within throw range without moving.
        var battle = AshKinMarauder(["A....~c"], 2);
        var brain = new MeleeBrain();
        Assert.Equal(new EquipItemCommand(Id('A'), "javelin", EquipmentSlot.RightHand), Decide(brain, battle));
        battle.Engine.Execute(Decide(brain, battle));

        var command = Assert.IsType<UseAbilityCommand>(Decide(brain, battle));

        Assert.Equal(new GridPos(6, 0), command.Target);
        Assert.Equal(new GridPos(0, 0), battle.UnitOf('A').Position);
    }

    [Fact]
    public void Melee_NoThrowPossible_ApproachesWithTheScimitar()
    {
        var battle = AshKinMarauder(["A..........................c"]);

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(26, 0)), Decide(new MeleeBrain(), battle)); // beside c: Strides of 6 + Finesse 4 (Rulebook §3.2)
        Assert.Equal("scimitar", battle.UnitOf('A').EquippedWeapon?.Id);
    }

    [Fact]
    public void Ranged_AdjacentEnemy_EquipsDaggerStabs_ThenReequipsBowLater()
    {
        var battle = Started(["Ac.....", "......."], new FixedDiceRoller(20, 1, 15, 3, 1),
            ('A', TestContent.Emberwarden, E), ('c', TestContent.Dummy(hp: 30), P)); // last roll: A's opportunity attack misses
        var brain = new RangedBrain();

        Assert.Equal(new EquipItemCommand(Id('A'), "dagger", EquipmentSlot.RightHand), Decide(brain, battle));
        battle.Engine.Execute(Decide(brain, battle));
        var stab = Assert.IsType<UseAbilityCommand>(Decide(brain, battle));
        Assert.Equal("stab", stab.Ability.Value);
        battle.Engine.Execute(stab);
        battle.EndTurn('A');
        battle.Engine.Execute(new MoveCommand(Id('c'), new GridPos(5, 1)));
        battle.EndTurn('c');

        Assert.Equal(new EquipItemCommand(Id('A'), "recurve_bow", EquipmentSlot.RightHand), Decide(brain, battle));
    }

    [Fact]
    public void Ranged_OutOfArrows_EquipsTheDagger_AndClosesToMelee()
    {
        var noArrows = TestContent.AshKinSkirmisher with { Items = [new(TestContent.RecurveBow), new(TestContent.Dagger)] };
        var battle = Started(["A....c"], new FixedDiceRoller(20, 1), ('A', noArrows, E), ('c', TestContent.Dummy(hp: 30), P));
        var brain = new RangedBrain();

        Assert.Equal(new EquipItemCommand(Id('A'), "dagger", EquipmentSlot.RightHand), Decide(brain, battle));
        battle.Engine.Execute(Decide(brain, battle));

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(4, 0)), Decide(brain, battle));
    }

    [Fact]
    public void Ranged_NeverEquipsFireArrows()
    {
        var battle = Started(["A....c"], new FixedDiceRoller(20, 1, 15, 3, 2),
            ('A', TestContent.Emberwarden, E), ('c', TestContent.Dummy(hp: 30), P));
        var brain = new RangedBrain();

        var shot = Assert.IsType<UseAbilityCommand>(Decide(brain, battle));
        battle.Engine.Execute(shot);
        battle.Engine.Execute(Assert.IsType<UseAbilityCommand>(Decide(brain, battle))); // the second shot: 2 tokens

        Assert.Equal("arrow", battle.UnitOf('A').EquippedAmmunition?.Id);
        Assert.IsType<EndTurnCommand>(Decide(brain, battle));
    }

    [Fact]
    public void Selector_UsesTheStartingWeapon()
    {
        var battle = Create(["AFc"], new FixedDiceRoller(),
            ('A', TestContent.Emberwarden, P), ('F', TestContent.Vanguard, P), ('c', TestContent.Dummy(abilities: TestContent.Bow), E));

        Assert.IsType<RangedBrain>(Assert.IsType<ConsumableBrain>(BrainSelector.For(battle.UnitOf('A'))).Inner);
        Assert.IsType<MeleeBrain>(Assert.IsType<ConsumableBrain>(BrainSelector.For(battle.UnitOf('F'))).Inner);
        Assert.IsType<RangedBrain>(Assert.IsType<ConsumableBrain>(BrainSelector.For(battle.UnitOf('c'))).Inner);
    }
}
