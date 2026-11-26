using Crpg.Core.Battle;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Tests.Battle;

/// <summary>Malformed setups fail loudly (PROJECT_SPEC §10).</summary>
public sealed class SetupTests
{
    private static readonly GridMap Map = TestMap.Parse("..#..").Map;

    private static UnitPlacement Place(string id, Faction faction, int x, UnitDefinition? definition = null) =>
        new(new UnitId(id), definition ?? TestContent.Dummy(), faction, new GridPos(x, 0));

    [Fact]
    public void Setup_Valid_StartsUnitsAtFullHp()
    {
        var engine = new BattleEngine(
            new BattleSetup(Map, [Place("a", Faction.Player, 0), Place("b", Faction.Enemy, 4)]), new FixedDiceRoller());

        Assert.All(engine.State.Units, u => Assert.Equal(u.Definition.MaxHp, u.Hp));
        Assert.Equal(BattlePhase.NotStarted, engine.State.Phase);
    }

    [Fact]
    public void Setup_DuplicateIds_Throws() =>
        AssertInvalid(Place("a", Faction.Player, 0), Place("a", Faction.Enemy, 4));

    [Fact]
    public void Setup_UnitOnWall_Throws() =>
        AssertInvalid(Place("a", Faction.Player, 2), Place("b", Faction.Enemy, 4));

    [Fact]
    public void Setup_TwoUnitsOnOneCell_Throws() =>
        AssertInvalid(Place("a", Faction.Player, 0), Place("b", Faction.Enemy, 0));

    [Fact]
    public void Setup_SingleFaction_Throws() =>
        AssertInvalid(Place("a", Faction.Player, 0), Place("b", Faction.Player, 4));

    [Fact]
    public void Setup_DuplicateAbilityIds_Throws() =>
        AssertInvalid(
            Place("a", Faction.Player, 0, TestContent.Dummy(abilities: [TestContent.Strike, TestContent.Strike])),
            Place("b", Faction.Enemy, 4));

    private static void AssertInvalid(params UnitPlacement[] units) =>
        Assert.Throws<ArgumentException>(() => new BattleEngine(new BattleSetup(Map, units), new FixedDiceRoller()));
}
