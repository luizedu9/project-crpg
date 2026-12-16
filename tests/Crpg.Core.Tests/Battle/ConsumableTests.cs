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
/// Consumables (Rulebook §8): Mana Shards and Vitality Salves used from the bag, their dice capped at the maximum.
/// 'A' is the test mage (20 HP, 10 mana) carrying them; it acts first. 'c' is a 30 HP dummy (innate Strike 1d6+2).
/// </summary>
public sealed class ConsumableTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly ConsumableDefinition MinorShard = Shard("mana_shard_minor", "1d4", new ItemUseCost(Tokens: 1));
    private static readonly ConsumableDefinition MajorShard = Shard("mana_shard_major", "3d4");
    private static readonly ConsumableDefinition StandardSalve = Salve("vitality_salve_standard", "2d4");
    private static readonly ConsumableDefinition MajorSalve = Salve("vitality_salve_major", "3d4");

    private static ConsumableDefinition Shard(string id, string mana, ItemUseCost? cost = null) =>
        new(id, id, [new RestoreManaEffect(DiceExpression.Parse(mana))]) { Cost = cost ?? ItemUseCost.Free };

    private static ConsumableDefinition Salve(string id, string heal) =>
        new(id, id, [new HealEffect(DiceExpression.Parse(heal))]);

    /// <summary>The dummy 4 cells away; the rolls after initiative go to the lab bolt (15 hits, 3 damage) and then the items.</summary>
    private static TestBattle Battle(ItemStack[] items, params int[] itemRolls) =>
        Started(["A...c"], new FixedDiceRoller([20, 1, 15, 3, .. itemRolls]),
            ('A', TestContent.Arcwright() with { Items = items }, P), ('c', TestContent.Dummy(hp: 30), E));

    /// <summary>The dummy next to the mage; it strikes the mage for 6 (d20 15, 1d6 = 4 + 2) before the mage's second turn.</summary>
    private static TestBattle Wounded(ItemStack[] items, params int[] itemRolls)
    {
        var battle = Started(["Ac"], new FixedDiceRoller([20, 1, 15, 4, .. itemRolls]),
            ('A', TestContent.Arcwright() with { Items = items }, P), ('c', TestContent.Dummy(hp: 30), E));
        battle.EndTurn('A');
        Assert.True(battle.Use('c', TestContent.Strike, 'A').IsAccepted);
        battle.EndTurn('c');
        Assert.Equal(14, battle.UnitOf('A').Hp);
        return battle;
    }

    /// <summary>Casts the lab bolt (2 tokens, 2 mana) so the mage is at 8 / 10 mana with one token left.</summary>
    private static void SpendTwoMana(TestBattle battle)
    {
        Assert.True(battle.Use('A', TestContent.LabBolt, 'c').IsAccepted);
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    private static CommandResult UseItem(TestBattle battle, string itemId) =>
        battle.Engine.Execute(new UseItemCommand(Id('A'), itemId));

    // ---- Mana Shards

    [Fact]
    public void Shard_RollsItsDice_RestoresMana_SpendsOne_AndCostsAToken()
    {
        var battle = Battle([new ItemStack(MinorShard, 2)], 1);
        SpendTwoMana(battle);
        var before = battle.UnitOf('A').Resources;

        var result = UseItem(battle, "mana_shard_minor");

        Assert.True(result.IsAccepted);
        Assert.Equal(
            new IBattleEvent[]
            {
                new ItemUsed(Id('A'), "mana_shard_minor", 1),
                new ResourceChanged(Id('A'), PoolKind.Mana, 8, 9, ResourceChangeCause.Item),
            },
            result.Events.Where(e => e is not DiceRolled));
        Assert.Equal("DiceRolled A ManaRestore [d4 1] +0 = 1", EventText.Describe(result.Events[1]));
        Assert.Equal(new ItemStack(MinorShard, 1), Assert.Single(battle.UnitOf('A').Inventory.Bag));
        Assert.Equal(before.FreeTokens - 1, battle.UnitOf('A').Resources.FreeTokens); // ◆ in combat (Rulebook §5.2)
    }

    [Fact]
    public void Shard_NeverGoesAboveMaxMana_AndTheLastOneLeavesTheBag()
    {
        var battle = Battle([new ItemStack(MajorShard)], 4, 4, 4);
        SpendTwoMana(battle);

        var result = UseItem(battle, "mana_shard_major");

        Assert.Contains(new ItemUsed(Id('A'), "mana_shard_major", 0), result.Events);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
        Assert.Empty(battle.UnitOf('A').Inventory.Bag);
        Assert.Equal(ValidationReason.ItemNotCarried, UseItem(battle, "mana_shard_major").Reason);
    }

    [Fact]
    public void Shard_AtFullMana_IsRejected_AndKept()
    {
        var battle = Battle([new ItemStack(MinorShard)]);

        Assert.Equal(ValidationReason.NoEffect, UseItem(battle, "mana_shard_minor").Reason);
        Assert.Equal(new ItemStack(MinorShard), Assert.Single(battle.UnitOf('A').Inventory.Bag));
    }

    // ---- Vitality Salves

    [Fact]
    public void Salve_RollsItsDice_AndHeals()
    {
        var battle = Wounded([new ItemStack(StandardSalve)], 1, 2);

        var result = UseItem(battle, "vitality_salve_standard");

        Assert.Equal(
            new IBattleEvent[]
            {
                new ItemUsed(Id('A'), "vitality_salve_standard", 0),
                new UnitHealed(Id('A'), 5, 19), // 1d4 + 1d4 + Might 2 (Rulebook §8.4)
            },
            result.Events.Where(e => e is not DiceRolled));
        Assert.Equal("DiceRolled A Healing [d4 1, d4 2] +2 = 5", EventText.Describe(result.Events[1]));
        Assert.Equal(19, battle.UnitOf('A').Hp);
    }

    [Fact]
    public void Salve_NeverHealsAboveMaxHp_AndTheEventSaysWhatWasHealed()
    {
        var battle = Wounded([new ItemStack(MajorSalve)], 4, 4, 4);

        var result = UseItem(battle, "vitality_salve_major");

        Assert.Contains(new UnitHealed(Id('A'), 6, 20), result.Events);
        Assert.Equal(20, battle.UnitOf('A').Hp);
    }

    [Fact]
    public void Salve_AtFullHp_IsRejected_AndKept()
    {
        var battle = Battle([new ItemStack(StandardSalve)]);

        Assert.Equal(ValidationReason.NoEffect, UseItem(battle, "vitality_salve_standard").Reason);
        Assert.Single(battle.UnitOf('A').Inventory.Bag);
    }

    // ---- Generic rules

    [Fact]
    public void ACostlyConsumable_PaysItsCost_OrIsRejected()
    {
        var needsTwo = Shard("needs_two", "1d4", new ItemUseCost(Tokens: 2));
        var needsOne = Shard("needs_one", "1d4", new ItemUseCost(Tokens: 1));
        var battle = Battle([new ItemStack(needsTwo), new ItemStack(needsOne)], 2);
        SpendTwoMana(battle); // the lab bolt: 2 of the 3 tokens

        Assert.Equal(ValidationReason.NoTokensLeft, UseItem(battle, "needs_two").Reason);
        Assert.True(UseItem(battle, "needs_one").IsAccepted);
        Assert.Equal(new TurnResources(0, 0, 0) { TurnTokens = 3 }, battle.UnitOf('A').Resources with { SpellsCast = null });
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void UsingAnItemThatIsNotAConsumable_IsRejected()
    {
        var battle = Battle([new ItemStack(TestContent.Longsword), new ItemStack(TestContent.Javelin)]);

        Assert.Equal(ValidationReason.AlreadyEquipped, UseItem(battle, "longsword").Reason);
        Assert.Equal(ValidationReason.NotUsable, UseItem(battle, "javelin").Reason);
    }

    [Fact]
    public void Setup_RejectsAConsumableWithoutEffectsOrWithANegativeCost()
    {
        var empty = new ConsumableDefinition("empty", "Empty", []);
        var negative = Shard("negative", "1d4", new ItemUseCost(Tokens: -1));

        Assert.Throws<ArgumentException>(() => Battle([new ItemStack(empty)]));
        Assert.Throws<ArgumentException>(() => Battle([new ItemStack(negative)]));
    }
}
