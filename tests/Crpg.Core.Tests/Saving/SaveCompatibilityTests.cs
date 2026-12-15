using Crpg.Core.Battle;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Saving;
using Crpg.Core.Tests.Battle;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Saving;

/// <summary>
/// A save outlives content updates (PROJECT_SPEC §4.11): renamed content is found through aliases, removed content is
/// left out with a warning, a unit added to a visited map stays out, a unit in a new wall moves, and maxima follow
/// today's rules.
/// </summary>
public sealed class SaveCompatibilityTests
{
    private const Faction P = Faction.Player;
    private const Faction N = Faction.Neutral;

    private static readonly ConsumableDefinition Salve =
        new("vitality_salve_minor", "Minor Vitality Salve", [new HealEffect(DiceExpression.Parse("1d4"))]);

    private static BattleSetup Setup(string[] rows, params (char Marker, UnitDefinition Definition, Faction Faction)[] units)
    {
        var parsed = TestMap.Parse(rows);
        return new BattleSetup(
            parsed.Map,
            units.Select(u => new UnitPlacement(Id(u.Marker), u.Definition, u.Faction, parsed.At(u.Marker), Facing.East))
                .ToList(),
            Mode: BattleMode.Exploration);
    }

    private static BattleSnapshot Saved(BattleSetup setup)
    {
        var engine = new BattleEngine(setup, new FixedDiceRoller(1), AlwaysReact);
        engine.Start();
        return engine.Capture();
    }

    private static BattleSnapshot WithUnit(BattleSnapshot snapshot, char marker, Func<UnitSnapshot, UnitSnapshot> change) =>
        snapshot with { Units = [.. snapshot.Units.Select(u => u.Id == Id(marker).Value ? change(u) : u)] };

    private static (BattleEngine Engine, List<string> Warnings) Restore(
        BattleSetup setup, BattleSnapshot snapshot, Func<string, ItemDefinition?>? items = null, SaveAliases? aliases = null)
    {
        var warnings = new List<string>();
        var engine = BattleEngine.Restore(
            setup, snapshot, items ?? (_ => null), new FixedDiceRoller(1), AlwaysReact, aliases, warnings);
        return (engine, warnings);
    }

    [Fact]
    public void AnItemTheContentNoLongerHas_IsDropped_WithAWarning()
    {
        var setup = Setup(["A.v"], ('A', TestContent.Dummy() with { Items = [new ItemStack(Salve, 2)] }, P),
            ('v', TestContent.Dummy(), N));

        var (engine, warnings) = Restore(setup, Saved(setup));

        Assert.Equal(0, engine.State.GetUnit(Id('A')).Inventory.CountInBag(Salve.Id));
        Assert.Contains(warnings, w => w.Contains("'vitality_salve_minor' no longer exists", StringComparison.Ordinal));
    }

    [Fact]
    public void ARenamedItem_IsFoundThroughItsAlias()
    {
        var setup = Setup(["A.v"], ('A', TestContent.Dummy() with { Items = [new ItemStack(Salve, 2)] }, P),
            ('v', TestContent.Dummy(), N));
        var renamed = Salve with { Id = "lesser_salve" };

        var (engine, warnings) = Restore(setup, Saved(setup), id => id == renamed.Id ? renamed : null,
            new SaveAliases(items: new Dictionary<string, string> { [Salve.Id] = renamed.Id }));

        Assert.Equal(2, engine.State.GetUnit(Id('A')).Inventory.CountInBag(renamed.Id));
        Assert.Empty(warnings);
    }

    [Fact]
    public void ARenamedUnit_IsFoundThroughItsAlias()
    {
        var before = Setup(["A.v"], ('A', TestContent.Dummy(), P), ('v', TestContent.Dummy(), N));
        var after = Setup(["B.v"], ('B', TestContent.Dummy(), P), ('v', TestContent.Dummy(), N));
        var snapshot = WithUnit(Saved(before), 'A', u => u with { Hp = 4 });

        var (engine, warnings) = Restore(after, snapshot,
            aliases: new SaveAliases(units: new Dictionary<string, string> { ["A"] = "B" }));

        Assert.Equal(4, engine.State.GetUnit(Id('B')).Hp);
        Assert.Empty(warnings);
    }

