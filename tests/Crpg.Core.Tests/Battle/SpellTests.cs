using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Push, Thermal Bolt and Ice Grasp (Rulebook §9, §20).</summary>
public sealed class SpellTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static UnitDefinition Target(int mass = 2, int hp = 12, int ac = 12) =>
        TestContent.Dummy(hp: hp, ac: ac) with { Mass = mass };

    /// <summary>
    /// Lab mage 'A' (mass <paramref name="casterMass"/>; Push needs no kinetic, no thermal consequence) acts first against
    /// enemy 'c'; rolls follow initiative.
    /// </summary>
    private static TestBattle Cast(string[] rows, int casterMass, int targetMass, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('A', TestContent.LabArcwright(mass: casterMass), P), ('c', Target(targetMass), E));

    private static UnitPushed Pushed(CommandResult result, char unit) =>
        result.Events.OfType<UnitPushed>().Single(p => p.Unit == Id(unit));

    [Fact]
    public void Push_HeavierCaster_PushesTheTarget4Cells_NoDamage()
    {
        var battle = Cast(["Ac......"], 3, 2, 15);

        var result = battle.Use('A', TestContent.Push, 'c');

        Assert.Equal(
            [
                "AbilityUsed { User = A, Ability = push, Target = (1, 0), VisualId = push }",
                "ResourceChanged { Unit = A, Pool = Mana, Before = 10, After = 9, Cause = Cost, Delta = -1 }",
                "DiceRolled A → c Attack [d20 15] +0 = 15 vs 12 hit",
                "AttackRolled { Attacker = A, Target = c, NaturalRoll = 15, Total = 15, TargetDefense = 12, Outcome = Hit, Delivery = Melee, Hit = True, Critical = False, Graze = False }",
                "UnitPushed c [(1, 0) (2, 0) (3, 0) (4, 0) (5, 0)] early False by -",
            ],
            result.Events.Select(EventText.Describe));
        Assert.Equal(new GridPos(5, 0), battle.UnitOf('c').Position);
        Assert.Equal(new GridPos(0, 0), battle.UnitOf('A').Position);
        Assert.Equal(12, battle.UnitOf('c').Hp);
        Assert.Equal(0, battle.UnitOf('c').Kinetic.Value); // forced movement gives no kinetic
    }

    [Theory]
    [InlineData("Ac.#....", 1)]
    [InlineData("Ac...#..", 3)]
    public void Push_IntoAWall_StopsEarly_AndTakesTheSameRollPlusMight(string row, int moved)
    {
        var battle = Cast([row], 3, 2, 15, 3, 5);

        var result = battle.Use('A', TestContent.Push, 'c');

        var pushed = Pushed(result, 'c');
        Assert.Equal(moved, pushed.CellsMoved);
        Assert.True(pushed.StoppedEarly);
        Assert.Null(pushed.BlockedBy);
        Assert.Contains(new DamageDealt(Id('c'), 10, Crpg.Core.Abilities.DamageType.Physical, 2), result.Events);
        Assert.Equal(2, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void Push_IntoAUnit_SplitsOneRoll_HalfRoundedUpEach_NoChainPush()
    {
        var battle = Started(["Ac.d..."], new FixedDiceRoller(20, 1, 1, 15, 3, 4),
            ('A', TestContent.LabArcwright(mass: 3), P), ('c', Target(), E), ('d', Target(), E));

        var result = battle.Use('A', TestContent.Push, 'c');

        var pushed = Pushed(result, 'c');
        Assert.Equal(1, pushed.CellsMoved);
        Assert.Equal(Id('d'), pushed.BlockedBy);
        Assert.Equal(7, battle.UnitOf('c').Hp);
        Assert.Equal(7, battle.UnitOf('d').Hp);
        Assert.Equal(new GridPos(3, 0), battle.UnitOf('d').Position);
        Assert.Single(result.Events.OfType<UnitPushed>());
    }

    [Fact]
    public void Push_EqualMass_TargetMoves2_ThenCasterSlidesBack2()
    {
        var battle = Cast(["..Ac...."], 2, 2, 15);

        var result = battle.Use('A', TestContent.Push, 'c');

        var pushes = result.Events.OfType<UnitPushed>().ToList();
        Assert.Equal([Id('c'), Id('A')], pushes.Select(p => p.Unit));
        Assert.Equal(new GridPos(5, 0), battle.UnitOf('c').Position);
        Assert.Equal(new GridPos(0, 0), battle.UnitOf('A').Position);
        Assert.All(pushes, p => Assert.False(p.StoppedEarly));
        Assert.Equal(0, battle.UnitOf('A').Kinetic.Value);
    }

    [Fact]
    public void Push_LighterCaster_OnlyTheCasterMoves_AndNeverTakesDamage()
    {
        var battle = Cast(["..Ac."], 2, 3, 15);

        var result = battle.Use('A', TestContent.Push, 'c');

        var pushed = Assert.Single(result.Events.OfType<UnitPushed>());
        Assert.Equal(Id('A'), pushed.Unit);
        Assert.Equal(2, pushed.CellsMoved);
        Assert.True(pushed.StoppedEarly); // map edge
        Assert.Equal(new GridPos(0, 0), battle.UnitOf('A').Position);
        Assert.Equal(new GridPos(3, 0), battle.UnitOf('c').Position);
        Assert.DoesNotContain(result.Events, e => e is DamageDealt);
        Assert.Equal(20, battle.UnitOf('A').Hp);
    }

    [Fact]
    public void Push_LighterCaster_FullSlide_Is4Cells()
    {
        var battle = Cast(["#.....Ac"], 2, 3, 15);

        battle.Use('A', TestContent.Push, 'c');

        Assert.Equal(new GridPos(2, 0), battle.UnitOf('A').Position);
    }

    [Fact]
    public void Push_Diagonal_WorksLikeStraight()
    {
        var battle = Cast(["A.....", ".c....", "......", "......", "......", "......"], 3, 2, 15);

        battle.Use('A', TestContent.Push, 'c');

        Assert.Equal(new GridPos(5, 5), battle.UnitOf('c').Position);
    }

    [Fact]
    public void Push_Diagonal_StopsAtABlockedCorner()
    {
        var battle = Cast(["A.....", ".c....", "...#..", "......", "......", "......"], 3, 2, 15, 1, 1);

        var result = battle.Use('A', TestContent.Push, 'c');

        Assert.Equal(new GridPos(2, 2), battle.UnitOf('c').Position);
        Assert.True(Pushed(result, 'c').StoppedEarly);
        Assert.Equal(8, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void Push_IntoAChasm_StopsBeforeIt()
    {
        var battle = Cast(["Ac~..."], 3, 2, 15, 2, 2);

        var result = battle.Use('A', TestContent.Push, 'c');

        Assert.Equal(0, Pushed(result, 'c').CellsMoved);
        Assert.Equal(new GridPos(1, 0), battle.UnitOf('c').Position);
        Assert.Equal(6, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void Push_Miss_PaysTheCost_NobodyMoves()
    {
        var battle = Cast(["..Ac...."], 2, 2, 5);

        var result = battle.Use('A', TestContent.Push, 'c');

        Assert.DoesNotContain(result.Events, e => e is UnitPushed);
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
        Assert.Equal(new GridPos(3, 0), battle.UnitOf('c').Position);
    }

    [Fact]
    public void Push_OnAnAlly_DoesNotRoll()
    {
        var dice = new FixedDiceRoller(20, 1, 1);
        var battle = Started([".AB.....", "........", "c......."], dice,
            ('A', TestContent.LabArcwright(mass: 3), P), ('B', Target(), P), ('c', Target(), E));

        var result = battle.Use('A', TestContent.Push, 'B');

        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(new GridPos(6, 0), battle.UnitOf('B').Position);
        Assert.Equal(0, dice.Remaining);
    }

    [Fact]
    public void Push_CollisionCanDefeat_AndEndTheBattle()
    {
        var battle = Started(["Ac#"], new FixedDiceRoller(20, 1, 15, 6, 6),
            ('A', TestContent.LabArcwright(mass: 3), P), ('c', Target(hp: 5), E));

        var result = battle.Use('A', TestContent.Push, 'c');

        Assert.Contains(new UnitDefeated(Id('c')), result.Events);
        Assert.Contains(new BattleEnded(P), result.Events);
    }

    [Fact]
    public void Push_CriticalIntoAWall_RollsTheCollisionDiceTwice()
    {
        var dice = new FixedDiceRoller(20, 1, 20, 3, 4, 5, 6);
        var battle = Started(["Ac#"], dice, ('A', TestContent.LabArcwright(mass: 3), P), ('c', Target(hp: 30), E));

        battle.Use('A', TestContent.Push, 'c');

        Assert.Equal(30 - 20, battle.UnitOf('c').Hp); // 2d6 → 4d6, + Might 2
        Assert.Equal(0, dice.Remaining);
    }

    /// <summary>The real Arcwright (thermal consequence on) against enemy 'c'.</summary>
    private static TestBattle Thermal(string[] rows, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]), ('A', TestContent.Arcwright(), P), ('c', Target(), E));

    [Fact]
    public void ThermalBolt_Hit_DamagesAndHeatsTheTarget_ThenCoolsTheCaster()
    {
        var battle = Thermal(["A...c"], 15, 3);

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal(
            [
                "AbilityUsed { User = A, Ability = thermal_bolt, Target = (4, 0), VisualId = thermal_bolt }",
                "ResourceChanged { Unit = A, Pool = Mana, Before = 10, After = 8, Cause = Cost, Delta = -2 }",
                "DiceRolled A → c Attack [d20 15] +0 = 15 vs 12 hit",
                "AttackRolled { Attacker = A, Target = c, NaturalRoll = 15, Total = 15, TargetDefense = 12, Outcome = Hit, Delivery = Ranged, Hit = True, Critical = False, Graze = False }",
                "DiceRolled A → c Damage [d6 3] +2 = 5 Physical",
                "DamageDealt { Target = c, Amount = 5, Type = Physical, HpAfter = 7 }",
                "ResourceChanged { Unit = c, Pool = Thermal, Before = 0, After = 2, Cause = Transfer, Delta = 2 }",
                "ResourceChanged { Unit = A, Pool = Thermal, Before = 0, After = -2, Cause = Consequence, Delta = -2 }",
            ],
            result.Events.Select(EventText.Describe));
    }

    [Fact]
    public void ThermalBolt_Miss_PaysTheCost_TargetUnchanged_CasterStillCools()
    {
        var battle = Thermal(["A...c"], 7); // 7 vs Defense 12: five short, a miss (11 would graze)

        battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal(-2, battle.UnitOf('A').Thermal.Value);
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
        Assert.Equal(0, battle.UnitOf('c').Thermal.Value);
        Assert.Equal(12, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void IceGrasp_Hit_Deals2d6_ChillsTheTarget_WarmsTheCaster()
    {
        var battle = Thermal(["Ac"], 12, 2, 3);

        var result = battle.Use('A', TestContent.IceGrasp, 'c');

        Assert.Equal(Crpg.Core.Abilities.Delivery.Melee, Assert.Single(result.Events.OfType<AttackRolled>()).Delivery);
        Assert.Equal(12 - (2 + 3 + 2), battle.UnitOf('c').Hp); // 2d6 + Might 2
        Assert.Equal(-2, battle.UnitOf('c').Thermal.Value);
        Assert.Equal(2, battle.UnitOf('A').Thermal.Value);
    }

    [Fact]
    public void IceGrasp_OnlyReachesAdjacentUnits()
    {
        var battle = Thermal(["A.c"]);

        Assert.Equal(
            Crpg.Core.Battle.Validation.ValidationReason.OutOfRange, battle.Use('A', TestContent.IceGrasp, 'c').Reason);
    }

    [Fact]
    public void ThermalBolt_Defeat_ComesAfterDamageAndHeat()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 6),
            ('A', TestContent.LabArcwright(), P), ('c', Target(hp: 4), E));

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal(
            [typeof(AbilityUsed), typeof(ResourceChanged), typeof(DiceRolled), typeof(AttackRolled), typeof(DiceRolled),
                typeof(DamageDealt), typeof(ResourceChanged), typeof(UnitDefeated), typeof(BattleEnded)],
            result.Events.Select(e => e.GetType()));
    }

    [Theory]
    [InlineData(12, 12, true)]
    [InlineData(11, 12, false)]
    [InlineData(20, 25, true)]
    [InlineData(1, 2, false)]
    public void SpellRoll_IsAPlainD20_AgainstAc(int natural, int ac, bool hit)
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, natural, 1, 1),
            ('A', TestContent.LabArcwright(), P), ('c', Target(hp: 30, ac: ac), E));

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        var roll = Assert.Single(result.Events.OfType<AttackRolled>());
        Assert.Equal((natural, hit), (roll.Total, roll.Hit));
    }

    [Fact]
    public void ThermalBolt_Critical_RollsTheDamageDiceTwice_BonusOnce()
    {
        var dice = new FixedDiceRoller(20, 1, 20, 3, 4);
        var battle = Started(["A...c"], dice, ('A', TestContent.LabArcwright(), P), ('c', Target(hp: 30), E));

        battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal(30 - 9, battle.UnitOf('c').Hp); // 1d6+2 → 2d6+2 = 3 + 4 + 2
        Assert.Equal(0, dice.Remaining);
    }

    [Fact]
    public void Spells_RequireLineOfSight_ForBolts()
    {
        var battle = Cast(["A.#.c"], 2, 2);

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal(Crpg.Core.Battle.Validation.ValidationReason.NoLineOfSight, result.Reason);
    }
}
