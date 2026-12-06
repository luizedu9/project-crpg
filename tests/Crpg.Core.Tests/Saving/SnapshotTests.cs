using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Saving;
using Crpg.Core.Terrain;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Saving;

/// <summary>
/// Saved games (PROJECT_SPEC §4.11): an engine captured to JSON and restored over a fresh engine of the same setup is in
/// the same state, and plays on exactly like the original with the same dice.
/// </summary>
public sealed class SnapshotTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private const Faction N = Faction.Neutral;

    private static readonly ConsumableDefinition Salve =
        new("vitality_salve_minor", "Minor Vitality Salve", [new HealEffect(DiceExpression.Parse("1d4"))]);

    private static BattleSetup Setup(
        string[] rows,
        BattleMode mode,
        bool campaign,
        params (char Marker, UnitDefinition Definition, Faction Faction, Facing Facing)[] units)
    {
        var parsed = TestMap.Parse(rows);
        return new BattleSetup(
            parsed.Map,
            units.Select(u => new UnitPlacement(Id(u.Marker), u.Definition, u.Faction, parsed.At(u.Marker), u.Facing))
                .ToList(),
            Water: parsed.All(','),
            Mode: mode,
            Ground: [.. parsed.All('&').Select(c => (c, GroundState.Oil))],
            AreaEffects: parsed.All('!').Select(c => (c, AreaEffect.Darkness)).ToList(),
            Campaign: campaign);
    }

    /// <summary>Every item the setup's units carry or sell, by id.</summary>
    private static Func<string, ItemDefinition?> Items(BattleSetup setup)
    {
        var items = setup.Units.SelectMany(u => u.Definition.Items.Select(s => s.Item)
                .Concat(u.Definition.Shop.Select(o => o.Item)))
            .DistinctBy(i => i.Id)
            .ToDictionary(i => i.Id);
        return id => items.GetValueOrDefault(id);
    }

    /// <summary>Captures <paramref name="engine"/>, sends it through JSON and restores it over a fresh engine.</summary>
    private static BattleEngine RoundTrip(BattleEngine engine, BattleSetup setup, IDiceRoller dice)
    {
        var json = SnapshotJson.Write(engine.Capture());
        var restored = BattleEngine.Restore(setup, SnapshotJson.Read<BattleSnapshot>(json), Items(setup), dice, AlwaysReact);
        Assert.Equal(json, SnapshotJson.Write(restored.Capture()));
        return restored;
    }

    private static IReadOnlyList<string> Play(BattleEngine engine, params ICommand[] commands) =>
        commands.SelectMany(c =>
        {
            var result = engine.Execute(c);
            Assert.True(result.IsAccepted, $"{c} rejected: {result.Reason}");
            return result.Events.Select(EventText.Describe);
        }).ToList();

    [Fact]
    public void MidCombat_TheTurnWallGroundAndConditions_AreRestored_AndPlayGoesOnTheSame()
    {
        string[] rows = ["!..&.", ".,A&.", "...&.", "&...c"];
        var setup = Setup(rows, BattleMode.Battle, false,
            ('A', TestContent.Arcwright() with { Spells = [TestContent.LabWall()] }, P, Facing.East), ('c', TestContent.Dummy(hp: 30), E, Facing.West));
        var engine = new BattleEngine(setup, new FixedDiceRoller(20, 1), AlwaysReact);
        engine.Start();
        Play(engine,
            new UseAbilityCommand(Id('A'), TestContent.LabWall().Id, new GridPos(3, 1),
                Chosen: [new GridPos(3, 2), new GridPos(3, 0)]),
            new EndTurnCommand(Id('A')),
            new EndTurnCommand(Id('c')),
            new MoveCommand(Id('A'), new GridPos(1, 1))); // into the water: Wet

        var restored = RoundTrip(engine, setup, new FixedDiceRoller(1));

        Assert.Equal(Id('A'), restored.State.ActiveUnit);
        Assert.Equal(2, restored.State.Round);
        Assert.True(restored.State.GetUnit(Id('A')).HasCondition("wet"));
        Assert.NotNull(restored.State.UnitAt(new GridPos(3, 0)));
        Assert.False(restored.State.Map.IsWalkable(new GridPos(3, 2))); // the wall's cells are walls again
        Assert.Equal(
            Play(engine, new EndTurnCommand(Id('A')), new EndTurnCommand(Id('c'))),
            Play(restored, new EndTurnCommand(Id('A')), new EndTurnCommand(Id('c'))));
        Assert.Equal(SnapshotJson.Write(engine.Capture()), SnapshotJson.Write(restored.Capture()));
    }

    [Fact]
    public void ElectrifiedCellsAndBallLightning_AreRestored_AndShockTheSame()
    {
        string[] rows = ["A.....c", "......."];
        var setup = Setup(rows, BattleMode.Battle, false,
            ('A', TestContent.Arcwright() with { Spells = [TestContent.Electrify, TestContent.BallLightning] }, P, Facing.East),
            ('c', TestContent.Dummy(hp: 30), E, Facing.West));
        var engine = new BattleEngine(setup, new FixedDiceRoller(20, 1, 4), AlwaysReact);
        engine.Start();
        Play(engine,
            new UseAbilityCommand(Id('A'), TestContent.Electrify.Id, new GridPos(3, 0)),
            new EndTurnCommand(Id('A')),
            new EndTurnCommand(Id('c')),
            new UseAbilityCommand(Id('A'), TestContent.BallLightning.Id, new GridPos(5, 1)));

        var restored = RoundTrip(engine, setup, new FixedDiceRoller(4));

        Assert.True(restored.State.AreaEffects.Has(new GridPos(3, 1), AreaEffect.Electrified));
        Assert.True(restored.State.AreaEffects.Has(new GridPos(5, 1), AreaEffect.BallLightning));
        var walk = new ICommand[] { new EndTurnCommand(Id('A')), new MoveCommand(Id('c'), new GridPos(1, 0)) };
        Assert.Equal(Play(engine, walk), Play(restored, walk)); // shocked once, by the same field
        Assert.Equal(26, restored.State.GetUnit(Id('c')).Hp);
        Assert.Equal(SnapshotJson.Write(engine.Capture()), SnapshotJson.Write(restored.Capture()));
    }

    [Fact]
    public void ExploringACampaignMap_TheDefeatedDropsGoldAndXp_AreRestored()
    {
        var hero = TestContent.Dummy() with { Gold = 50 };
        var carrier = TestContent.Dummy(hp: 1) with { Items = [new ItemStack(TestContent.Arrow, 5)], XpReward = 350 };
        var setup = Setup(["A.g"], BattleMode.Exploration, true, ('A', hero, P, Facing.East), ('g', carrier, E, Facing.West));
        var engine = new BattleEngine(setup, new FixedDiceRoller(20, 1, 19, 1), AlwaysReact);
        engine.Start();
        Play(engine,
            new MoveCommand(Id('A'), new GridPos(1, 0)),
            new UseAbilityCommand(Id('A'), TestContent.Strike.Id, new GridPos(2, 0)));
        Assert.Equal(BattlePhase.Exploring, engine.State.Phase);

        var restored = RoundTrip(engine, setup, new FixedDiceRoller(1));

        Assert.False(restored.State.GetUnit(Id('g')).IsAlive);
        var drop = Assert.Single(restored.State.Drops);
        Assert.Equal(("arrow", 5), (drop.Stack.Id, drop.Stack.Quantity));
        Assert.Equal(
            Play(engine, new CollectDropCommand(Id('A'), drop.Id)),
            Play(restored, new CollectDropCommand(Id('A'), drop.Id)));
        Assert.Equal(5, restored.State.GetUnit(Id('A')).Inventory.CountInBag("arrow"));
        Assert.Equal((350, 2), (restored.State.GetUnit(Id('A')).Xp, restored.State.GetUnit(Id('A')).Level)); // Rulebook §3.4
    }

    [Fact]
    public void AVendorsStock_AndTheBuyersGoldAndBag_AreRestored()
    {
        var trader = TestContent.Dummy() with { Id = "trader", Shop = [new ShopOffer(Salve, 10, 3)] };
        var setup = Setup(["A.v"], BattleMode.Exploration, false,
            ('A', TestContent.Dummy() with { Gold = 50 }, P, Facing.East), ('v', trader, N, Facing.West));
        var engine = new BattleEngine(setup, new FixedDiceRoller(1), AlwaysReact);
        engine.Start();
        Play(engine, new BuyItemCommand(Id('A'), Id('v'), Salve.Id));

        var restored = RoundTrip(engine, setup, new FixedDiceRoller(1));

        Assert.Equal(2, restored.State.GetUnit(Id('v')).StockOf(Salve.Id));
        Assert.Equal(40, restored.State.GetUnit(Id('A')).Inventory.Gold);
        Assert.Equal(1, restored.State.GetUnit(Id('A')).Inventory.CountInBag(Salve.Id));
    }

    [Fact]
    public void ACommandWaitingOnAReaction_CantBeSaved()
    {
        var battle = StartedWith(["c...", "A..."], new FixedDiceRoller(20, 1), AskEveryReaction,
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));
        battle.Move('A', new GridPos(3, 1));

        Assert.Throws<InvalidOperationException>(() => battle.Engine.Capture());
    }

    [Fact]
    public void AnItemTheContentNoLongerHas_FailsTheRestore()
    {
        var setup = Setup(["A.v"], BattleMode.Exploration, false,
            ('A', TestContent.Dummy() with { Items = [new ItemStack(Salve, 1)] }, P, Facing.East),
            ('v', TestContent.Dummy(), N, Facing.West));
        var engine = new BattleEngine(setup, new FixedDiceRoller(1), AlwaysReact);
        engine.Start();

        Assert.Throws<InvalidDataException>(() =>
            BattleEngine.Restore(setup, engine.Capture(), _ => null, new FixedDiceRoller(1)));
        Assert.Throws<InvalidDataException>(() => SnapshotJson.Read<BattleSnapshot>("{ not json"));
    }
}
