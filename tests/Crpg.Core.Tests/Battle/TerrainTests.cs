using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Ground states and area effects (Rulebook §4.9, §5.4, §18): rubble, oil, fire, ice, smoke, darkness, and what a combat
/// leaves behind. Map markers: <c>%</c> rubble, <c>&amp;</c> oil, <c>*</c> burning, <c>=</c> ice, <c>+</c> smoke.
/// </summary>
public sealed class TerrainTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>A free, no-roll lab spell giving <paramref name="condition"/> to any unit within 8.</summary>
    internal static AbilityDefinition Give(string condition) => TestContent.Spell(
            $"give_{condition}", SpellSchool.Electric, Delivery.Melee, 0, 8, TargetRule.AnyUnit, "1d1",
            new ManaCost(0), 0, new ApplyConditionEffect(condition)) with
    {
        Tokens = 0,
        Attack = AttackAttribute.None,
        RequiresLineOfSight = false,
    };

    /// <summary>A Thermal Bolt that heats only the clicked cell (an area of radius 0): no unit needed.</summary>
    private static readonly AbilityDefinition HeatCell =
        TestContent.WithArea(new RadiusArea(0), TestContent.ThermalBolt) with { TargetRule = TargetRule.Cell };

    private static TestBattle Duel(string[] rows, IDiceRoller dice, UnitDefinition? hero = null) =>
        Started(rows, dice, ('A', hero ?? TestContent.Arcwright() with { Spells = [HeatCell] }, P),
            ('c', TestContent.Dummy(hp: 30), E));

    private static BattleEngine Custom(
        string[] rows,
        IDiceRoller dice,
        IReadOnlyList<GridPos>? water,
        IReadOnlyList<(GridPos, GroundState)>? ground,
        IReadOnlyList<(GridPos, AreaEffect)>? effects,
        BattleMode mode,
        params (char Marker, UnitDefinition Definition, Faction Faction)[] units)
    {
        var parsed = TestMap.Parse(rows);
        var placements = units.Select(u => new UnitPlacement(
            Id(u.Marker), u.Definition, u.Faction, parsed.At(u.Marker), u.Faction == E ? Facing.West : Facing.East));
        var engine = new BattleEngine(
            new BattleSetup(parsed.Map, placements.ToList(), null, water, mode, ground, effects), dice, AlwaysReact);
        engine.Start();
        return engine;
    }

    // ---- Rubble

    [Fact]
    public void Rubble_DoublesTheCostOfEnteringIt()
    {
        var battle = Duel(["A%%...c"], new FixedDiceRoller(20, 1));

        var path = battle.Engine.GetReachable(Id('A')).TryGetPath(new GridPos(3, 0));

        Assert.Equal(2 + 2 + 1, path!.Cost);
    }

    [Fact]
    public void Buoyant_IgnoresRubble()
    {
        var battle = Duel(["A%%...c"], new FixedDiceRoller(20, 1),
            TestContent.Arcwright() with { Spells = [Give("buoyant")] });
        battle.Use('A', Give("buoyant"), 'A');

        var path = battle.Engine.GetReachable(Id('A')).TryGetPath(new GridPos(3, 0));

        Assert.Equal(3, path!.Cost);
        Assert.Equal(8, battle.UnitOf('A').StridePerToken); // Stride 6 + 2
    }

    // ---- Oil

    [Fact]
    public void Oil_AWalkStopsOnIt_AndItsStrideEnds()
    {
        var battle = Duel(["A.&..c"], new FixedDiceRoller(20, 1));
        var reachable = battle.Engine.GetReachable(Id('A'));
        Assert.Null(reachable.TryGetPath(new GridPos(3, 0))); // no walking through the oil

        battle.Move('A', new GridPos(2, 0));

        Assert.Equal(0, battle.UnitOf('A').Resources.MovePoints); // the rest of the Stride is lost
        Assert.Equal(2, battle.UnitOf('A').Resources.Tokens);
    }

    [Fact]
    public void Oil_APushedUnitStopsOnIt_WithoutACollision()
    {
        var battle = Started(["Ac.&...."], new FixedDiceRoller(20, 1, 15),
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 12), E));

        var result = battle.Use('A', TestContent.Push, 'c');

        var pushed = result.Events.OfType<UnitPushed>().Single();
        Assert.Equal(new GridPos(3, 0), battle.UnitOf('c').Position);
        Assert.False(pushed.StoppedEarly);
        Assert.DoesNotContain(result.Events, e => e is DamageDealt);
    }

    // ---- Fire

    [Fact]
    public void Burning_WalkingThrough_Burns_1d4Fire_AndTwoHeat()
    {
        var battle = Duel(["A.*..c"], new FixedDiceRoller(20, 1, 3));

        var result = battle.Move('A', new GridPos(3, 0));

        var a = battle.UnitOf('A');
        Assert.Equal(new GridPos(3, 0), a.Position);
        Assert.Contains(new DamageDealt(Id('A'), 3, DamageType.Fire, 17), result.Events);
        Assert.Equal(2, a.Thermal.Value);
        Assert.Equal(2, result.Events.OfType<UnitMoved>().Count()); // interrupted on the fire, then on
    }

    [Fact]
    public void Burning_AUnitThatFallsInTheFire_StopsThere()
    {
        var battle = Duel(["A.*..c"], new FixedDiceRoller(20, 1, 4), TestContent.Dummy(hp: 3));

        battle.Move('A', new GridPos(4, 0));

        Assert.False(battle.UnitOf('A').IsAlive);
        Assert.Equal(new GridPos(2, 0), battle.UnitOf('A').Position);
    }

    [Fact]
    public void Burning_StartingATurnThere_BurnsAgain()
    {
        var battle = Duel(["A*...c"], new FixedDiceRoller(20, 1, 2, 4));
        battle.Move('A', new GridPos(1, 0)); // 2
        battle.EndTurn('A');
        battle.EndTurn('c'); // round end: the fire has 1 round end left

        Assert.Equal(20 - 2 - 4, battle.UnitOf('A').Hp);
    }

    [Fact]
    public void Heat_IgnitesOil_AndTheFireSpreadsThroughConnectedOil()
    {
        var battle = Duel(["A....&&", "......&", "c....&."], new FixedDiceRoller(20, 1));

        var result = battle.Use('A', HeatCell, new GridPos(5, 0));

        Assert.True(result.IsAccepted);
        var ground = battle.State.Ground;
        Assert.Equal([new GridPos(5, 0), new GridPos(6, 0), new GridPos(6, 1), new GridPos(5, 2)],
            ground.CellsWith(GroundState.Burning));
        Assert.Empty(ground.CellsWith(GroundState.Oil));
        Assert.Equal(TerrainRules.Default.BurningRounds, ground.RoundsLeft(new GridPos(5, 2), GroundState.Burning));
    }

    [Fact]
    public void ABurningWetCell_Boils_AndKeepsBurning()
    {
        var cell = new GridPos(3, 0);
        var engine = Custom(["A.....", "......", "c....."], new FixedDiceRoller(20, 1), [cell], [(cell, GroundState.Oil)],
            null, BattleMode.Battle, ('A', TestContent.Arcwright() with { Spells = [HeatCell] }, P),
            ('c', TestContent.Dummy(), E));

        engine.Execute(new UseAbilityCommand(Id('A'), HeatCell.Id, cell));

        Assert.True(engine.State.Ground.Has(cell, GroundState.Burning));
        Assert.False(engine.State.IsWet(cell));
        Assert.Contains(cell, engine.State.Steam);
    }

    [Fact]
    public void Fire_BurnsOutAfterTwoRoundEnds()
    {
        var battle = Duel(["A.*..c"], new FixedDiceRoller(20, 1));
        for (var round = 0; round < 2; round++)
        {
            battle.EndTurn('A');
            battle.EndTurn('c');
        }

        Assert.Empty(battle.State.Ground.CellsWith(GroundState.Burning));
    }

    // ---- Ice

    [Fact]
    public void Ice_ThawsBackIntoWater_AfterTwoRoundEnds()
    {
        var battle = Duel(["A=...c"], new FixedDiceRoller(20, 1));
        Assert.False(battle.State.IsWet(new GridPos(1, 0))); // ice is not wet
        battle.EndTurn('A');
        battle.EndTurn('c');
        Assert.True(battle.State.Ground.Has(new GridPos(1, 0), GroundState.Ice));
        battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.True(battle.State.IsWet(new GridPos(1, 0)));
        Assert.False(battle.State.Ground.Has(new GridPos(1, 0), GroundState.Ice));
    }

    [Fact]
    public void Heat_ThawsIce_AtOnce_WithoutSteam()
    {
        var battle = Duel(["A....=", "......", "c....."], new FixedDiceRoller(20, 1));

        battle.Use('A', HeatCell, new GridPos(5, 0));

        Assert.True(battle.State.IsWet(new GridPos(5, 0)));
        Assert.Empty(battle.State.Steam);
    }

    // ---- Smoke and darkness

    [Fact]
    public void Smoke_BlocksSight_ButDoesNotBlind()
    {
        var battle = Duel(["A.+.c"], new FixedDiceRoller(20, 1), TestContent.Arcwright());

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal(ValidationReason.NoLineOfSight, result.Reason);
        Assert.Empty(battle.UnitOf('A').Conditions);
    }

    [Fact]
    public void Darkness_HidesUnitsInsideFromRangedTargeting_OneWay()
    {
        var engine = Custom(["A...c"], new FixedDiceRoller(20, 1), null, null, [(new GridPos(4, 0), AreaEffect.Darkness)],
            BattleMode.Battle, ('A', TestContent.Arcwright(), P), ('c', TestContent.Arcwright(), E));

        var inward = engine.Validate(new UseAbilityCommand(Id('A'), TestContent.ThermalBolt.Id, new GridPos(4, 0)));
        engine.Execute(new EndTurnCommand(Id('A')));
        var outward = engine.Validate(new UseAbilityCommand(Id('c'), TestContent.ThermalBolt.Id, new GridPos(0, 0)));

        Assert.Equal(ValidationReason.TargetInDarkness, inward.Reason);
        Assert.True(outward.IsValid);
    }

    [Fact]
    public void Darkness_IsLitByABurningCellWithinOne()
    {
        var engine = Custom(["A...c"], new FixedDiceRoller(20, 1), null, [(new GridPos(3, 0), GroundState.Burning)],
            [(new GridPos(4, 0), AreaEffect.Darkness)], BattleMode.Battle,
            ('A', TestContent.Arcwright(), P), ('c', TestContent.Arcwright(), E));

        Assert.False(engine.State.IsDark(new GridPos(4, 0)));
        Assert.True(engine.Validate(new UseAbilityCommand(Id('A'), TestContent.ThermalBolt.Id, new GridPos(4, 0))).IsValid);
    }

    // ---- After combat

    [Fact]
    public void AfterACombat_WaterOilAndRubbleStay_SmokeAndFireClear_IceThaws()
    {
        GridPos At(int x) => new(x, 0);
        var engine = Custom(["A.g..................f"], new FixedDiceRoller(20, 1, 19, 1), null,
            [(At(8), GroundState.Rubble), (At(9), GroundState.Oil),
                (At(10), GroundState.Burning), (At(11), GroundState.Ice)],
            [(At(12), AreaEffect.Smoke)], BattleMode.Exploration,
            ('A', TestContent.Dummy(), P), ('g', TestContent.Dummy(hp: 1), E), ('f', TestContent.Dummy(), E));
        engine.Execute(new MoveCommand(Id('A'), At(1)));

        var result = engine.Execute(new UseAbilityCommand(Id('A'), TestContent.Strike.Id, At(2)));

        Assert.Contains(result.Events, e => e is CombatEnded);
        var ground = engine.State.Ground;
        Assert.True(ground.Has(At(8), GroundState.Rubble));
        Assert.True(ground.Has(At(9), GroundState.Oil));
        Assert.Empty(ground.CellsWith(GroundState.Burning));
        Assert.True(engine.State.IsWet(At(11)));
        Assert.Empty(engine.State.AreaEffects.CellsWith(AreaEffect.Smoke));
    }

    // ---- Square 2

    [Theory]
    [InlineData(0, 0, 3, 3, "(3, 3) (2, 3) (3, 2) (2, 2)")] // diagonal: toward the caster on both axes
    [InlineData(2, 0, 2, 3, "(2, 3) (1, 3) (2, 2) (1, 2)")] // caster north: south, then clockwise = west
    [InlineData(5, 2, 2, 2, "(2, 2) (3, 2) (2, 1) (3, 1)")] // caster east: west, then clockwise = north
    public void SquareArea_ExtendsTowardTheCaster_ClockwiseWhenLevel(int cx, int cy, int tx, int ty, string expected)
    {
        var cells = new SquareArea().Cells(TestMap.Open(8, 8), new GridPos(cx, cy), new GridPos(tx, ty));

        var wanted = expected.Split(") (").Select(p => p.Trim('(', ')').Split(", "))
            .Select(p => new GridPos(int.Parse(p[0]), int.Parse(p[1])))
            .OrderBy(c => c.Y).ThenBy(c => c.X);
        Assert.Equal(wanted, cells);
    }
}
