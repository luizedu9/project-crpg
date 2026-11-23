using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Consumables (spec §3.12): Mana Crystals and Healing Potions used from the bag, their dice capped at the maximum.
/// 'A' is the test mage (20 HP, 10 mana) carrying them; it acts first. 'c' is a 30 HP dummy (innate Strike 1d6+2).
/// </summary>
public sealed class ConsumableTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly ConsumableDefinition SmallCrystal = Crystal("mana_crystal_small", "1d4");
    private static readonly ConsumableDefinition LargeCrystal = Crystal("mana_crystal_large", "3d4");
    private static readonly ConsumableDefinition MediumPotion = Potion("healing_potion_medium", "2d4");
    private static readonly ConsumableDefinition LargePotion = Potion("healing_potion_large", "3d4");

    private static ConsumableDefinition Crystal(string id, string mana, ItemUseCost? cost = null) =>
        new(id, id, [new RestoreManaEffect(DiceExpression.Parse(mana))]) { Cost = cost ?? ItemUseCost.Free };

    private static ConsumableDefinition Potion(string id, string heal) =>
        new(id, id, [new HealEffect(DiceExpression.Parse(heal))]);

    /// <summary>The dummy 4 cells away; the rolls after initiative go to Fire Bolt (15 hits, 3 damage) and then the items.</summary>
    private static TestBattle Battle(ItemStack[] items, params int[] itemRolls) =>
        Started(["A...c"], new FixedDiceRoller([20, 1, 15, 3, .. itemRolls]),
            ('A', TestContent.Mage() with { Items = items }, P), ('c', TestContent.Dummy(hp: 30), E));

    /// <summary>The dummy next to the mage; it strikes the mage for 6 (d20 15, 1d6 = 4 + 2) before the mage's second turn.</summary>
    private static TestBattle Wounded(ItemStack[] items, params int[] itemRolls)
    {
        var battle = Started(["Ac"], new FixedDiceRoller([20, 1, 15, 4, .. itemRolls]),
            ('A', TestContent.Mage() with { Items = items }, P), ('c', TestContent.Dummy(hp: 30), E));
        battle.EndTurn('A');
        Assert.True(battle.Use('c', TestContent.Strike, 'A').IsAccepted);
        battle.EndTurn('c');
        Assert.Equal(14, battle.UnitOf('A').Hp);
        return battle;
    }

    /// <summary>Casts Fire Bolt (2 mana, the Action) so the mage is at 8 / 10 mana.</summary>
    private static void SpendTwoMana(TestBattle battle)
    {
        Assert.True(battle.Use('A', TestContent.FireBolt, 'c').IsAccepted);
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    private static CommandResult UseItem(TestBattle battle, string itemId) =>
        battle.Engine.Execute(new UseItemCommand(Id('A'), itemId));

    // ---- Mana Crystals

    [Fact]
    public void Crystal_RollsItsDice_RestoresMana_SpendsOne_AndIsFree()
    {
        var battle = Battle([new ItemStack(SmallCrystal, 2)], 1);
        SpendTwoMana(battle);
        var before = battle.UnitOf('A').Resources;

        var result = UseItem(battle, "mana_crystal_small");

        Assert.True(result.IsAccepted);
        Assert.Equal(
            new IBattleEvent[]
            {
                new ItemUsed(Id('A'), "mana_crystal_small", 1),
                new ResourceChanged(Id('A'), PoolKind.Mana, 8, 9, ResourceChangeCause.Item),
            },
            result.Events.Where(e => e is not DiceRolled));
        Assert.Equal("DiceRolled A ManaRestore [d4 1] +0 = 1", EventText.Describe(result.Events[1]));
        Assert.Equal(new ItemStack(SmallCrystal, 1), Assert.Single(battle.UnitOf('A').Inventory.Bag));
        Assert.Equal(before, battle.UnitOf('A').Resources);
    }

    [Fact]
    public void Crystal_NeverGoesAboveMaxMana_AndTheLastOneLeavesTheBag()
    {
        var battle = Battle([new ItemStack(LargeCrystal)], 4, 4, 4);
        SpendTwoMana(battle);

        var result = UseItem(battle, "mana_crystal_large");

        Assert.Contains(new ItemUsed(Id('A'), "mana_crystal_large", 0), result.Events);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
        Assert.Empty(battle.UnitOf('A').Inventory.Bag);
        Assert.Equal(ValidationReason.ItemNotCarried, UseItem(battle, "mana_crystal_large").Reason);
    }

    [Fact]
    public void Crystal_AtFullMana_IsRejected_AndKept()
    {
        var battle = Battle([new ItemStack(SmallCrystal)]);

        Assert.Equal(ValidationReason.NoEffect, UseItem(battle, "mana_crystal_small").Reason);
        Assert.Equal(new ItemStack(SmallCrystal), Assert.Single(battle.UnitOf('A').Inventory.Bag));
    }

    // ---- Healing Potions

    [Fact]
    public void Potion_RollsItsDice_AndHeals()
    {
        var battle = Wounded([new ItemStack(MediumPotion)], 1, 2);

        var result = UseItem(battle, "healing_potion_medium");

        Assert.Equal(
            new IBattleEvent[]
            {
                new ItemUsed(Id('A'), "healing_potion_medium", 0),
                new UnitHealed(Id('A'), 3, 17),
            },
            result.Events.Where(e => e is not DiceRolled));
        Assert.Equal("DiceRolled A Healing [d4 1, d4 2] +0 = 3", EventText.Describe(result.Events[1]));
        Assert.Equal(17, battle.UnitOf('A').Hp);
    }

    [Fact]
    public void Potion_NeverHealsAboveMaxHp_AndTheEventSaysWhatWasHealed()
    {
        var battle = Wounded([new ItemStack(LargePotion)], 4, 4, 4);

        var result = UseItem(battle, "healing_potion_large");

        Assert.Contains(new UnitHealed(Id('A'), 6, 20), result.Events);
        Assert.Equal(20, battle.UnitOf('A').Hp);
    }

    [Fact]
    public void Potion_AtFullHp_IsRejected_AndKept()
    {
        var battle = Battle([new ItemStack(MediumPotion)]);

        Assert.Equal(ValidationReason.NoEffect, UseItem(battle, "healing_potion_medium").Reason);
        Assert.Single(battle.UnitOf('A').Inventory.Bag);
    }

    // ---- Generic rules

    [Fact]
    public void ACostlyConsumable_PaysItsCost_OrIsRejected()
    {
        var needsAction = Crystal("needs_action", "1d4", new ItemUseCost(Actions: 1));
        var needsMove = Crystal("needs_move", "1d4", new ItemUseCost(MovePoints: 2));
        var battle = Battle([new ItemStack(needsAction), new ItemStack(needsMove)], 2);
        SpendTwoMana(battle); // uses the Action

        Assert.Equal(ValidationReason.NoActionLeft, UseItem(battle, "needs_action").Reason);
        Assert.True(UseItem(battle, "needs_move").IsAccepted);
        Assert.Equal(new TurnResources(6 - 2, 0, 0, 1), battle.UnitOf('A').Resources);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void UsingAnItemThatIsNotAConsumable_IsRejected()
    {
        var battle = Battle([new ItemStack(TestContent.Longsword), new ItemStack(TestContent.Lance)]);

        Assert.Equal(ValidationReason.AlreadyEquipped, UseItem(battle, "longsword").Reason);
        Assert.Equal(ValidationReason.NotUsable, UseItem(battle, "lance").Reason);
    }

    [Fact]
    public void Setup_RejectsAConsumableWithoutEffectsOrWithANegativeCost()
    {
        var empty = new ConsumableDefinition("empty", "Empty", []);
        var negative = Crystal("negative", "1d4", new ItemUseCost(Actions: -1));

        Assert.Throws<ArgumentException>(() => Battle([new ItemStack(empty)]));
        Assert.Throws<ArgumentException>(() => Battle([new ItemStack(negative)]));
    }
}
