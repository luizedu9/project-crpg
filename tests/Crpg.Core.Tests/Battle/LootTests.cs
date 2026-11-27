using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Drops, collecting them, and recovery after a victory (Rulebook §8.6, §18, §9.3).</summary>
public sealed class LootTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly ConsumableDefinition MinorShard =
        new("mana_shard_minor", "Minor Mana Shard", [new RestoreManaEffect(DiceExpression.Parse("1d4"))])
        {
            Cost = new ItemUseCost(1),
        };

    /// <summary>A Skirmisher with 1 HP: Recurve Bow in hand, 20 Arrows loaded, a Dagger in the bag.</summary>
    private static readonly UnitDefinition FrailSkirmisher =
        TestContent.AshKinSkirmisher with { MaxHp = 1, Attributes = new Attributes(2, 4, 2, 0) };

    private static BattleEngine Explore(
        string[] rows, IDiceRoller dice, params (char Marker, UnitDefinition Definition, Faction Faction, Facing Facing)[] units)
    {
        var parsed = TestMap.Parse(rows);
        var placements = units
            .Select(u => new UnitPlacement(Id(u.Marker), u.Definition, u.Faction, parsed.At(u.Marker), u.Facing))
            .ToList();
        return new BattleEngine(
            new BattleSetup(parsed.Map, placements, Mode: BattleMode.Exploration), dice, AlwaysReact);
    }

    /// <summary>
    /// An exploration fight won with an enemy left far away (f): A (the test Arcwright, 20 HP, 10 mana, Might 2) misses a
    /// Thermal Bolt (8 mana left), g steps in and strikes A for 6 (test Strike 1d6+2: 2 + 2 + Might 2; 14 HP), A's unarmed Strike (1d4 1 + 2) drops g.
    /// Returns the last command's events. One die is left over (a Minor Mana Shard used afterwards).
    /// </summary>
    private static (BattleEngine Engine, IReadOnlyList<IBattleEvent> Events) WonFight(params ItemStack[] heroItems)
    {
        var engine = Explore(["A.g..................f"], new FixedDiceRoller(20, 1, 1, 19, 2, 19, 1, 1),
            ('A', TestContent.Arcwright() with { Items = heroItems }, P, Facing.East),
            ('g', FrailSkirmisher with { InnateAbilities = [TestContent.Strike with { Source = AbilitySource.Innate }] },
                E, Facing.West),
            ('f', TestContent.Dummy(), E, Facing.East));
        Assert.Single(engine.Start().OfType<CombatStarted>());
        Assert.True(engine.Execute(new UseAbilityCommand(Id('A'), TestContent.ThermalBolt.Id, new GridPos(2, 0))).IsAccepted);
        engine.Execute(new EndTurnCommand(Id('A')));
        Assert.True(engine.Execute(new MoveCommand(Id('g'), new GridPos(1, 0))).IsAccepted);
        Assert.True(engine.Execute(new UseAbilityCommand(Id('g'), TestContent.Strike.Id, new GridPos(0, 0))).IsAccepted);
        engine.Execute(new EndTurnCommand(Id('g')));
        Assert.Equal(14, engine.State.GetUnit(Id('A')).Hp);
        var strike = engine.Execute(
            new UseAbilityCommand(Id('A'), engine.State.Rules.UnarmedStrike.Id, new GridPos(1, 0)));
        Assert.True(strike.IsAccepted, strike.Reason.ToString());
        return (engine, strike.Events);
    }

    [Fact]
    public void ADefeatedUnit_DropsEverythingOnItsCell_EquipmentFirst_ThenTheBag()
    {
        // initiative A 20, g 1; A's Strike (test: 1d6+2): d20 19, d6 1 → g (1 HP) falls
        var battle = Started(["Ag"], new FixedDiceRoller(20, 1, 19, 1),
            ('A', TestContent.Dummy(), P), ('g', FrailSkirmisher, E));

        var events = battle.Use('A', TestContent.Strike, 'g').Events;

        var dropped = Assert.Single(events.OfType<ItemsDropped>());
        Assert.Equal(new GridPos(1, 0), dropped.Cell);
        Assert.Equal(
            new[] { ("recurve_bow", 1), ("arrow", 20), ("dagger", 1) },
            dropped.Drops.Select(d => (d.Stack.Id, d.Stack.Quantity)));
        Assert.All(dropped.Drops, d => Assert.Equal(Id('g'), d.From));
        Assert.Equal(dropped.Drops, battle.State.Drops);
        Assert.True(events.ToList().IndexOf(dropped) > events.ToList().FindIndex(e => e is UnitDefeated));
        var fallen = battle.UnitOf('g');
        Assert.Empty(fallen.Inventory.Bag);
        Assert.Empty(fallen.Inventory.Equipment);
    }

    [Fact]
    public void AUnitCarryingNothing_DropsNothing()
    {
        var battle = Started(["Ag"], new FixedDiceRoller(20, 1, 19, 1),
            ('A', TestContent.Dummy(), P), ('g', TestContent.Dummy(hp: 1), E));

        var events = battle.Use('A', TestContent.Strike, 'g').Events;

        Assert.DoesNotContain(events, e => e is ItemsDropped);
        Assert.Empty(battle.State.Drops);
    }

    [Fact]
    public void Drops_CantBeCollectedDuringCombat()
    {
        var battle = Started(["Ag"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Dummy(), P), ('g', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.InCombat, battle.Engine.Validate(new CollectDropCommand(Id('A'), 1)).Reason);
    }

    [Fact]
    public void AfterTheFight_AHeroCollectsADrop_IntoItsBag_FromAnywhere()
    {
        var (engine, _) = WonFight();
        var bow = engine.State.Drops.First(d => d.Stack.Id == "recurve_bow");

        var result = engine.Execute(new CollectDropCommand(Id('A'), bow.Id));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new DropCollected(Id('A'), bow, 1), Assert.Single(result.Events.OfType<DropCollected>()));
        Assert.Equal(new[] { "recurve_bow" }, engine.State.GetUnit(Id('A')).Inventory.Bag.Select(s => s.Id));
        Assert.Equal(new[] { "arrow", "dagger" }, engine.State.Drops.Select(d => d.Stack.Id));
        Assert.Equal(ValidationReason.NoSuchDrop, engine.Validate(new CollectDropCommand(Id('A'), bow.Id)).Reason);
        Assert.Equal(ValidationReason.NotInParty, engine.Validate(new CollectDropCommand(Id('f'), 2)).Reason);
    }

    [Fact]
    public void AfterAVictory_FieldRest_HealsAQuarterOfMaxHp_ThenAttunementGivesOneMana()
    {
        var (engine, events) = WonFight();

        var list = events.ToList();
        var rest = list.FindIndex(e => e is FieldRest);
        Assert.True(rest > list.FindIndex(e => e is CombatEnded));
        Assert.Equal(new UnitHealed(Id('A'), 5, 19), list[rest + 1]); // ceil(20 × 25%)
        Assert.Equal(new ResourceChanged(Id('A'), PoolKind.Mana, 8, 9, ResourceChangeCause.Attunement), list[rest + 2]);
        Assert.IsType<ExplorationStarted>(list[^1]);
        Assert.Equal(19, engine.State.GetUnit(Id('A')).Hp);
        Assert.Equal(9, engine.State.GetUnit(Id('A')).Mana.Value);
    }

    [Fact]
    public void AfterALoss_ThereIsNoFieldRest()
    {
        // initiative A 10, g 5; g strikes A: d20 19, d6 1 → 1 defeats A (1 HP); B explores on
        var engine = Explore(["Ag...........................B"], new FixedDiceRoller(10, 5, 19, 1),
            ('A', TestContent.Dummy(hp: 1), P, Facing.East),
            ('B', TestContent.Arcwright(), P, Facing.East),
            ('g', TestContent.Dummy(), E, Facing.West));
        engine.Start();
        engine.Execute(new EndTurnCommand(Id('A')));

        var result = engine.Execute(new UseAbilityCommand(Id('g'), TestContent.Strike.Id, new GridPos(0, 0)));

        Assert.Contains(result.Events, e => e is CombatEnded);
        Assert.DoesNotContain(result.Events, e => e is FieldRest);
    }

    [Fact]
    public void Consumables_AreFreeWhileExploring()
    {
        var (engine, _) = WonFight(new ItemStack(MinorShard));
        var hero = engine.State.GetUnit(Id('A'));
        Assert.Equal(TurnResources.None, hero.Resources);

        var result = engine.Execute(new UseItemCommand(Id('A'), "mana_shard_minor"));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Contains(result.Events, e => e is ItemUsed);
        Assert.Equal(TurnResources.None, hero.Resources);
        Assert.Equal(ValidationReason.NotInParty,
            engine.Validate(new UseItemCommand(Id('f'), "mana_shard_minor")).Reason);
    }
}
