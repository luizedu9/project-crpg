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
/// Consumables (spec §3.12): Mana Crystals used from the bag. 'A' is the test mage (10 mana) carrying crystals; it acts
/// first. 'c' is a 30 HP dummy 4 cells away, used as a Fire Bolt target to spend 2 mana.
/// </summary>
public sealed class ConsumableTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly ConsumableDefinition Small = Crystal("mana_crystal_small", 2);
    private static readonly ConsumableDefinition Large = Crystal("mana_crystal_large", 6);

    private static ConsumableDefinition Crystal(string id, int mana, ItemUseCost? cost = null) =>
        new(id, id, [new RestoreManaEffect(mana)]) { Cost = cost ?? ItemUseCost.Free };

    private static TestBattle Battle(params ItemStack[] items) =>
        Started(["A...c"], new FixedDiceRoller([20, 1, 15, 3]),
            ('A', TestContent.Mage() with { Items = items }, P), ('c', TestContent.Dummy(hp: 30), E));

    /// <summary>Casts Fire Bolt (2 mana, the Action) so the mage is at 8 / 10 mana.</summary>
    private static void SpendTwoMana(TestBattle battle)
    {
        Assert.True(battle.Use('A', TestContent.FireBolt, 'c').IsAccepted);
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    private static CommandResult UseItem(TestBattle battle, string itemId) =>
        battle.Engine.Execute(new UseItemCommand(Id('A'), itemId));

    [Fact]
    public void Crystal_RestoresMana_SpendsOne_AndIsFree()
    {
        var battle = Battle(new ItemStack(Small, 2));
        SpendTwoMana(battle);
        var before = battle.UnitOf('A').Resources;

        var result = UseItem(battle, "mana_crystal_small");

        Assert.True(result.IsAccepted);
        Assert.Equal(
            new IBattleEvent[]
            {
                new ItemUsed(Id('A'), "mana_crystal_small", 1),
                new ResourceChanged(Id('A'), PoolKind.Mana, 8, 10, ResourceChangeCause.Item),
            },
            result.Events);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
        Assert.Equal(new ItemStack(Small, 1), Assert.Single(battle.UnitOf('A').Inventory.Bag));
        Assert.Equal(before, battle.UnitOf('A').Resources);
    }

    [Fact]
    public void Crystal_NeverGoesAboveMaxMana_AndTheLastOneLeavesTheBag()
    {
        var battle = Battle(new ItemStack(Large));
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
        var battle = Battle(new ItemStack(Small));

        Assert.Equal(ValidationReason.NoEffect, UseItem(battle, "mana_crystal_small").Reason);
        Assert.Equal(new ItemStack(Small), Assert.Single(battle.UnitOf('A').Inventory.Bag));
    }

    [Fact]
    public void ACostlyConsumable_PaysItsCost_OrIsRejected()
    {
        var needsAction = Crystal("needs_action", 2, new ItemUseCost(Actions: 1));
        var needsMove = Crystal("needs_move", 2, new ItemUseCost(MovePoints: 2));
        var battle = Battle(new ItemStack(needsAction), new ItemStack(needsMove));
        SpendTwoMana(battle); // uses the Action

        Assert.Equal(ValidationReason.NoActionLeft, UseItem(battle, "needs_action").Reason);
        Assert.True(UseItem(battle, "needs_move").IsAccepted);
        Assert.Equal(new TurnResources(6 - 2, 0, 0), battle.UnitOf('A').Resources);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void UsingAnItemThatIsNotAConsumable_IsRejected()
    {
        var battle = Battle(new ItemStack(TestContent.Longsword), new ItemStack(TestContent.Lance));

        Assert.Equal(ValidationReason.AlreadyEquipped, UseItem(battle, "longsword").Reason);
        Assert.Equal(ValidationReason.NotUsable, UseItem(battle, "lance").Reason);
    }

    [Fact]
    public void Setup_RejectsAConsumableWithoutEffectsOrWithANegativeCost()
    {
        var empty = new ConsumableDefinition("empty", "Empty", []);
        var negative = Crystal("negative", 2, new ItemUseCost(Actions: -1));

        Assert.Throws<ArgumentException>(() => Battle(new ItemStack(empty)));
        Assert.Throws<ArgumentException>(() => Battle(new ItemStack(negative)));
    }
}
