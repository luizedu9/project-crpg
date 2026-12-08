using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Areas of effect (Rulebook §4.7, §12): radius and cone shapes, Flashpoint and Endothermic Cone, and the caster brain's
/// area choice. 'A' is a Thermal caster (the test mage: Might 2, Finesse 0, 10 mana, Heat 0–7) with a lab Stoke spell to
/// gain the Heat Flashpoint costs; the other letters are 30 HP dummies (Defense 12).
/// </summary>
public sealed class AreaSpellTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    // ---- Shapes

    [Fact]
    public void RadiusOne_IsTheCellAndItsEightNeighbours()
    {
        var cells = new RadiusArea(1).Cells(TestMap.Open(9, 9), new GridPos(0, 0), new GridPos(4, 4));

        Assert.Equal(9, cells.Count);
        Assert.All(cells, c => Assert.True(Math.Abs(c.X - 4) <= 1 && Math.Abs(c.Y - 4) <= 1));
    }

    [Fact]
    public void ARadius_CenteredOutsideTheMap_HasNoCells()
    {
        // Hovering past the map's edge while aiming an area spell must not throw (line of sight needs both cells inside).
        var cells = new RadiusArea(1).Cells(TestMap.Open(9, 9), new GridPos(4, 4), new GridPos(4, 9));

        Assert.Empty(cells);
    }

    [Fact]
    public void AStraightCone_Radius3_Is1_3_3()
    {
        var cells = new ConeArea(3).Cells(TestMap.Open(9, 9), new GridPos(1, 4), new GridPos(2, 4));

        Assert.Equal(
            new[]
            {
                new GridPos(3, 3), new GridPos(4, 3),
                new GridPos(2, 4), new GridPos(3, 4), new GridPos(4, 4),
                new GridPos(3, 5), new GridPos(4, 5),
            },
            cells);
    }

    [Fact]
    public void ADiagonalCone_Radius3_HasSixCells_IncludingTheEdgeCells()
    {
        var cells = new ConeArea(3).Cells(TestMap.Open(9, 9), new GridPos(0, 0), new GridPos(1, 1));

        Assert.Equal(
            new[]
            {
                new GridPos(1, 1), new GridPos(2, 1), new GridPos(3, 1),
                new GridPos(1, 2), new GridPos(2, 2),
                new GridPos(1, 3),
            },
            cells);
    }

    [Theory]
    [InlineData(6, 1, 0, 20, 6)] // straight radius 6: reaches 6 cells out
    [InlineData(6, 1, 1, 18, 4)] // diagonal radius 6: reaches 4 diagonal steps
    public void ConeReach_FollowsTheOctagonalDistance(int radius, int ux, int uy, int count, int reach)
    {
        var caster = new GridPos(7, 7);
        var cells = new ConeArea(radius).Cells(TestMap.Open(15, 15), caster, caster.Offset(ux, uy));

        Assert.Equal(count, cells.Count);
        Assert.Contains(caster.Offset(ux * reach, uy * reach), cells);
        Assert.DoesNotContain(caster.Offset(ux * (reach + 1), uy * (reach + 1)), cells);
        Assert.DoesNotContain(caster, cells);
        Assert.All(cells, c => Assert.True(Octagonal.Distance(caster, c) <= radius));
    }

    [Fact]
    public void AWall_ShieldsTheCellsBehindIt()
    {
        var map = TestMap.Parse(".....", ".....", "A.#..", ".....", ".....").Map;

        var cells = new ConeArea(3).Cells(map, new GridPos(0, 2), new GridPos(1, 2));

        Assert.DoesNotContain(new GridPos(3, 2), cells); // straight behind the wall
        Assert.Contains(new GridPos(2, 1), cells);
        Assert.Contains(new GridPos(3, 1), cells);
        Assert.Contains(new GridPos(3, 3), cells);
    }

    // ---- Flashpoint

    [Fact]
    public void Flashpoint_CostsFiveHeat_SoItNeedsFive()
    {
        var stoke = TestContent.Stoke(4);
        var battle = Started(["A...b"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Thermalist(stoke, TestContent.Flashpoint), P), ('b', TestContent.Dummy(hp: 30), E));
        battle.Use('A', stoke, 'A');

        Assert.Equal(ValidationReason.NotEnoughResources, battle.Use('A', TestContent.Flashpoint, 'b').Reason);
    }

    [Fact]
    public void Flashpoint_RollsAgainstEveryUnit_AlliesToo_AndCostsAFlat5Heat()
    {
        var warm = TestContent.Stoke(5);
        var battle = Started(["A...bcd"], new FixedDiceRoller(20, 15, 10, 5, 15, 2, 2, 2),
            ('A', TestContent.Thermalist(warm, TestContent.Flashpoint), P), ('b', TestContent.Dummy(hp: 30), E),
            ('c', TestContent.Dummy(hp: 30, defense: 30), E), ('d', TestContent.Dummy(hp: 30), P));
        battle.Use('A', warm, 'A');

        var result = battle.Use('A', TestContent.Flashpoint, 'c'); // one d20 (15): b hit, c (Defense 30) missed, ally d hit

        Assert.True(result.IsAccepted);
        Assert.Equal(3, result.Events.OfType<AttackRolled>().Count()); // harmful areas roll against allies (Rulebook §2.4)
        Assert.Equal((22, 30, 22), (battle.UnitOf('b').Hp, battle.UnitOf('c').Hp, battle.UnitOf('d').Hp));
        Assert.Equal((true, false, true), (battle.UnitOf('b').HasCondition("scorched"),
            battle.UnitOf('c').HasCondition("scorched"), battle.UnitOf('d').HasCondition("scorched")));
        Assert.Equal(5 - 5, battle.UnitOf('A').Heat.Value); // three units caught, still 5
        Assert.Equal(10 - 3, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void PreviewArea_ListsEveryUnitReached_AlliesRolledToo_WithTheSingleTargetOdds()
    {
        var warm = TestContent.Stoke(5);
        var battle = Started(["A...bcd"], new FixedDiceRoller(20, 15, 10, 5),
            ('A', TestContent.Thermalist(warm, TestContent.Flashpoint), P), ('b', TestContent.Dummy(hp: 30), E),
            ('c', TestContent.Dummy(hp: 30), E), ('d', TestContent.Dummy(hp: 30), P));
        battle.Use('A', warm, 'A');
        var at = battle.UnitOf('c').Position;

        var area = battle.Engine.PreviewArea(Id('A'), TestContent.Flashpoint.Id, at);
        var single = battle.Engine.PreviewAbility(Id('A'), TestContent.Flashpoint.Id, at);

        Assert.Equal([Id('b'), Id('c'), Id('d')], area.Units.Select(u => u.Unit));
        Assert.All(area.Units, u => Assert.True(u.Rolled)); // harmful areas roll against allies (Rulebook §2.4)
        Assert.All(area.Units, u => Assert.Equal((single.HitChance, single.GrazeChance), (u.HitChance, u.GrazeChance)));
        Assert.Equal((single.MinDamage, single.MaxDamage), (area.MinDamage, area.MaxDamage));
        Assert.Empty(battle.Engine.PreviewArea(Id('A'), warm.Id, battle.UnitOf('A').Position).Units); // no area
    }

    [Fact]
    public void AnArea_RollsOneAttackDie_JudgedAgainstEachDefense_AndItsDamageOnce_AGrazeHalves()
    {
        // one d20 (15) and one 3d6 roll (2, 2, 2) for everyone: b (Defense 12) hit 6 + 2, c (17) grazed (6 + 2) / 2,
        // d (30) missed
        var warm = TestContent.Stoke(5);
        var battle = Started(["A...bcd"], new FixedDiceRoller(20, 15, 10, 5, 15, 2, 2, 2),
            ('A', TestContent.Thermalist(warm, TestContent.Flashpoint), P), ('b', TestContent.Dummy(hp: 30), E),
            ('c', TestContent.Dummy(hp: 30, defense: 17), E), ('d', TestContent.Dummy(hp: 30, defense: 30), E));
        battle.Use('A', warm, 'A');

        var result = battle.Use('A', TestContent.Flashpoint, 'c');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(3, result.Events.OfType<AttackRolled>().Count());
        var events = result.Events.ToList();
        var lastAttack = events.FindLastIndex(e => e is AttackRolled);
        Assert.True(lastAttack < events.FindIndex(e => e is DiceRolled { Purpose: RollPurpose.Damage })); // attacks first
        Assert.All(result.Events.OfType<AttackRolled>(), a => Assert.Equal(15, a.NaturalRoll));
        var rolls = result.Events.OfType<DiceRolled>().Where(d => d.Purpose is RollPurpose.Attack or RollPurpose.Damage).ToList();
        Assert.All(rolls, d => Assert.True(d.Shared));
        Assert.Equal( // shown once each: the d20, then the damage; the rest are repeats
            [RollPurpose.Attack, RollPurpose.Damage], rolls.Where(d => !d.Repeat).Select(d => d.Purpose));
        Assert.Equal((30 - 8, 30 - 4, 30), (battle.UnitOf('b').Hp, battle.UnitOf('c').Hp, battle.UnitOf('d').Hp));
    }

    // ---- Endothermic Cone

    [Fact]
    public void EndothermicCone_HitsAndChillsTheUnitsInTheCone_AndGainsTwoHeatPlusOneEach()
    {
        var battle = Started(["....", "Ab..", ".e.c"], new FixedDiceRoller(20, 15, 10, 5, 15, 3),
            ('A', TestContent.Thermalist(TestContent.EndothermicCone), P), ('b', TestContent.Dummy(hp: 30), E),
            ('c', TestContent.Dummy(hp: 30), E), ('e', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('A', TestContent.EndothermicCone, 'b'); // b (1,1) and c (3,2) are in it; e (1,2) isn't

        Assert.True(result.IsAccepted);
        Assert.Equal((25, 25, 30), (battle.UnitOf('b').Hp, battle.UnitOf('c').Hp, battle.UnitOf('e').Hp)); // 1d6 3 + 2
        Assert.True(battle.UnitOf('b').HasCondition("chilled") && battle.UnitOf('c').HasCondition("chilled"));
        Assert.Equal((2 + 2, 10 - 3), (battle.UnitOf('A').Heat.Value, battle.UnitOf('A').Mana.Value));
        Assert.Empty(result.Events.OfType<ReactionUsed>()); // an area isn't a melee blow
    }

    // ---- AI

    [Fact]
    public void CasterBrain_FireballsAClusterOfEnemies()
    {
        var warm = TestContent.Stoke(5);
        var battle = Started(["A....bc"], new FixedDiceRoller(20, 10, 1),
            ('A', TestContent.Thermalist(warm, TestContent.Flashpoint), P), ('b', TestContent.Dummy(hp: 30), E),
            ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', warm, 'A');

        var command = new CasterBrain().ChooseNext(new AiContext(battle.Engine));

        Assert.Equal(new UseAbilityCommand(Id('A'), TestContent.Flashpoint.Id, new GridPos(5, 0)), command);
    }

    [Fact]
    public void CasterBrain_Flashpoint_BoilsTheWaterUnderAnEnemy_NotTheEmptyWetCells()
    {
        var warm = TestContent.Stoke(5);
        var battle = Started(["A....b.", "....,,."], new FixedDiceRoller(20, 10),
            ('A', TestContent.Thermalist(warm, TestContent.Flashpoint), P), ('b', TestContent.Dummy(hp: 30), E));
        battle.Use('A', warm, 'A');
        battle.Use('A', warm, 'A'); // at its Heat maximum: Stoke is worth nothing to the brain
        battle.EndTurn('A');
        battle.Move('b', new GridPos(5, 1)); // onto the water
        battle.EndTurn('b');

        var command = Assert.IsType<UseAbilityCommand>(new CasterBrain().ChooseNext(new AiContext(battle.Engine)));

        Assert.Equal(TestContent.Flashpoint.Id, command.Ability);
        Assert.Equal([new GridPos(5, 1)], command.Chosen);
    }

    [Fact]
    public void CasterBrain_NeverCatchesAnAllyInItsArea()
    {
        var warm = TestContent.Stoke(5);
        var battle = Started(["A...DbF"], new FixedDiceRoller(20, 15, 10, 5),
            ('A', TestContent.Thermalist(warm, TestContent.Flashpoint), P), ('D', TestContent.Dummy(hp: 30), P),
            ('b', TestContent.Dummy(hp: 30), E), ('F', TestContent.Dummy(hp: 30), P));
        battle.Use('A', warm, 'A');

        var command = new CasterBrain().ChooseNext(new AiContext(battle.Engine));

        Assert.False(command is UseAbilityCommand { Ability.Value: "flashpoint" }, $"cast {command}");
    }
}
