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

/// <summary>Temperature overloads (Overheated / Frostbite) and the generic condition rules (Rulebook §9.6, §7).</summary>
public sealed class ConditionTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>
    /// Lab mage 'A' acts first against dummy 'c' (Strike + Bow, 30 HP). <paramref name="rolls"/> follow initiative.
    /// </summary>
    private static TestBattle Duel(string[] rows, params int[] rolls) =>
        Started(rows, new FixedDiceRoller([20, 1, .. rolls]),
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));

    /// <summary>
    /// Two hitting bolts (d20 15, damage die 3) with c passing its turn in between: the first scorches, the second overloads.
    /// </summary>
    private static (TestBattle Battle, CommandResult Second) Overload(AbilityDefinition bolt, string[] rows, int overloadRoll)
    {
        var battle = Duel(rows, 15, 3, 15, 3, overloadRoll);
        battle.Use('A', bolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        return (battle, battle.Use('A', bolt, 'c'));
    }

    [Fact]
    public void Bolt_OnAScorchedTarget_Overloads_IntoOverheated_AndDeals1d4()
    {
        var (battle, result) = Overload(TestContent.LabBolt, ["A...c"], 3);

        var target = battle.UnitOf('c');
        Assert.False(target.HasCondition("scorched"));
        Assert.True(target.HasCondition("overheated"));
        Assert.Equal(30 - 5 - 5 - 3, target.Hp);
        Assert.Equal(
            [
                "DiceRolled A → c Damage [d6 3] +2 = 5 Fire",
                "DamageDealt { Target = c, Amount = 5, Type = Fire, HpAfter = 20, Adjusted = 0 }",
                "ConditionRemoved { Unit = c, ConditionId = scorched, Name = Scorched }",
                "ConditionApplied { Unit = c, ConditionId = overheated, Name = Overheated, Turns = 2, Clock = c, Stacks = 1 }",
                "DiceRolled c OverloadDamage [d4 3] +0 = 3 Fire",
                "DamageDealt { Target = c, Amount = 3, Type = Fire, HpAfter = 17, Adjusted = 0 }",
            ],
            result.Events.Skip(4).Select(EventText.Describe));
    }

    [Fact]
    public void IceGrasp_OnAChilledTarget_GivesFrostbite()
    {
        // Ice Grasp is melee (touch) and rolls 1d8: one damage die per hit; the second chilling effect overloads.
        var battle = Duel(["Ac"], 15, 3, 15, 3, 1);
        battle.Use('A', TestContent.IceGrasp, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.Use('A', TestContent.IceGrasp, 'c');

        Assert.True(battle.UnitOf('c').HasCondition("frostbite"));
        Assert.False(battle.UnitOf('c').HasCondition("overheated"));
        Assert.False(battle.UnitOf('c').HasCondition("chilled"));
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
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 1, 15, 6),
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.LabBolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.Use('A', TestContent.LabBolt, 'c'); // overload (d4 = 1)
        battle.EndTurn('A');

        var bow = battle.Engine.PreviewAbility(Id('c'), TestContent.Bow.Id, battle.UnitOf('A').Position);
        var shot = battle.Use('c', TestContent.Bow, 'A'); // d20 15 hits Defense 12, 1d6 = 6, not halved

        Assert.Equal((1, 6), (bow.MinDamage, bow.MaxDamage));
        Assert.Contains(shot.Events, e => e is DamageDealt { Amount: 6 });
    }

    [Fact]
    public void Frostbite_LeavesTheHoldersFireSpellsAlone()
    {
        // A grasps enemy mage B twice: Chilled, then an overload (1d4 = 1) into Frostbite. B steps back; its bolt deals
        // Fire, so it still hits. (the second 1: A's unarmed opportunity attack as B steps back misses)
        var battle = Started(["AB.."], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 1, 1, 15, 4),
            ('A', TestContent.LabArcwright(), P), ('B', TestContent.LabArcwright(), E));
        battle.Use('A', TestContent.IceGrasp, 'B');
        battle.EndTurn('A');
        battle.EndTurn('B');
        battle.Use('A', TestContent.IceGrasp, 'B');
        battle.EndTurn('A');
        Assert.True(battle.UnitOf('B').HasCondition("frostbite"));
        battle.Move('B', new GridPos(2, 0));

        var bolt = battle.Use('B', TestContent.LabBolt, 'A');

        Assert.Equal(RollOutcome.Hit, bolt.Events.OfType<AttackRolled>().Single().Outcome);
        Assert.Contains(bolt.Events, e => e is DamageDealt { Amount: 6 }); // 1d6 = 4 + Might 2
    }

    [Fact]
    public void Overheated_DowngradesTheHoldersFireSpells()
    {
        // A heats enemy mage B twice: Scorched, then an overload (1d4 = 1) into Overheated. B's bolt (Fire) is one tier
        // lower: a Hit grazes.
        var battle = Started(["A..B."], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 1, 15, 4),
            ('A', TestContent.LabArcwright(), P), ('B', TestContent.LabArcwright(), E));
        battle.Use('A', TestContent.LabBolt, 'B');
        battle.EndTurn('A');
        battle.EndTurn('B');
        battle.Use('A', TestContent.LabBolt, 'B');
        battle.EndTurn('A');
        Assert.True(battle.UnitOf('B').HasCondition("overheated"));

        var bolt = battle.Use('B', TestContent.LabBolt, 'A'); // 15 + Intellect 0 vs 12: a Hit, downgraded

        Assert.Equal(RollOutcome.Graze, bolt.Events.OfType<AttackRolled>().Single().Outcome);
        Assert.Contains(bolt.Events, e => e is DamageDealt { Amount: 3 }); // 1d6 = 4 + Might 2 = 6 → 3
    }

    [Fact]
    public void Condition_LastsTwoOfTheUnitsOwnFutureTurns()
    {
        var (battle, _) = Overload(TestContent.LabBolt, ["A...c"], 1);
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
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3, 15, 3, 4),
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 14), E));
        battle.Use('A', TestContent.LabBolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');

        var result = battle.Use('A', TestContent.LabBolt, 'c'); // 14 - 5 - 5 - 4 = 0

        Assert.Contains(new UnitDefeated(Id('c')), result.Events);
        Assert.Contains(new BattleEnded(P), result.Events);
    }

    [Fact]
    public void ReapplyingACondition_RefreshesIt_WithoutStacking()
    {
        // a free spell (no roll) makes c Wet; a turn later it makes it Wet again
        var soak = TestContent.Spell(
            "soak", SpellSchool.Atmosphere, Delivery.Melee, 1, 6, TargetRule.Enemy, "1d1",
            new ManaCost(0), new ApplyConditionEffect("wet")) with { Tokens = 0, Attack = AttackAttribute.None };
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Thermalist(soak), P), ('c', TestContent.Dummy(hp: 60), E));
        battle.Use('A', soak, 'c'); // wet (2)
        battle.EndTurn('A');
        battle.EndTurn('c'); // 1 left
        Assert.Equal(1, battle.UnitOf('c').Conditions[0].TurnsLeft);

        var again = battle.Use('A', soak, 'c'); // wet again → refreshed

        var condition = Assert.Single(battle.UnitOf('c').Conditions);
        Assert.Equal(("wet", 2), (condition.Definition.Id, condition.TurnsLeft));
        Assert.Contains(again.Events, e => e is ConditionApplied);
    }

    [Fact]
    public void Wet_GivesElectricVulnerabilityThree_WhileItLasts()
    {
        var soak = TestContent.Spell(
            "soak", SpellSchool.Atmosphere, Delivery.Melee, 1, 6, TargetRule.Enemy, "1d1",
            new ManaCost(0), new ApplyConditionEffect("wet")) with { Tokens = 0, Attack = AttackAttribute.None };
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Thermalist(soak), P), ('c', TestContent.Dummy(hp: 60), E));
        Assert.Equal(0, battle.UnitOf('c').Resistance(DamageType.Electric));

        battle.Use('A', soak, 'c');

        Assert.Equal(-3, battle.UnitOf('c').Resistance(DamageType.Electric)); // Rulebook §7
        Assert.Equal(0, battle.UnitOf('c').Resistance(DamageType.Fire));
    }

    private static ActiveCondition[] Holding(params ConditionDefinition[] conditions) =>
        conditions.Select(c => new ActiveCondition(c, c.DurationTurns, false)).ToArray();

    [Fact]
    public void Catalog_HasEveryRulebookCondition()
    {
        var ids = ConditionCatalog.Default.All.Select(c => c.Id).ToList();

        Assert.Equal(31, ids.Distinct().Count()); // Rulebook §7 (Blind twice: steam's and the 1-turn one), Orbit Lock's link
        Assert.Contains("corruption", ids);
        Assert.Contains("orbit_locked", ids);
    }

    [Fact]
    public void StrideConditions_HalveOrStop()
    {
        var c = ConditionCatalog.Default;

        Assert.Equal(3, ConditionRules.ModifyStride(Holding(c.Arrested), 6));
        Assert.Equal(6, ConditionRules.ModifyStride(Holding(c.Slow), 6)); // Slow doubles each step's cost instead
        Assert.Equal(0, ConditionRules.ModifyStride(Holding(c.Pinned), 6));
        Assert.Equal(0, ConditionRules.ModifyStride(Holding(c.Levitated, c.Slow), 6));
    }

    [Fact]
    public void DefenseAndAttackConditions_BonusesDontStack_PenaltiesDo()
    {
        var c = ConditionCatalog.Default;
        var held = Holding(c.Hardened, c.Hardened, c.Corroded, c.Corroded);

        Assert.Equal(2, ConditionRules.DefenseBonus(held)); // two Hardened: +2, once
        Assert.Equal(-4, ConditionRules.DefensePenalty(held)); // penalties add up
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
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3),
            ('A', TestContent.LabArcwright(), P), ('c', TestContent.Dummy(hp: 30), E));
        var bolt = battle.Use('A', TestContent.LabBolt, 'c'); // Scorched, on c's clock

        Assert.Contains(bolt.Events, e => e is ConditionApplied { ConditionId: "scorched", Clock.Value: "c" });
        battle.EndTurn('A'); // the caster's turn doesn't count it down
        Assert.Equal(2, battle.UnitOf('c').Conditions.Single().TurnsLeft);
        battle.EndTurn('c');
        Assert.Equal(1, battle.UnitOf('c').Conditions.Single().TurnsLeft);
    }
}
