using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Thermal overload (Overheated / Frostbite) and the generic condition rules (Rulebook §9.5, §7).</summary>
public sealed class ConditionTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>Limits ±3 and no thermal decay: a second bolt on the same target (2 → 4) passes the limit.</summary>
    private static readonly RulesConfig Tight = RulesConfig.Default with
    {
        Magic = MagicRules.Default with { ThermalMin = -3, ThermalMax = 3, ThermalDecayPerTurn = 0 },
    };

    /// <summary>
    /// Lab mage 'A' (no thermal consequence on itself) acts first against dummy 'c' (Strike + Bow, 30 HP).
    /// <paramref name="rolls"/> follow initiative.
    /// </summary>
    private static TestBattle Duel(string[] rows, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]), Tight,
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));

    /// <summary>Two hitting bolts (d20 15, damage die 3) with c passing its turn in between; the second overloads.</summary>
    private static (TestBattle Battle, CommandResult Second) Overload(AbilityDefinition bolt, string[] rows, int overloadRoll)
    {
        var battle = Duel(rows, 15, 3, 15, 3, overloadRoll);
        battle.Use('A', bolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        return (battle, battle.Use('A', bolt, 'c'));
    }

    [Fact]
    public void ThermalBolt_PastTheMaximum_ResetsTo0_Overheats_AndDeals1d4()
    {
        var (battle, result) = Overload(TestContent.ThermalBolt, ["A...c"], 3);

        var target = battle.UnitOf('c');
        Assert.Equal(0, target.Thermal.Value);
        Assert.True(target.HasCondition("overheated"));
        Assert.Equal(30 - 5 - 5 - 3, target.Hp);
        Assert.Equal(
            [
                "DiceRolled A → c Damage [d6 3] +2 = 5 Physical",
                "DamageDealt { Target = c, Amount = 5, Type = Physical, HpAfter = 20 }",
                "ResourceChanged { Unit = c, Pool = Thermal, Before = 2, After = 0, Cause = Overload, Delta = -2 }",
                "ConditionApplied { Unit = c, ConditionId = overheated, Name = Overheated, Turns = 2 }",
                "DiceRolled c OverloadDamage [d4 3] +0 = 3 Fire",
                "DamageDealt { Target = c, Amount = 3, Type = Fire, HpAfter = 17 }",
            ],
            result.Events.Skip(4).Select(EventText.Describe));
    }

    [Fact]
    public void IceGrasp_PastTheMinimum_GivesFrostbite()
    {
        // Ice Grasp is melee (touch) and rolls 2d6: two damage dice per hit.
        var battle = Duel(["Ac"], 15, 3, 3, 15, 3, 3, 1);
        battle.Use('A', TestContent.IceGrasp, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.Use('A', TestContent.IceGrasp, 'c');

        Assert.True(battle.UnitOf('c').HasCondition("frostbite"));
        Assert.False(battle.UnitOf('c').HasCondition("overheated"));
        Assert.Equal(0, battle.UnitOf('c').Thermal.Value);
    }

    [Fact]
    public void ReachingTheLimit_IsNotPassingIt()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3), Tight with
            {
                Magic = Tight.Magic with { ThermalMax = 2 },
            },
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));

        battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal(2, battle.UnitOf('c').Thermal.Value);
        Assert.Empty(battle.UnitOf('c').Conditions);
    }

    [Fact]
    public void Overheated_PreviewShowsHalvedMeleeDamage_RoundedUp()
    {
        var (battle, _) = Overload(TestContent.ThermalBolt, ["A.c."], 1);
        battle.EndTurn('A');

        var strike = battle.Engine.PreviewAbility(Id('c'), TestContent.Strike.Id, battle.UnitOf('A').Position);

        Assert.Equal((2, 4), (strike.MinDamage, strike.MaxDamage)); // 1d6+2 = 3..8 halved, rounded up
    }

    [Fact]
    public void Overheated_HalvesMeleeAttack_ButNotRanged()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 1, 15, 6), Tight,
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.ThermalBolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.Use('A', TestContent.ThermalBolt, 'c'); // overload (d4 = 1)
        battle.EndTurn('A');

        var bow = battle.Engine.PreviewAbility(Id('c'), TestContent.Bow.Id, battle.UnitOf('A').Position);
        var shot = battle.Use('c', TestContent.Bow, 'A'); // d20 15 hits Defense 12, 1d6 = 6, not halved

        Assert.Equal((1, 6), (bow.MinDamage, bow.MaxDamage));
        Assert.Contains(shot.Events, e => e is DamageDealt { Amount: 6 });
    }

    [Fact]
    public void Overheated_MeleeHit_DealsHalf()
    {
        var battle = Started(["A.c."], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 1, 15, 4), Tight,
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.ThermalBolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.Use('A', TestContent.ThermalBolt, 'c');
        battle.EndTurn('A');
        battle.Move('c', new GridPos(1, 0)); // bolts are ranged (2+): the fight starts 2 cells apart

        var strike = battle.Use('c', TestContent.Strike, 'A'); // 1d6+2 = 6 → 3

        Assert.Contains(strike.Events, e => e is DamageDealt { Amount: 3 });
        Assert.Equal(17, battle.UnitOf('A').Hp);
    }

    [Fact]
    public void Condition_LastsTwoOfTheUnitsOwnFutureTurns()
    {
        var (battle, _) = Overload(TestContent.ThermalBolt, ["A...c"], 1);
        battle.EndTurn('A');

        var first = battle.EndTurn('c');
        Assert.True(battle.UnitOf('c').HasCondition("overheated"));
        Assert.Equal(1, battle.UnitOf('c').Conditions[0].TurnsLeft);
        Assert.DoesNotContain(first.Events, e => e is ConditionRemoved);

        battle.EndTurn('A');
        var second = battle.EndTurn('c');

        Assert.False(battle.UnitOf('c').HasCondition("overheated"));
        var removed = Assert.Single(second.Events.OfType<ConditionRemoved>());
        Assert.Equal(new ConditionRemoved(Id('c'), "overheated", "Overheated"), removed);
        Assert.True(
            second.Events.ToList().IndexOf(removed) < second.Events.ToList().FindIndex(e => e is TurnEnded));
    }

    [Fact]
    public void OverloadDamage_CanDefeat()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 4), Tight,
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 14), E));
        battle.Use('A', TestContent.ThermalBolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');

        var result = battle.Use('A', TestContent.ThermalBolt, 'c'); // 14 - 5 - 5 - 4 = 0

        Assert.Contains(new UnitDefeated(Id('c')), result.Events);
        Assert.Contains(new BattleEnded(P), result.Events);
    }

    [Theory]
    [InlineData(6, 3)]
    [InlineData(5, 3)]
    [InlineData(1, 1)]
    public void DamageDealtModifier_Half_RoundsUp(int damage, int expected)
    {
        var half = new DamageDealtModifier(Delivery.Melee, 1, 2);
        var condition = new ConditionDefinition("x", "X", "", 2, [half]);

        Assert.Equal(expected, half.Apply(damage));
        Assert.Equal(expected, ConditionRules.ModifyDamageDealt(
            [new ActiveCondition(condition, 2, false)], Delivery.Melee, damage, 1));
        Assert.Equal(damage, ConditionRules.ModifyDamageDealt(
            [new ActiveCondition(condition, 2, false)], Delivery.Ranged, damage, 1));
    }

    [Fact]
    public void ReapplyingACondition_RefreshesIt_WithoutStacking()
    {
        // Max 1: every Thermal Bolt (+2) on a target at 0 passes the limit.
        var rules = Tight with { Magic = Tight.Magic with { ThermalMax = 1 } };
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3, 1, 15, 3, 1), rules,
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 60), E));
        battle.Use('A', TestContent.ThermalBolt, 'c'); // overheated (2)
        battle.EndTurn('A');
        battle.EndTurn('c'); // 1 left
        Assert.Equal(1, battle.UnitOf('c').Conditions[0].TurnsLeft);

        var again = battle.Use('A', TestContent.ThermalBolt, 'c'); // overheated again → refreshed

        var condition = Assert.Single(battle.UnitOf('c').Conditions);
        Assert.Equal(2, condition.TurnsLeft);
        Assert.Contains(again.Events, e => e is ConditionApplied);
    }
}
