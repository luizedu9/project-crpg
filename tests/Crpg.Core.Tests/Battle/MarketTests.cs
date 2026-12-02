using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Gold, vendors, trading between heroes and neutral characters (Rulebook §8.1, §8.7, §18).</summary>
public sealed class MarketTests
{
    private const Faction P = Faction.Player;
    private const Faction N = Faction.Neutral;

    private static readonly ConsumableDefinition MinorSalve =
        new("vitality_salve_minor", "Minor Vitality Salve", [new HealEffect(DiceExpression.Parse("1d4"))]);

    private static readonly ConsumableDefinition MajorShard =
        new("mana_shard_major", "Major Mana Shard", [new RestoreManaEffect(DiceExpression.Parse("3d4"))]);

    private static readonly UnitDefinition Trader = TestContent.Dummy() with
    {
        Id = "market_trader",
        Name = "Trader",
        Shop = [new ShopOffer(MinorSalve, 10, 3), new ShopOffer(MajorShard, 50, 1)],
    };

    private static UnitDefinition Hero(int gold, params ItemStack[] items) =>
        TestContent.Arcwright() with { Gold = gold, Items = items };

    /// <summary>A (50 gold) and B (5 gold, 2 salves), the trader v, and a townsperson t who wanders.</summary>
    private static BattleEngine Market(IDiceRoller? dice = null, int patrol = 0)
    {
        var parsed = TestMap.Parse([
            "A.......v",
            "B.......t",
        ]);
        var placements = new List<UnitPlacement>
        {
            new(Id('A'), Hero(50), P, parsed.At('A')),
            new(Id('B'), Hero(5, new ItemStack(MinorSalve, 2)), P, parsed.At('B')),
            new(Id('v'), Trader, N, parsed.At('v'), Facing.West),
            new(Id('t'), TestContent.Dummy(), N, parsed.At('t'), Facing.West, patrol),
        };
        var engine = new BattleEngine(
            new BattleSetup(parsed.Map, placements, Mode: BattleMode.Exploration), dice ?? new FixedDiceRoller(1), AlwaysReact);
        engine.Start();
        return engine;
    }

    [Fact]
    public void NeutralCharacters_NeverStartACombat_AndDontEndTheBattle()
    {
        var engine = Market();

        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
        Assert.True(engine.Execute(new WorldTickCommand(Id('A'), new GridPos(6, 0))).IsAccepted);
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
        Assert.True(engine.State.GetUnit(Id('v')).IsVendor);
        Assert.False(engine.State.GetUnit(Id('t')).IsVendor);
    }

    [Fact]
    public void Heroes_StartWithTheirGold()
    {
        var engine = Market();

        Assert.Equal(50, engine.State.GetUnit(Id('A')).Inventory.Gold);
        Assert.Equal(5, engine.State.GetUnit(Id('B')).Inventory.Gold);
    }

    [Fact]
    public void Buying_PaysTheBuyersGold_PutsTheItemInItsBag_AndLowersTheStock()
    {
        var engine = Market();

        var result = engine.Execute(new BuyItemCommand(Id('A'), Id('v'), "vitality_salve_minor"));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(
            new ItemBought(Id('A'), Id('v'), MinorSalve, 10, 40, 1, 2), Assert.Single(result.Events.OfType<ItemBought>()));
        var buyer = engine.State.GetUnit(Id('A'));
        Assert.Equal(40, buyer.Inventory.Gold);
        Assert.Equal(1, buyer.Inventory.CountInBag("vitality_salve_minor"));
        Assert.Equal(2, engine.State.GetUnit(Id('v')).StockOf("vitality_salve_minor"));
    }

    [Fact]
    public void Buying_FailsWhenSoldOut_TooPoor_NotSold_OrNotAVendor()
    {
        var engine = Market();
        Assert.True(engine.Execute(new BuyItemCommand(Id('A'), Id('v'), "mana_shard_major")).IsAccepted);

        Assert.Equal(ValidationReason.SoldOut,
            engine.Validate(new BuyItemCommand(Id('A'), Id('v'), "mana_shard_major")).Reason);
        Assert.Equal(ValidationReason.NotEnoughGold,
            engine.Validate(new BuyItemCommand(Id('B'), Id('v'), "vitality_salve_minor")).Reason);
        Assert.Equal(ValidationReason.NotForSale, engine.Validate(new BuyItemCommand(Id('B'), Id('v'), "dagger")).Reason);
        Assert.Equal(ValidationReason.NotAVendor,
            engine.Validate(new BuyItemCommand(Id('B'), Id('t'), "vitality_salve_minor")).Reason);
        Assert.Equal(ValidationReason.NotInParty,
            engine.Validate(new BuyItemCommand(Id('t'), Id('v'), "vitality_salve_minor")).Reason);
    }

