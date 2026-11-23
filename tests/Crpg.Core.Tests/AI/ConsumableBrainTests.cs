using Crpg.Core.AI;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Items;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.AI;

/// <summary>
/// AI use of consumables (spec §3.11, §3.12): an item is used when what the unit is missing is at least the item's
/// highest roll (nothing wasted; the biggest that fits), or at 20% or less of the max (the smallest that covers what is
/// missing, else the biggest); heals first, then mana; again after every use. 'b' is a player
/// dummy that hurts 'g' first; 'g' is the AI unit carrying the items.
/// </summary>
public sealed class ConsumableBrainTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly ConsumableDefinition SmallPotion = Potion("healing_potion_small", "1d4");
    private static readonly ConsumableDefinition MediumPotion = Potion("healing_potion_medium", "2d4");
    private static readonly ConsumableDefinition LargePotion = Potion("healing_potion_large", "3d4");
    private static readonly ConsumableDefinition SmallCrystal =
        new("mana_crystal_small", "Small Mana Crystal", [new RestoreManaEffect(DiceExpression.Parse("1d4"))]);

    private static ConsumableDefinition Potion(string id, string heal) =>
        new(id, id, [new HealEffect(DiceExpression.Parse(heal))]);

    private static ICommand Decide(TestBattle battle, IAiBrain inner) =>
        new ConsumableBrain(inner).ChooseNext(new AiContext(battle.Engine));

    /// <summary>
    /// b strikes g (adjacent) for <paramref name="strikeRoll"/> + 2, then ends its turn: it is g's turn. g is a 20 HP
    /// dummy with Strike carrying <paramref name="items"/>.
    /// </summary>
    private static TestBattle Hurt(int strikeRoll, ItemStack[] items, params int[] rolls)
    {
        var g = TestContent.Dummy(hp: 20, abilities: TestContent.Strike) with { Items = items };
        var battle = Started(["bg"], new FixedDiceRoller([20, 1, 15, strikeRoll, .. rolls]),
            ('b', TestContent.Dummy(hp: 50), P), ('g', g, E));
        Assert.True(battle.Use('b', TestContent.Strike, 'g').IsAccepted);
        battle.EndTurn('b');
        return battle;
    }

    [Fact]
    public void Missing4_UsesTheSmallPotion_NotTheMedium()
    {
        var battle = Hurt(2, [new(SmallPotion), new(MediumPotion)]); // 4 missing: Small (max 4) fits, Medium (8) doesn't

        Assert.Equal(new UseItemCommand(Id('g'), "healing_potion_small"), Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Missing3_UsesNothing_TheWrappedBrainActs()
    {
        var battle = Hurt(1, [new(SmallPotion)]); // 3 missing < 4

        Assert.IsNotType<UseItemCommand>(Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Missing9_PicksTheBiggestThatFits()
    {
        // Critical strike: 2d6 (3 + 4) + 2 = 9 missing → Medium (max 8) fits and beats Small (4).
        var g = TestContent.Dummy(hp: 20, abilities: TestContent.Strike) with
        {
            Items = [new(SmallPotion), new(MediumPotion)],
        };
        var battle = Started(["bg"], new FixedDiceRoller(20, 1, 20, 3, 4),
            ('b', TestContent.Dummy(hp: 50), P), ('g', g, E));
        battle.Use('b', TestContent.Strike, 'g');
        battle.EndTurn('b');

        Assert.Equal(new UseItemCommand(Id('g'), "healing_potion_medium"), Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void AsManyAsQualify_InOneTurn_ThenItActs()
    {
        // 8 missing (6 + 2). Potions heal 4 then 2: 4 → still 4 missing → another → 2 missing, stop. Then it strikes b (miss).
        var battle = Hurt(6, [new(SmallPotion, 3)], 4, 2, 1);

        var events = AiDriver.PlayTurn(battle.Engine, _ => new ConsumableBrain(new MeleeBrain()), () => { });

        Assert.Equal(2, events.OfType<ItemUsed>().Count());
        Assert.Contains(events, e => e is AttackRolled);
        Assert.Equal(new ItemStack(SmallPotion, 1), battle.UnitOf('g').Inventory.FindInBag("healing_potion_small"));
    }

    [Fact]
    public void HealsFirst_ThenRestoresMana()
    {
        // g is the test mage (20 HP, 10 mana) 2 cells from b. b's bow hits for 4; g bolts b twice (4 mana spent).
        var g = TestContent.Mage() with { Items = [new(SmallPotion), new(SmallCrystal)] };
        var battle = Started(["b.g"], new FixedDiceRoller(20, 1, 15, 4, 15, 3, 15, 3, 2, 2),
            ('b', TestContent.Dummy(hp: 50), P), ('g', g, E));
        battle.Use('b', TestContent.Bow, 'g');
        battle.EndTurn('b');
        battle.Use('g', TestContent.FireBolt, 'b');
        battle.EndTurn('g');
        battle.EndTurn('b');
        battle.Use('g', TestContent.FireBolt, 'b');

        var first = Decide(battle, new CasterBrain());
        battle.Engine.Execute(first);
        var second = Decide(battle, new CasterBrain());

        Assert.Equal(new UseItemCommand(Id('g'), "healing_potion_small"), first);
        Assert.Equal(new UseItemCommand(Id('g'), "mana_crystal_small"), second);
    }

    /// <summary>g has <paramref name="hp"/> max HP; b strikes it for <paramref name="strikeRoll"/> + 2 first.</summary>
    private static TestBattle HurtFrom(int hp, int strikeRoll, params ItemStack[] items)
    {
        var g = TestContent.Dummy(hp: hp, abilities: TestContent.Strike) with { Items = items };
        var battle = Started(["bg"], new FixedDiceRoller(20, 1, 15, strikeRoll),
            ('b', TestContent.Dummy(hp: 50), P), ('g', g, E));
        Assert.True(battle.Use('b', TestContent.Strike, 'g').IsAccepted);
        battle.EndTurn('b');
        return battle;
    }

    [Fact]
    public void Emergency_At20Percent_UsesTheSmallestThatCoversWhatIsMissing()
    {
        // 2 of 10 HP (20%), 8 missing: Medium (max 8) covers it and is smaller than Large.
        var battle = HurtFrom(10, 6, new(SmallPotion), new(MediumPotion), new(LargePotion));

        Assert.Equal(new UseItemCommand(Id('g'), "healing_potion_medium"), Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Emergency_UsesAnItemEvenIfSomeIsWasted()
    {
        // 2 of 10 HP, 8 missing, only a Large potion (max 12): the normal rule would wait; the emergency drinks it.
        var battle = HurtFrom(10, 6, new ItemStack(LargePotion));

        Assert.Equal(new UseItemCommand(Id('g'), "healing_potion_large"), Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Emergency_NoneCovers_UsesTheBiggest()
    {
        // Critical strike 2d6 (3 + 4) + 2 = 9: 1 of 10 HP, 9 missing; neither Small (4) nor Medium (8) covers it → Medium.
        var g = TestContent.Dummy(hp: 10, abilities: TestContent.Strike) with
        {
            Items = [new(SmallPotion), new(MediumPotion)],
        };
        var battle = Started(["bg"], new FixedDiceRoller(20, 1, 20, 3, 4),
            ('b', TestContent.Dummy(hp: 50), P), ('g', g, E));
        battle.Use('b', TestContent.Strike, 'g');
        battle.EndTurn('b');

        Assert.Equal(new UseItemCommand(Id('g'), "healing_potion_medium"), Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Above20Percent_ALargePotionThatWouldWaste_IsKept()
    {
        // 3 of 10 HP (30%), 7 missing, only a Large potion (max 12): not an emergency, would waste → keep it.
        var battle = HurtFrom(10, 5, new ItemStack(LargePotion));

        Assert.IsNotType<UseItemCommand>(Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Unhurt_WithFullMana_UsesNothing()
    {
        var g = TestContent.Dummy(hp: 20, abilities: TestContent.Strike) with { Items = [new(SmallPotion)] };
        var battle = Started(["gb"], new FixedDiceRoller(20, 1), ('g', g, E), ('b', TestContent.Dummy(hp: 50), P));

        Assert.IsNotType<UseItemCommand>(Decide(battle, new MeleeBrain()));
    }
}
