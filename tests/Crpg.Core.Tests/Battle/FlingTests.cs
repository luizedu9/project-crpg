using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Fling (MAGIC_SPEC §7.4): a kinetic missile that spends one shot from the Ammunition slot. Caster 'A' is the test mage
/// (Might 2, Finesse 0, 10 mana) knowing only Fling; it walks 2 cells first to earn the 2 kinetic. 'c' is a 30 HP dummy
/// (AC 12) 4 cells away after that walk.
/// </summary>
public sealed class FlingTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private static readonly GridPos Walked = new(2, 0);

    private static ItemStack[] Pouch => [new(TestContent.Scraps, 10), new(TestContent.IronBall, 3)];

    /// <summary>Scraps loaded, Iron Balls in the bag; the caster acts first and has walked 2 cells (2 kinetic).</summary>
    private static TestBattle Ready(params int[] rolls) => ReadyWith(Pouch, rolls);

    private static TestBattle ReadyWith(ItemStack[] items, params int[] rolls)
    {
        var battle = Started(["A.....c"], new FixedDiceRoller([20, 1, .. rolls]),
            ('A', TestContent.Flinger(items), P), ('c', TestContent.Dummy(hp: 30), E));
        Assert.True(battle.Move('A', Walked).IsAccepted);
        Assert.Equal(2, battle.UnitOf('A').Kinetic.Value);
        return battle;
    }

    private static void LoadIronBall(TestBattle battle) =>
        Assert.True(battle.Engine.Execute(new EquipItemCommand(Id('A'), "iron_ball", null)).IsAccepted);

    [Fact]
    public void Hit_SpendsAShotKineticAndMana_AndDeals1d6PlusMight()
    {
        var battle = Ready(15, 3);

        var result = battle.Use('A', TestContent.Fling, 'c');

        Assert.True(result.IsAccepted);
        Assert.Contains(new ItemConsumed(Id('A'), "scraps", EquipmentSlot.Ammunition, 9), result.Events);
        Assert.Equal(30 - 5, battle.UnitOf('c').Hp); // 1d6 = 3 + Might 2
        Assert.Equal(0, battle.UnitOf('A').Kinetic.Value);
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
        Assert.Equal(0, battle.UnitOf('A').Thermal.Value); // no consequence
    }

    [Fact]
    public void Miss_StillSpendsTheShotAndTheCost()
    {
        var battle = Ready(2);

        battle.Use('A', TestContent.Fling, 'c');

        Assert.Equal(30, battle.UnitOf('c').Hp);
        Assert.Equal(9, battle.UnitOf('A').EquippedAmmunition?.Quantity);
        Assert.Equal(0, battle.UnitOf('A').Kinetic.Value);
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void IronBall_AddsD4ToTheDamageRoll()
    {
        var battle = Ready(15, 3, 4);
        LoadIronBall(battle);

        var result = battle.Use('A', TestContent.Fling, 'c');

        Assert.Equal(9, Assert.Single(result.Events.OfType<DamageDealt>()).Amount); // 3 + 4 + Might 2
        Assert.Equal(2, battle.UnitOf('A').EquippedAmmunition?.Quantity);
    }

    [Fact]
    public void IronBall_Critical_DoublesBothDice_MightOnce()
    {
        var dice = new FixedDiceRoller(20, 1, 20, 3, 4, 2, 1);
        var battle = Started(["A.....c"], dice,
            ('A', TestContent.Flinger(Pouch), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Move('A', Walked);
        LoadIronBall(battle);

        battle.Use('A', TestContent.Fling, 'c');

        Assert.Equal(30 - 12, battle.UnitOf('c').Hp); // 2d6 (3 + 4) + 2d4 (2 + 1) + 2
        Assert.Equal(0, dice.Remaining);
    }

    [Fact]
    public void WithoutAmmunition_IsRejected_AndPaysNothing()
    {
        var battle = ReadyWith([], 15, 3);

        var result = battle.Use('A', TestContent.Fling, 'c');

        Assert.Equal(ValidationReason.NoAmmunition, result.Reason);
        Assert.Equal(2, battle.UnitOf('A').Kinetic.Value);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void ArrowsDoNotFitFling()
    {
        var battle = ReadyWith([new(TestContent.Arrow, 5)], 15, 3);

        Assert.Equal(ValidationReason.NoAmmunition, battle.Use('A', TestContent.Fling, 'c').Reason);
    }

    [Fact]
    public void WithoutKinetic_IsRejected_AndKeepsTheShot()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3),
            ('A', TestContent.Flinger(Pouch), P), ('c', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('A', TestContent.Fling, 'c');

        Assert.Equal(ValidationReason.NotEnoughResources, result.Reason);
        Assert.Equal(10, battle.UnitOf('A').EquippedAmmunition?.Quantity);
    }

    [Fact]
    public void Adjacent_IsOutOfRange()
    {
        var battle = Started(["..Ac"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Flinger(Pouch), P), ('c', TestContent.Dummy(hp: 30), E));

        Assert.Equal(ValidationReason.OutOfRange, battle.Use('A', TestContent.Fling, 'c').Reason);
    }

    [Fact]
    public void Preview_IncludesTheLoadedShotsBonus()
    {
        var battle = Ready();
        var target = new GridPos(6, 0);

        var scraps = battle.Engine.PreviewAbility(Id('A'), TestContent.Fling.Id, target);
        LoadIronBall(battle);
        var iron = battle.Engine.PreviewAbility(Id('A'), TestContent.Fling.Id, target);

        Assert.Equal((3, 8), (scraps.MinDamage, scraps.MaxDamage)); // 1d6 + 2
        Assert.Equal((4, 12), (iron.MinDamage, iron.MaxDamage)); // 1d6 + 1d4 + 2
    }

    [Fact]
    public void CasterBrain_FlingsWithShotAndKinetic()
    {
        var battle = Ready();

        var command = new CasterBrain().ChooseNext(new AiContext(battle.Engine));

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.Fling.Id, new GridPos(6, 0)), command);
    }
}