    [Fact]
    public void Giving_MovesBagItemsBetweenHeroes()
    {
        var engine = Market();

        var result = engine.Execute(new GiveItemCommand(Id('B'), Id('A'), "vitality_salve_minor"));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        var given = Assert.Single(result.Events.OfType<ItemGiven>());
        Assert.Equal((Id('B'), Id('A'), 1, 1), (given.From, given.To, given.Stack.Quantity, given.Total));
        Assert.Equal(1, engine.State.GetUnit(Id('B')).Inventory.CountInBag("vitality_salve_minor"));
        Assert.Equal(ValidationReason.InvalidAmount,
            engine.Validate(new GiveItemCommand(Id('B'), Id('A'), "vitality_salve_minor", 2)).Reason);
        Assert.True(engine.Execute(new GiveItemCommand(Id('B'), Id('A'), "vitality_salve_minor")).IsAccepted);
        Assert.Empty(engine.State.GetUnit(Id('B')).Inventory.Bag);
        Assert.Equal(2, engine.State.GetUnit(Id('A')).Inventory.CountInBag("vitality_salve_minor"));
    }

    [Fact]
    public void Giving_NeedsAnotherLivingHero_AndABagItem()
    {
        var engine = Market();

        Assert.Equal(ValidationReason.InvalidRecipient,
            engine.Validate(new GiveItemCommand(Id('B'), Id('B'), "vitality_salve_minor")).Reason);
        Assert.Equal(ValidationReason.InvalidRecipient,
            engine.Validate(new GiveItemCommand(Id('B'), Id('v'), "vitality_salve_minor")).Reason);
        Assert.Equal(ValidationReason.ItemNotCarried,
            engine.Validate(new GiveItemCommand(Id('A'), Id('B'), "vitality_salve_minor")).Reason);
    }

    [Fact]
    public void GivingGold_MovesItBetweenHeroes_UpToWhatTheGiverHas()
    {
        var engine = Market();

        var result = engine.Execute(new GiveGoldCommand(Id('A'), Id('B'), 20));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new GoldGiven(Id('A'), Id('B'), 20, 30, 25), Assert.Single(result.Events.OfType<GoldGiven>()));
        Assert.Equal(ValidationReason.NotEnoughGold, engine.Validate(new GiveGoldCommand(Id('A'), Id('B'), 31)).Reason);
        Assert.Equal(ValidationReason.InvalidAmount, engine.Validate(new GiveGoldCommand(Id('A'), Id('B'), 0)).Reason);
    }

    [Fact]
    public void Trading_IsNotAllowedDuringACombat()
    {
        var battle = Started(["AB"], new FixedDiceRoller(20, 1),
            ('A', Hero(50), P), ('B', TestContent.Dummy(), Faction.Enemy));

        Assert.Equal(ValidationReason.InCombat,
            battle.Engine.Validate(new GiveGoldCommand(Id('A'), Id('B'), 1)).Reason);
    }

    [Fact]
    public void ATownspersonWithAPatrolRadius_Wanders()
    {
        // every die 1: a countdown of PatrolMinTicks (10), then a d6 of 1 walks and a die of 1 picks the step
        var engine = Market(new FixedDiceRoller(Enumerable.Repeat(1, 40).ToArray()), patrol: 1);
        var before = engine.State.GetUnit(Id('t')).Position;

        for (var i = 0; i < 20 && engine.State.GetUnit(Id('t')).Position == before; i++)
        {
            Assert.True(engine.Execute(new WorldTickCommand(Id('A'))).IsAccepted);
        }

        Assert.NotEqual(before, engine.State.GetUnit(Id('t')).Position);
    }

    [Fact]
    public void NeutralCharacters_OnlyInExplorationEncounters()
    {
        var parsed = TestMap.Parse(["Av"]);
        var setup = new BattleSetup(parsed.Map, [
            new UnitPlacement(Id('A'), Hero(0), P, parsed.At('A')),
            new UnitPlacement(Id('v'), Trader, N, parsed.At('v')),
        ]);

        Assert.Throws<ArgumentException>(() => new BattleEngine(setup, new FixedDiceRoller(1), AlwaysReact));
    }
}
