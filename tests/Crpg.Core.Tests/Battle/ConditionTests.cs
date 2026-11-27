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
        Magic = MagicRules.Default with { ThermalMin = -5, ThermalMax = 5, ThermalDecayPerTurn = 0 },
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
                "DiceRolled A → c Damage [d6 3] +2 = 5 Fire",
                "DamageDealt { Target = c, Amount = 5, Type = Fire, HpAfter = 20 }",
                "ResourceChanged { Unit = c, Pool = Thermal, Before = 3, After = 5, Cause = Transfer, Delta = 2 }",
                "ResourceChanged { Unit = c, Pool = Thermal, Before = 5, After = 0, Cause = Overload, Delta = -5 }",
                "ConditionApplied { Unit = c, ConditionId = overheated, Name = Overheated, Turns = 2, Clock = c, Stacks = 1 }",
                "DiceRolled c OverloadDamage [d4 3] +0 = 3 Fire",
                "DamageDealt { Target = c, Amount = 3, Type = Fire, HpAfter = 17 }",
            ],
            result.Events.Skip(4).Select(EventText.Describe));
    }

    [Fact]
    public void IceGrasp_PastTheMinimum_GivesFrostbite()
    {
        // Ice Grasp is melee (touch) and rolls 1d8: one damage die per hit; −3 twice passes −5.
        var battle = Duel(["Ac"], 15, 3, 15, 3, 1);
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
                Magic = Tight.Magic with { ThermalMax = 3 },
            },
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));

        battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal(3, battle.UnitOf('c').Thermal.Value);
        Assert.Empty(battle.UnitOf('c').Conditions);
    }

    [Fact]
    public void Frostbite_PreviewShowsTheDowngradedChances()
    {
        var battle = Duel(["Ac"], 15, 3, 15, 3, 1); // two Ice Grasps: c gets Frostbite
        battle.Use('A', TestContent.IceGrasp, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.Use('A', TestContent.IceGrasp, 'c');
        battle.EndTurn('A');

        var strike = battle.Engine.PreviewAbility(Id('c'), TestContent.Strike.Id, battle.UnitOf('A').Position);

        // d20 + 0 vs 12: naturals 12–19 Hit and 20 Crits — downgraded, only 20 still Hits, 12–19 Graze
        Assert.Equal((0.05, 0.40), (strike.HitChance, Math.Round(strike.GrazeChance, 2)));
    }

    [Fact]
    public void Frostbite_DowngradesTheHoldersWeaponHit_ToAGraze()
    {
        var battle = Duel(["Ac"], 15, 3, 15, 3, 1, 15, 4);
        battle.Use('A', TestContent.IceGrasp, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.Use('A', TestContent.IceGrasp, 'c');
        battle.EndTurn('A');

        var strike = battle.Use('c', TestContent.Strike, 'A'); // 15 vs 12: a Hit, one tier down

        Assert.Equal(RollOutcome.Graze, strike.Events.OfType<AttackRolled>().Single().Outcome);
        Assert.Contains(strike.Events, e => e is DamageDealt { Amount: 3 }); // 1d6 = 4 + 2 = 6 → 3
    }

    [Fact]
    public void Overheated_LeavesPhysicalAttacksAlone()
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
    public void Overheated_MeleeHit_DealsFullDamage()
    {
        var battle = Started(["A.c."], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 1, 15, 4), Tight,
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.ThermalBolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.Use('A', TestContent.ThermalBolt, 'c');
        battle.EndTurn('A');
        battle.Move('c', new GridPos(1, 0)); // bolts are ranged (2+): the fight starts 2 cells apart

        var strike = battle.Use('c', TestContent.Strike, 'A'); // physical: not downgraded, 1d6+2 = 6

        Assert.Contains(strike.Events, e => e is DamageDealt { Amount: 6 });
        Assert.Equal(14, battle.UnitOf('A').Hp);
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

    private static ActiveCondition[] Holding(params ConditionDefinition[] conditions) =>
        conditions.Select(c => new ActiveCondition(c, c.DurationTurns, false)).ToArray();

    [Fact]
    public void Catalog_HasEveryRulebookCondition()
    {
        var ids = ConditionCatalog.Default.All.Select(c => c.Id).ToList();

        Assert.Equal(24, ids.Distinct().Count()); // Rulebook §7 (Blind twice: steam's and Overglow's 1-turn one)
        Assert.Contains("corruption", ids);
        Assert.Equal("buoyant", ConditionCatalog.Default.Heavy.Cancels);
        Assert.Equal("heavy", ConditionCatalog.Default.Buoyant.Cancels);
    }

    [Fact]
    public void StrideConditions_HalveAddOrStop()
    {
        var c = ConditionCatalog.Default;

        Assert.Equal(3, ConditionRules.ModifyStride(Holding(c.Heavy), 6));
        Assert.Equal(8, ConditionRules.ModifyStride(Holding(c.Buoyant), 6));
        Assert.Equal(0, ConditionRules.ModifyStride(Holding(c.Pinned), 6));
        Assert.Equal(0, ConditionRules.ModifyStride(Holding(c.Levitated, c.Buoyant), 6));
    }

    [Fact]
    public void DefenseAndAttackConditions_BonusesDontStack_PenaltiesDo()
    {
        var c = ConditionCatalog.Default;
        var held = Holding(c.Stoneskin, c.CryoShell, c.Corroded);

        Assert.Equal(2, ConditionRules.DefenseBonus(held, Delivery.Melee)); // Stoneskin and Cryo Shell: +2, once
        Assert.Equal(2, ConditionRules.DefenseBonus(held, Delivery.Ranged)); // Stoneskin covers every attack
        Assert.Equal(-2, ConditionRules.DefensePenalty(held, Delivery.Ranged)); // Corroded
        Assert.Equal(-2, ConditionRules.AttackRollBonus(Holding(c.Dazzled)));
    }

    [Fact]
    public void Overheated_And_Frostbite_DowngradeOppositeDamageKinds()
    {
        var c = ConditionCatalog.Default;

        Assert.True(ConditionRules.DowngradesAttack(Holding(c.Overheated), physicalDamage: false));
        Assert.False(ConditionRules.DowngradesAttack(Holding(c.Overheated), physicalDamage: true));
        Assert.True(ConditionRules.DowngradesAttack(Holding(c.Frostbite), physicalDamage: true));
        Assert.False(ConditionRules.DowngradesAttack(Holding(c.Frostbite), physicalDamage: false));
    }

    [Fact]
    public void Corruption_CountsItsStacks()
    {
        var corruption = new ActiveCondition(ConditionCatalog.Default.Corruption, 0, false) { Stacks = 3 };

        Assert.Equal(3, ConditionRules.Corruption([corruption]));
        Assert.True(corruption.Definition.UntilCombatEnds);
    }

    [Fact]
    public void AConditionCausedByAnEnemy_CountsTheBearersTurns()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3, 1), Tight with
            {
                Magic = Tight.Magic with { ThermalMax = 1 },
            },
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));
        var bolt = battle.Use('A', TestContent.ThermalBolt, 'c'); // overload: Overheated, on c's clock

        Assert.Contains(bolt.Events, e => e is ConditionApplied { ConditionId: "overheated", Clock.Value: "c" });
        battle.EndTurn('A'); // the caster's turn doesn't count it down
        Assert.Equal(2, battle.UnitOf('c').Conditions.Single().TurnsLeft);
        battle.EndTurn('c');
        Assert.Equal(1, battle.UnitOf('c').Conditions.Single().TurnsLeft);
    }
}
