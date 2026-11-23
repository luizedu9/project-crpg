using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.AI;

/// <summary>How brains choose between carried weapons (spec §3.11, §3.12). Unit A acts first.</summary>
public sealed class WeaponChoiceTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static ICommand Decide(IAiBrain brain, TestBattle battle) => brain.ChooseNext(new AiContext(battle.Engine));

    private static TestBattle Goblin(string[] rows, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]), ('A', TestContent.Goblin, E), ('c', TestContent.Dummy(hp: 30), P));

    [Fact]
    public void Melee_EnemyReachableThisTurn_KeepsTheScimitar()
    {
        var battle = Goblin(["A.....c"]);

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(5, 0)), Decide(new MeleeBrain(), battle));
    }

    [Fact]
    public void Melee_EnemyOutOfReach_EquipsLanceThrowsIt_ThenRearmsNextTurn()
    {
        // Enemy 9 cells away: not reachable with 6 movement, but in throw range (2–6) after moving 3.
        var battle = Goblin(["A........c"], 15, 3);
        var brain = new MeleeBrain();

        Assert.Equal(new EquipItemCommand(Id('A'), "lance", EquipmentSlot.RightHand), Decide(brain, battle));
        battle.Engine.Execute(Decide(brain, battle));
        var move = Assert.IsType<MoveCommand>(Decide(brain, battle));
        battle.Engine.Execute(move);
        var throwCommand = Assert.IsType<UseAbilityCommand>(Decide(brain, battle));
        battle.Engine.Execute(throwCommand);

        Assert.Equal(3, move.Destination.X);
        Assert.Equal("throw", throwCommand.Ability.Value);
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
        var battle = Goblin(["A....~c"], 2);
        var brain = new MeleeBrain();
        Assert.Equal(new EquipItemCommand(Id('A'), "lance", EquipmentSlot.RightHand), Decide(brain, battle));
        battle.Engine.Execute(Decide(brain, battle));

        var command = Assert.IsType<UseAbilityCommand>(Decide(brain, battle));

        Assert.Equal(new GridPos(6, 0), command.Target);
        Assert.Equal(new GridPos(0, 0), battle.UnitOf('A').Position);
    }

    [Fact]
    public void Melee_NoThrowPossible_ApproachesWithTheScimitar()
    {
        var battle = Goblin(["A..................c"]);

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(6, 0)), Decide(new MeleeBrain(), battle));
        Assert.Equal("scimitar", battle.UnitOf('A').EquippedWeapon?.Id);
    }

    [Fact]
    public void Ranged_AdjacentEnemy_EquipsDaggerStabs_ThenReequipsBowLater()
    {
        var battle = Started(["Ac.....", "......."], new FixedDiceRoller(20, 1, 15, 3, 1),
            ('A', TestContent.Archer, E), ('c', TestContent.Dummy(hp: 30), P)); // last roll: A's opportunity attack misses
        var brain = new RangedBrain();

        Assert.Equal(new EquipItemCommand(Id('A'), "dagger", EquipmentSlot.RightHand), Decide(brain, battle));
        battle.Engine.Execute(Decide(brain, battle));
        var stab = Assert.IsType<UseAbilityCommand>(Decide(brain, battle));
        Assert.Equal("stab", stab.Ability.Value);
        battle.Engine.Execute(stab);
        battle.EndTurn('A');
        battle.Engine.Execute(new MoveCommand(Id('c'), new GridPos(5, 1)));
        battle.EndTurn('c');

        Assert.Equal(new EquipItemCommand(Id('A'), "shortbow", EquipmentSlot.RightHand), Decide(brain, battle));
    }

    [Fact]
    public void Ranged_OutOfArrows_EquipsTheDagger_AndClosesToMelee()
    {
        var noArrows = TestContent.GoblinArcher with { Items = [new(TestContent.Shortbow), new(TestContent.Dagger)] };
        var battle = Started(["A....c"], new FixedDiceRoller(20, 1), ('A', noArrows, E), ('c', TestContent.Dummy(hp: 30), P));
        var brain = new RangedBrain();

        Assert.Equal(new EquipItemCommand(Id('A'), "dagger", EquipmentSlot.RightHand), Decide(brain, battle));
        battle.Engine.Execute(Decide(brain, battle));

        Assert.Equal(new MoveCommand(Id('A'), new GridPos(4, 0)), Decide(brain, battle));
    }

    [Fact]
    public void Ranged_NeverEquipsFireArrows()
    {
        var battle = Started(["A....c"], new FixedDiceRoller(20, 1, 15, 3),
            ('A', TestContent.Archer, E), ('c', TestContent.Dummy(hp: 30), P));
        var brain = new RangedBrain();

        var shot = Assert.IsType<UseAbilityCommand>(Decide(brain, battle));
        battle.Engine.Execute(shot);

        Assert.Equal("arrow", battle.UnitOf('A').EquippedAmmunition?.Id);
        Assert.IsType<EndTurnCommand>(Decide(brain, battle));
    }

    [Fact]
    public void Selector_UsesTheStartingWeapon()
    {
        var battle = Create(["AFc"], new FixedDiceRoller(),
            ('A', TestContent.Archer, P), ('F', TestContent.Fighter, P), ('c', TestContent.Dummy(abilities: TestContent.Bow), E));

        Assert.IsType<RangedBrain>(Assert.IsType<ConsumableBrain>(BrainSelector.For(battle.UnitOf('A'))).Inner);
        Assert.IsType<MeleeBrain>(Assert.IsType<ConsumableBrain>(BrainSelector.For(battle.UnitOf('F'))).Inner);
        Assert.IsType<RangedBrain>(Assert.IsType<ConsumableBrain>(BrainSelector.For(battle.UnitOf('c'))).Inner);
    }
}
