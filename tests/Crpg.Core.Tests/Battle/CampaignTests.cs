using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Campaign maps, ambushers lying hidden, the party travelling between maps and vendor bundles (Rulebook §8.7, §18).</summary>
public sealed class CampaignTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private const Faction N = Faction.Neutral;

    private static BattleEngine Explore(
        string[] rows, IDiceRoller dice, bool campaign, params UnitPlacementSpec[] units)
    {
        var parsed = TestMap.Parse(rows);
        var placements = units
            .Select(u => new UnitPlacement(
                Id(u.Marker), u.Definition, u.Faction, parsed.At(u.Marker), u.Facing, 0, u.Hidden))
            .ToList();
        return new BattleEngine(
            new BattleSetup(parsed.Map, placements, Mode: BattleMode.Exploration, Campaign: campaign), dice, AlwaysReact);
    }

    private static FixedDiceRoller Tens() => new(Enumerable.Repeat(10, 100).ToArray());

    private static UnitPlacementSpec Hero(char marker) =>
        new(marker, TestContent.Dummy() with { Gold = 50 }, P, Facing.East);

    [Fact]
    public void AHiddenAmbusher_StaysHidden_UntilItSpotsTheParty_ThenShowsItself()
    {
        var engine = Explore(["A..........g"], Tens(), false,
            Hero('A'), new UnitPlacementSpec('g', TestContent.Dummy(), E, Facing.West, Hidden: true));
        engine.Start();
        var ambusher = engine.State.GetUnit(Id('g'));
        Assert.True(ambusher.IsHidden);

        var events = new List<IBattleEvent>();
        for (var i = 0; i < 10 && engine.State.Phase == BattlePhase.Exploring; i++)
        {
            events.AddRange(engine.Execute(new WorldTickCommand(Id('A'), new GridPos(6, 0))).Events);
        }

        Assert.Equal(Id('g'), Assert.Single(events.OfType<CombatStarted>()).Spotter);
        Assert.False(ambusher.IsHidden);
    }

    [Fact]
    public void OnlyEnemiesOfAnExplorationEncounter_CanLieHidden()
    {
        Assert.Throws<ArgumentException>(() => Explore(["A...g"], Tens(), false,
            Hero('A') with { Hidden = true }, new UnitPlacementSpec('g', TestContent.Dummy(), E, Facing.West)));
        var parsed = TestMap.Parse(["A...g"]);
        Assert.Throws<ArgumentException>(() => new BattleEngine(
            new BattleSetup(parsed.Map, [
                new UnitPlacement(Id('A'), TestContent.Dummy(), P, parsed.At('A')),
                new UnitPlacement(Id('g'), TestContent.Dummy(), E, parsed.At('g'), Hidden: true),
            ]),
            Tens()));
    }

    [Fact]
    public void OnACampaignMap_TheLastEnemyFalling_EndsOnlyTheCombat_AndThePartyExploresOn()
    {
        var engine = Explore(["A.g"], new FixedDiceRoller(20, 1, 19, 1), true,
            Hero('A'), new UnitPlacementSpec('g', TestContent.Dummy(hp: 1), E, Facing.West));
        engine.Start();
        engine.Execute(new MoveCommand(Id('A'), new GridPos(1, 0)));

        var result = engine.Execute(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(2, 0)));

        Assert.DoesNotContain(result.Events, e => e is BattleEnded);
        Assert.Contains(result.Events, e => e is CombatEnded);
        Assert.Contains(result.Events, e => e is FieldRest);
        Assert.IsType<ExplorationStarted>(result.Events[^1]);
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);
        Assert.True(engine.State.Campaign);
    }

    [Fact]
    public void OnlyExplorationEncounters_AreCampaignMaps()
    {
        var parsed = TestMap.Parse(["A...g"]);

        Assert.Throws<ArgumentException>(() => new BattleEngine(
            new BattleSetup(parsed.Map, [
                new UnitPlacement(Id('A'), TestContent.Dummy(), P, parsed.At('A')),
                new UnitPlacement(Id('g'), TestContent.Dummy(), E, parsed.At('g')),
            ], Campaign: true),
            Tens()));
    }

    /// <summary>Two maps with the same heroes A and B: the forest (A, B and a trader v) and the village (A, B, enemy g).</summary>
    private static (BattleEngine Forest, BattleEngine Village) TwoMaps(string villageRow = "AB............g")
    {
        var forest = Explore(["AB....v"], Tens(), true,
            Hero('A'), Hero('B'),
            new UnitPlacementSpec('v', TestContent.Dummy() with
            {
                Shop = [new ShopOffer(TestContent.Arrow, 5, 2, 10)],
            }, N, Facing.West));
        var village = Explore([villageRow], Tens(), true,
            Hero('A'), Hero('B'), new UnitPlacementSpec('g', TestContent.Dummy(), E, Facing.West));
        forest.Start();
        village.Start();
        return (forest, village);
    }

    private static IReadOnlyList<Unit> PartyOf(BattleEngine engine) =>
        engine.State.Units.Where(u => u.Faction == P && !u.IsObject).ToList();

    [Fact]
    public void ThePartyArriving_BringsItsHeroesAsTheyAre_OntoTheEntryCells()
    {
        var (forest, village) = TwoMaps();
        Assert.True(forest.Execute(new BuyItemCommand(Id('A'), Id('v'), "arrow")).IsAccepted);
        var party = PartyOf(forest);

        var events = village.Arrive(party, [new GridPos(3, 0), new GridPos(2, 0)], Facing.West);

        Assert.Equal([Id('A'), Id('B')], Assert.Single(events.OfType<PartyArrived>()).Units);
        var a = village.State.GetUnit(Id('A'));
        Assert.Same(party[0], a);
        Assert.Equal(new GridPos(3, 0), a.Position);
        Assert.Equal(Facing.West, a.Facing);
        Assert.Equal(new GridPos(2, 0), village.State.GetUnit(Id('B')).Position);
        Assert.Equal(45, a.Inventory.Gold);
        Assert.Equal(10, a.Inventory.CountInBag("arrow"));
        Assert.Equal(BattlePhase.Exploring, village.State.Phase);
        Assert.True(village.Execute(new WorldTickCommand(Id('A'), new GridPos(5, 0))).IsAccepted);
    }

    [Fact]
    public void ThePartyArriving_OnATakenEntry_StandsOnTheNearestFreeCells()
    {
        var (forest, village) = TwoMaps("AB............g");

        village.Arrive(PartyOf(forest), [new GridPos(14, 0)], Facing.West);

        Assert.Equal(new GridPos(13, 0), village.State.GetUnit(Id('A')).Position);
        Assert.Equal(new GridPos(12, 0), village.State.GetUnit(Id('B')).Position);
    }

    [Fact]
    public void ThePartyArriving_WhereAnEnemySeesIt_StartsACombat()
    {
        var (forest, village) = TwoMaps();

        var events = village.Arrive(PartyOf(forest), [new GridPos(10, 0), new GridPos(9, 0)], Facing.East);

        Assert.Contains(events, e => e is CombatStarted);
        Assert.Equal(BattlePhase.InProgress, village.State.Phase);
    }

    [Fact]
    public void ThePartyArrives_OnlyWhileExploring_AndOnlyAsThisMapsHeroes()
    {
        var (forest, village) = TwoMaps();
        var party = PartyOf(forest);

        Assert.Throws<ArgumentException>(() => village.Arrive([party[0]], [new GridPos(3, 0)], Facing.East));
        village.Arrive(party, [new GridPos(10, 0), new GridPos(9, 0)], Facing.East); // seen: a combat starts
        Assert.Throws<InvalidOperationException>(() => village.Arrive(party, [new GridPos(3, 0)], Facing.East));
    }

    [Fact]
    public void ABundleOffer_GivesItsWholeQuantity_ForOnePrice()
    {
        var (forest, _) = TwoMaps();

        var result = forest.Execute(new BuyItemCommand(Id('B'), Id('v'), "arrow"));

        var bought = Assert.Single(result.Events.OfType<ItemBought>());
        Assert.Equal(10, bought.Quantity);
        Assert.Equal(10, bought.Total);
        Assert.Equal(5, bought.Price);
        Assert.Equal(1, bought.StockLeft);
    }

    /// <summary>One unit of a test map: its marker, content, side, facing and whether it lies hidden.</summary>
    private sealed record UnitPlacementSpec(
        char Marker, UnitDefinition Definition, Faction Faction, Facing Facing, bool Hidden = false);
}
