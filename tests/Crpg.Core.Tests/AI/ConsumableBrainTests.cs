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
/// AI use of consumables (PROJECT_SPEC §4.8, Rulebook §8): an item is used when what the unit is missing is at least the item's
/// highest roll (nothing wasted; the biggest that fits), or at 20% or less of the max (the smallest that covers what is
/// missing, else the biggest); heals first, then mana; again after every use. 'b' is a player
/// dummy that hurts 'g' first; 'g' is the AI unit carrying the items.
/// </summary>
public sealed class ConsumableBrainTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly ConsumableDefinition MinorSalve = Salve("vitality_salve_minor", "1d4");
    private static readonly ConsumableDefinition StandardSalve = Salve("vitality_salve_standard", "2d4");
    private static readonly ConsumableDefinition MajorSalve = Salve("vitality_salve_major", "3d4");
    private static readonly ConsumableDefinition MinorShard =
        new("mana_shard_minor", "Minor Mana Shard", [new RestoreManaEffect(DiceExpression.Parse("1d4"))])
        {
            Cost = new ItemUseCost(Tokens: 1),
        };

    private static ConsumableDefinition Salve(string id, string heal) =>
        new(id, id, [new HealEffect(DiceExpression.Parse(heal))]) { Cost = new ItemUseCost(Tokens: 1) };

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
    public void Missing4_UsesTheMinorSalve_NotTheMedium()
    {
        var battle = Hurt(2, [new(MinorSalve), new(StandardSalve)]); // 4 missing: Small (max 4) fits, Medium (8) doesn't

        Assert.Equal(new UseItemCommand(Id('g'), "vitality_salve_minor"), Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Missing3_UsesNothing_TheWrappedBrainActs()
    {
        var battle = Hurt(1, [new(MinorSalve)]); // 3 missing < 4

        Assert.IsNotType<UseItemCommand>(Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Missing9_PicksTheBiggestThatFits()
    {
        // Critical strike: 2d6 (3 + 4) + 2 = 9 missing → Medium (max 8) fits and beats Small (4).
        var g = TestContent.Dummy(hp: 20, abilities: TestContent.Strike) with
        {
            Items = [new(MinorSalve), new(StandardSalve)],
        };
        var battle = Started(["bg"], new FixedDiceRoller(20, 1, 20, 3, 4),
            ('b', TestContent.Dummy(hp: 50), P), ('g', g, E));
        battle.Use('b', TestContent.Strike, 'g');
        battle.EndTurn('b');

        Assert.Equal(new UseItemCommand(Id('g'), "vitality_salve_standard"), Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void AsManyAsQualify_InOneTurn_EvenIfNoTokenIsLeftToStrike()
    {
        // 8 missing (6 + 2). Salves heal 4 then 2 (a token each): 4 → still 4 missing → another → 2 missing, stop.
        // Its last token can't pay a strike (◆ ◆).
        var battle = Hurt(6, [new(MinorSalve, 3)], 4, 2);

        var events = AiDriver.PlayTurn(battle.Engine, _ => new ConsumableBrain(new MeleeBrain()), () => { });

        Assert.Equal(2, events.OfType<ItemUsed>().Count());
        Assert.DoesNotContain(events, e => e is AttackRolled);
        Assert.Equal(new ItemStack(MinorSalve, 1), battle.UnitOf('g').Inventory.FindInBag("vitality_salve_minor"));
    }

    [Fact]
    public void HealsFirst_ThenRestoresMana()
    {
        // g is the test mage (20 HP, 10 mana) 2 cells from b. b's bow hits for 4; g bolts b twice (4 mana spent).
        // free copies: the order is under test, not the tokens (two bolts already took 4 of them over two turns)
        var g = TestContent.Arcwright() with
        {
            Items = [new(MinorSalve with { Cost = ItemUseCost.Free }), new(MinorShard with { Cost = ItemUseCost.Free })],
        };
        var battle = Started(["b.g"], new FixedDiceRoller(20, 1, 15, 4, 15, 3, 15, 3, 2, 2),
            ('b', TestContent.Dummy(hp: 50), P), ('g', g, E));
        battle.Use('b', TestContent.Bow, 'g');
        battle.EndTurn('b');
        battle.Use('g', TestContent.LabBolt, 'b');
        battle.EndTurn('g');
        battle.EndTurn('b');
        battle.Use('g', TestContent.LabBolt, 'b');

        var first = Decide(battle, new CasterBrain());
        battle.Engine.Execute(first);
        var second = Decide(battle, new CasterBrain());

        Assert.Equal(new UseItemCommand(Id('g'), "vitality_salve_minor"), first);
        Assert.Equal(new UseItemCommand(Id('g'), "mana_shard_minor"), second);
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
        var battle = HurtFrom(10, 6, new(MinorSalve), new(StandardSalve), new(MajorSalve));

        Assert.Equal(new UseItemCommand(Id('g'), "vitality_salve_standard"), Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Emergency_UsesAnItemEvenIfSomeIsWasted()
    {
        // 2 of 10 HP, 8 missing, only a Large salve (max 12): the normal rule would wait; the emergency drinks it.
        var battle = HurtFrom(10, 6, new ItemStack(MajorSalve));

        Assert.Equal(new UseItemCommand(Id('g'), "vitality_salve_major"), Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Emergency_NoneCovers_UsesTheBiggest()
    {
        // Critical strike 2d6 (3 + 4) + 2 = 9: 1 of 10 HP, 9 missing; neither Small (4) nor Medium (8) covers it → Medium.
        var g = TestContent.Dummy(hp: 10, abilities: TestContent.Strike) with
        {
            Items = [new(MinorSalve), new(StandardSalve)],
        };
        var battle = Started(["bg"], new FixedDiceRoller(20, 1, 20, 3, 4),
            ('b', TestContent.Dummy(hp: 50), P), ('g', g, E));
        battle.Use('b', TestContent.Strike, 'g');
        battle.EndTurn('b');

        Assert.Equal(new UseItemCommand(Id('g'), "vitality_salve_standard"), Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Above20Percent_AMajorSalveThatWouldWaste_IsKept()
    {
        // 3 of 10 HP (30%), 7 missing, only a Large salve (max 12): not an emergency, would waste → keep it.
        var battle = HurtFrom(10, 5, new ItemStack(MajorSalve));

        Assert.IsNotType<UseItemCommand>(Decide(battle, new MeleeBrain()));
    }

    [Fact]
    public void Unhurt_WithFullMana_UsesNothing()
    {
        var g = TestContent.Dummy(hp: 20, abilities: TestContent.Strike) with { Items = [new(MinorSalve)] };
        var battle = Started(["gb"], new FixedDiceRoller(20, 1), ('g', g, E), ('b', TestContent.Dummy(hp: 50), P));

        Assert.IsNotType<UseItemCommand>(Decide(battle, new MeleeBrain()));
    }
}