    [Fact]
    public void AConditionTheRulesNoLongerHave_IsDropped_AndARenamedOneIsKept()
    {
        var setup = Setup(["A.v"], ('A', TestContent.Dummy(), P), ('v', TestContent.Dummy(), N));
        var snapshot = WithUnit(Saved(setup), 'A', u => u with
        {
            Conditions = [new ConditionSnapshot("gone", 2, false, "A", 1), new ConditionSnapshot("soaked", 2, false, "A", 1)],
        });

        var (engine, warnings) = Restore(setup, snapshot,
            aliases: new SaveAliases(conditions: new Dictionary<string, string> { ["soaked"] = "wet" }));

        var hero = engine.State.GetUnit(Id('A'));
        Assert.Equal(["wet"], hero.Conditions.Select(c => c.Definition.Id));
        Assert.Contains(warnings, w => w.Contains("'gone' no longer exists", StringComparison.Ordinal));
    }

    [Fact]
    public void AUnitAddedToAVisitedMap_StaysOutOfPlay()
    {
        var before = Setup(["A.v."], ('A', TestContent.Dummy(), P), ('v', TestContent.Dummy(), N));
        var after = Setup(["A.vw"], ('A', TestContent.Dummy(), P), ('v', TestContent.Dummy(), N),
            ('w', TestContent.Dummy(), N));

        var (engine, _) = Restore(after, Saved(before));

        var added = engine.State.GetUnit(Id('w'));
        Assert.False(added.IsOnBoard);
        Assert.Null(engine.State.UnitAt(new GridPos(3, 0)));
        Assert.True(engine.State.GetUnit(Id('v')).IsOnBoard);
    }

    [Fact]
    public void AHeroAddedToTheParty_StaysOutOfAVisitedMap_WithAWarning()
    {
        var before = Setup(["A.v."], ('A', TestContent.Dummy(), P), ('v', TestContent.Dummy(), N));
        var after = Setup(["AHv."], ('A', TestContent.Dummy(), P), ('H', TestContent.Dummy() with { Name = "Healer" }, P),
            ('v', TestContent.Dummy(), N));

        var (engine, warnings) = Restore(after, Saved(before));

        Assert.False(engine.State.GetUnit(Id('H')).IsOnBoard);
        Assert.Contains(warnings, w => w.StartsWith("Healer wasn't in the party", StringComparison.Ordinal));
    }

    [Fact]
    public void AUnitNoLongerOnTheMap_IsLeftOut_WithAWarning()
    {
        var before = Setup(["A.vw"], ('A', TestContent.Dummy(), P), ('v', TestContent.Dummy(), N),
            ('w', TestContent.Dummy(), N));
        var after = Setup(["A..w"], ('A', TestContent.Dummy(), P), ('w', TestContent.Dummy(), N));

        var (engine, warnings) = Restore(after, Saved(before));

        Assert.Equal(2, engine.State.Units.Count);
        Assert.Contains(warnings, w => w.Contains("'v' is no longer on this map", StringComparison.Ordinal));
    }

    [Fact]
    public void AUnitWhoseCellBecameAWall_MovesToTheNearestFreeCell()
    {
        var before = Setup(["...", ".A.", "..v"], ('A', TestContent.Dummy(), P), ('v', TestContent.Dummy(), N));
        var after = Setup(["A..", ".#.", "..v"], ('A', TestContent.Dummy(), P), ('v', TestContent.Dummy(), N));

        var (engine, warnings) = Restore(after, Saved(before));

        Assert.Equal(new GridPos(0, 0), engine.State.GetUnit(Id('A')).Position);
        Assert.Contains(warnings, w => w.Contains("moved to a free cell", StringComparison.Ordinal));
    }

    [Fact]
    public void LoweredMaxima_CapHp_AndKineticFollowsTodaysRules()
    {
        var before = Setup(["A.v"], ('A', TestContent.Dummy(hp: 30), P), ('v', TestContent.Dummy(), N));
        var after = Setup(["A.v"], ('A', TestContent.Dummy(hp: 10), P), ('v', TestContent.Dummy(), N));
        var snapshot = WithUnit(Saved(before), 'A', u => u with { Hp = 25, Kinetic = new(0, 99, 1) });

        var (engine, _) = Restore(after, snapshot);

        var hero = engine.State.GetUnit(Id('A'));
        Assert.Equal(hero.MaxHp, hero.Hp);
        Assert.Equal((new BattleEngine(after, new FixedDiceRoller(1)).State.GetUnit(Id('A')).Kinetic.Max, 1),
            (hero.Kinetic.Max, hero.Kinetic.Value));
    }

    [Fact]
    public void AnAliasLoop_IsAContentError()
    {
        var aliases = new SaveAliases(items: new Dictionary<string, string> { ["a"] = "b", ["b"] = "a" });

        Assert.Throws<InvalidDataException>(() => aliases.Item("a"));
    }
}
