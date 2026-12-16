using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>Magic resources: pools, kinetic gain, end-of-turn decay and energy costs and the caster's thermal consequence (Rulebook §3.2, §9.2, §5.3, §20).</summary>
public sealed class ResourceTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static TestBattle ArcwrightVsDummy(string[] rows, IDiceRoller dice, RulesConfig? rules = null, int maxMana = 10) =>
        Started(rows, dice, rules, ('A', TestContent.Arcwright(maxMana: maxMana), P), ('c', TestContent.Dummy(hp: 30), E));

    [Fact]
    public void Pools_StartAtSpecValues_EnemiesCanHaveNoMana()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Arcwright(), P), ('c', TestContent.Dummy() with { MaxMana = 0 }, E));

        var arcwright = battle.UnitOf('A');
        Assert.Equal(new ResourcePool(0, 10, 10), arcwright.Mana);
        Assert.Equal(new ResourcePool(0, 10, 0), arcwright.Kinetic); // 8 + Might 2
        Assert.Equal(new ResourcePool(0, 7, 0), arcwright.Heat); // 7 + Resilience 0
        Assert.Equal(0, battle.UnitOf('c').Mana.Value);
        Assert.Equal(0, battle.UnitOf('c').Mana.Max);
    }

    [Fact]
    public void AStrideEndingTwoCellsAway_GivesTwoKinetic_AndKineticNeverDecays()
    {
        var battle = ArcwrightVsDummy(["A.....", "......", "c....."], new FixedDiceRoller(20, 1));

        var move = battle.Move('A', new GridPos(4, 0));
        Assert.Contains(new ResourceChanged(Id('A'), PoolKind.Kinetic, 0, 2, ResourceChangeCause.Gain), move.Events);

        var end = battle.EndTurn('A');

        Assert.Equal(2, battle.UnitOf('A').Kinetic.Value); // Rulebook §5.3: no decay
        Assert.DoesNotContain(end.Events, e => e is ResourceChanged { Pool: PoolKind.Kinetic });
    }

    [Fact]
    public void AStride_GivesKineticOnce_OnItsFirstStepOutOfReach()
    {
        var battle = ArcwrightVsDummy(["A.....", "......", "c....."], new FixedDiceRoller(20, 1));

        battle.Move('A', new GridPos(1, 0)); // a step from a cell no enemy reaches: +2 at once
        Assert.Equal(2, battle.UnitOf('A').Kinetic.Value);
        battle.Move('A', new GridPos(4, 0)); // still the same Stride: no more
        Assert.Equal(2, battle.UnitOf('A').Kinetic.Value);
    }

    [Fact]
    public void ALongWalk_GivesKineticForEachStrideItUses()
    {
        var battle = Started(["A.............c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Arcwright() with { Stride = 4 }, P), ('c', TestContent.Dummy(), E));

        var move = battle.Move('A', new GridPos(10, 0)); // Strides of 4, 4 and 2 cells

        Assert.Equal(2 + 2 + 2, battle.UnitOf('A').Kinetic.Value);
    }

    [Fact]
    public void AStepFromOutsideReach_IntoReach_GivesKinetic()
    {
        var battle = ArcwrightVsDummy(["A.c"], new FixedDiceRoller(20, 1));

        battle.Move('A', new GridPos(1, 0)); // leaves a cell no enemy reaches, ends beside the dummy

        Assert.Equal(2, battle.UnitOf('A').Kinetic.Value);
    }

    [Fact]
    public void BackingAwayFromAnEnemy_GivesKinetic()
    {
        var battle = ArcwrightVsDummy(["cA."], new FixedDiceRoller(20, 1, 1)); // its opportunity attack: a natural 1

        battle.Move('A', new GridPos(2, 0)); // leaves the dummy's reach

        Assert.Equal(2, battle.UnitOf('A').Kinetic.Value);
    }

    [Fact]
    public void CirclingAnEnemy_InsideItsReach_GivesNoKinetic()
    {
        var battle = ArcwrightVsDummy([".....", ".Ac..", "....."], new FixedDiceRoller(20, 1));

        battle.Move('A', new GridPos(3, 2)); // every step starts beside the dummy (its unarmed reach)

        Assert.Equal(0, battle.UnitOf('A').Kinetic.Value);
        Assert.True(battle.UnitOf('A').Resources.StrideGained is false);
    }

    [Fact]
    public void Kinetic_IsClampedToMax()
    {
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { KineticMax = 1 } };
        var battle = Started(["A.........c"], new FixedDiceRoller(20, 1), rules,
            ('A', TestContent.Arcwright(attributes: new Attributes(0, 0, 0, 0)), P), ('c', TestContent.Dummy(), E));

        battle.Move('A', new GridPos(3, 0));

        Assert.Equal(1, battle.UnitOf('A').Kinetic.Value); // max 1 + Might 0
    }

    [Theory]
    [InlineData(15, 4)] // melee Hit
    [InlineData(9, 4)]  // melee Graze (9 vs Defense 12): the full amount
    [InlineData(2, 4)]  // melee Miss: the full amount too (Rulebook §8.2)
    public void WeaponMeleeAttacks_GiveKinetic_WhateverTheOutcome(int roll, int kinetic)
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, roll, 3),
            ('A', TestContent.WithKineticPool(TestContent.Dummy()), P), ('c', TestContent.Dummy(hp: 30), E));

        battle.Use('A', TestContent.Strike, 'c');

        Assert.Equal(kinetic, battle.UnitOf('A').Kinetic.Value);
    }

    [Theory]
    [InlineData(15, 2)] // ranged Hit
    [InlineData(9, 2)]  // ranged Graze
    [InlineData(2, 2)]  // ranged Miss
    public void WeaponRangedAttacks_GiveKinetic_WhateverTheOutcome(int roll, int kinetic)
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, roll, 3),
            ('A', TestContent.WithKineticPool(TestContent.Dummy()), P), ('c', TestContent.Dummy(hp: 30), E));

        battle.Use('A', TestContent.Bow, 'c');

        Assert.Equal(kinetic, battle.UnitOf('A').Kinetic.Value);
    }

    [Fact]
    public void AUnitWithoutAKineticSpell_HasNoKineticPool_AndGainsNothing()
    {
        // No Kinetic or Gravity spell: no pool (Rulebook §9.2), so a Hit and a long Stride gain nothing and Friction
        // can't make it Charged.
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 3),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(hp: 30), E));

        var hit = battle.Use('A', TestContent.Bow, 'c');

        Assert.False(battle.UnitOf('A').HasPool(PoolKind.Kinetic));
        Assert.True(battle.UnitOf('A').HasPool(PoolKind.Mana));
        Assert.Equal(0, battle.UnitOf('A').Kinetic.Value);
        Assert.DoesNotContain(hit.Events, e => e is ResourceChanged { Pool: PoolKind.Kinetic });
    }

    [Fact]
    public void KnowingAKineticSpell_GivesTheKineticPool()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1),
            ('A', TestContent.WithKineticPool(TestContent.Dummy()), P), ('c', TestContent.Dummy(), E));

        Assert.True(battle.UnitOf('A').HasPool(PoolKind.Kinetic));
        Assert.False(battle.UnitOf('c').HasPool(PoolKind.Kinetic));
    }

    [Fact]
    public void SpendingFiveKineticOnOneSpell_ChargesTheCaster()
    {
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { KineticPerStride = 6 } };
        var battle = Started(["K....c"], new FixedDiceRoller(20, 1, 15, 3, 2, 2), rules,
            ('K', TestContent.Kineticist(TestContent.MomentumStrike), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Move('K', new GridPos(4, 0)); // 6 kinetic

        var result = battle.Use('K', TestContent.MomentumStrike, 'c'); // spends all 6

        Assert.Contains(result.Events, e => e is ConditionApplied { Unit.Value: "K", ConditionId: "charged" });
    }

    [Fact]
    public void WeaponMiss_GivesNoKinetic()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(), E));

        var result = battle.Use('A', TestContent.Strike, 'c');

        Assert.DoesNotContain(result.Events, e => e is ResourceChanged);
        Assert.Equal(0, battle.UnitOf('A').Kinetic.Value);
    }

    [Fact]
    public void EndOfTurn_ChangesNoPool_HeatStays()
    {
        var battle = ArcwrightVsDummy(["Ac"], new FixedDiceRoller(20, 1, 15, 3)); // Ice Grasp hits: 3 Heat
        battle.Use('A', TestContent.IceGrasp, 'c');

        var end = battle.EndTurn('A');

        Assert.Equal(3, battle.UnitOf('A').Heat.Value);
        Assert.DoesNotContain(end.Events, e => e is ResourceChanged);
    }

    [Fact]
    public void Mana_DoesNotRegenerate()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1, 2)); // the bolt misses, 2 mana paid
        battle.Use('A', TestContent.LabBolt, 'c');

        var end = battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
        Assert.DoesNotContain(end.Events, e => e is ResourceChanged { Pool: PoolKind.Mana });
    }

    [Fact]
    public void AManaSpell_CostsOnlyMana()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1, 2));

        var result = battle.Use('A', TestContent.LabBolt, 'c');

        var cost = Assert.Single(result.Events.OfType<ResourceChanged>(), e => e.Cause == ResourceChangeCause.Cost);
        Assert.Equal(new ResourceChanged(Id('A'), PoolKind.Mana, 10, 8, ResourceChangeCause.Cost), cost);
    }

    [Fact]
    public void KineticSpell_NeedsKineticAndMana_AndPaysBoth()
    {
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { KineticPerStride = 4 } };
        var battle = ArcwrightVsDummy(["A....c"], new FixedDiceRoller(20, 1, 2), rules);
        battle.Move('A', new GridPos(4, 0)); // 4 kinetic (this test's rules)

        var result = battle.Use('A', TestContent.Push, 'c');

        Assert.Contains(new ResourceChanged(Id('A'), PoolKind.Kinetic, 4, 0, ResourceChangeCause.Cost), result.Events);
        Assert.Contains(new ResourceChanged(Id('A'), PoolKind.Mana, 10, 9, ResourceChangeCause.Cost), result.Events);
    }

    [Fact]
    public void KineticSpell_WithoutKinetic_IsRejected_EvenWithMana()
    {
        var dice = new FixedDiceRoller(20, 1, 15);
        var battle = ArcwrightVsDummy(["Ac"], dice);

        var result = battle.Use('A', TestContent.Push, 'c');

        Assert.Equal(ValidationReason.NotEnoughResources, result.Reason);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
        Assert.Equal(3, battle.UnitOf('A').Resources.Tokens);
        Assert.Equal(1, dice.Remaining);
    }

    [Fact]
    public void NotEnoughMana_CastsWithHp_GainingCorruption_AndKeepingTheMana()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1, 15, 3), maxMana: 1);

        var result = battle.Use('A', TestContent.LabBolt, 'c'); // 2 Mana, only 1: 2 × Corruption 1 = 2 HP

        Assert.True(result.IsAccepted);
        var a = battle.UnitOf('A');
        Assert.Equal(1, a.Mana.Value);
        Assert.Contains(new HpSpent(Id('A'), 2, 20 - 2), result.Events);
        Assert.Equal(1, Conditions.ConditionRules.Corruption(a.Conditions));
        var hp = result.Events.ToList().FindIndex(e => e is HpSpent);
        var corruption = result.Events.ToList().FindIndex(e => e is ConditionApplied { ConditionId: "corruption" });
        Assert.True(corruption < hp && hp < result.Events.ToList().FindIndex(e => e is AttackRolled));
    }

    [Fact]
    public void CastingWithHp_CostsMoreWithEachCorruption()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1, 2, 2), maxMana: 0); // two misses

        battle.Use('A', TestContent.LabBolt, 'c'); // 2 HP
        battle.EndTurn('A');
        battle.EndTurn('c');
        var second = battle.Use('A', TestContent.LabBolt, 'c'); // 2 × 2 = 4 HP

        Assert.Contains(new HpSpent(Id('A'), 4, 20 - 2 - 4), second.Events);
        var corruption = battle.UnitOf('A').Conditions.Single(c => c.Definition.Id == "corruption");
        Assert.Equal(2, corruption.Stacks); // never counts down
    }

    [Fact]
    public void CastingWithHp_IsIllegal_WhenItWouldBringTheCasterToZero()
    {
        var dice = new FixedDiceRoller(20, 1, 15);
        var battle = Started(["A..c"], dice,
            ('A', TestContent.Arcwright(maxMana: 0) with { MaxHp = 2 }, P), ('c', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('A', TestContent.LabBolt, 'c'); // 2 HP of 2

        Assert.Equal(ValidationReason.NotEnoughResources, result.Reason);
        Assert.Equal(2, battle.UnitOf('A').Hp);
        Assert.Empty(battle.UnitOf('A').Conditions);
        Assert.Equal(1, dice.Remaining);
    }

    [Fact]
    public void TheAi_NeverCastsWithHp()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1), maxMana: 0);
        var context = new Crpg.Core.AI.AiContext(battle.Engine);

        var cast = new Crpg.Core.Battle.Commands.UseAbilityCommand(Id('A'), TestContent.LabBolt.Id, new GridPos(3, 0));

        Assert.True(battle.Engine.Validate(cast).IsValid); // the player may
        Assert.Equal(ValidationReason.NotEnoughResources, context.Validate(cast).Reason);
    }

    [Fact]
    public void Setup_RejectsSpellsWhoseCostBreaksTheSchoolRule()
    {
        var kineticForMana = TestContent.Push with { Spell = TestContent.Push.Spell! with { Cost = new ManaCost(2) } };
        var thermalForKinetic = TestContent.LabBolt with
        {
            Spell = TestContent.LabBolt.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Kinetic, 2, 2) },
        };

        foreach (var spell in new[] { kineticForMana, thermalForKinetic })
        {
            var arcwright = TestContent.Arcwright() with { Spells = [spell] };
            Assert.Throws<ArgumentException>(() => Create(["A.c"], new FixedDiceRoller(),
                ('A', arcwright, P), ('c', TestContent.Dummy(), E)));
        }
    }

    [Fact]
    public void ResourceAndMana_NeedsBothParts_AndPlansBoth()
    {
        var battle = ArcwrightVsDummy(["A..", "...", "..c"], new FixedDiceRoller(20, 1));
        var cost = new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1);

        Assert.Equal(CostPlan.Refuse(ValidationReason.NotEnoughResources).Reason, cost.Plan(battle.UnitOf('A')).Reason);

        battle.Move('A', new GridPos(2, 0));
        var plan = cost.Plan(battle.UnitOf('A'));

        Assert.True(plan.IsAffordable);
        Assert.Equal([new PoolChange(PoolKind.Kinetic, -2), new PoolChange(PoolKind.Mana, -1)], plan.Changes);
    }

    [Fact]
    public void ManaCost_PaysMana_OrHpWhenShort_AndIsIllegalAtZeroHp()
    {
        var battle = ArcwrightVsDummy(["A.c"], new FixedDiceRoller(20, 1));
        var arcwright = battle.UnitOf('A');

        Assert.Equal([new PoolChange(PoolKind.Mana, -3)], new ManaCost(3).Plan(arcwright).Changes);
        Assert.Equal(11, new ManaCost(11).Plan(arcwright).Hp); // short of Mana: casting with HP (Rulebook §9.3)
        Assert.Equal(ValidationReason.NotEnoughResources, new ManaCost(20).Plan(arcwright).Reason); // 20 HP: illegal
    }

    [Fact]
    public void Spell_PaysItsTokens_ASecondCastNeedsMoreThanAreLeft()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1, 2));
        battle.Use('A', TestContent.LabBolt, 'c');

        var result = battle.Use('A', TestContent.LabBolt, 'c');

        Assert.Equal(ValidationReason.NoTokensLeft, result.Reason);
        Assert.Equal(1, battle.UnitOf('A').Resources.Tokens);
    }

    [Fact]
    public void Preview_ShowsTheCostToPay_AndAgreesWithValidation()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1));
        var target = battle.UnitOf('c').Position;

        var fire = battle.Engine.PreviewAbility(Id('A'), TestContent.LabBolt.Id, target);
        var push = battle.Engine.PreviewAbility(Id('A'), TestContent.Push.Id, new GridPos(1, 0));

        Assert.True(fire.IsValid);
        Assert.Equal([new PoolChange(PoolKind.Mana, -2)], fire.Cost!.Changes);
        Assert.Equal(0.45, fire.HitChance, 3);
        Assert.Equal((3, 8), (fire.MinDamage, fire.MaxDamage));
        Assert.Equal(ValidationReason.NotEnoughResources, battle.Engine.PreviewCost(Id('A'), TestContent.Push.Id)!.Reason);
        Assert.False(push.IsValid);
        Assert.Null(battle.Engine.PreviewCost(Id('c'), TestContent.Strike.Id));
    }

    [Fact]
    public void OtherUnit_RejectsTheCaster_AndEmptyCells()
    {
        var battle = ArcwrightVsDummy(["A.c"], new FixedDiceRoller(20, 1));

        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.Push, new GridPos(1, 0)).Reason);
        Assert.Equal(ValidationReason.OutOfRange, battle.Use('A', TestContent.Push, 'A').Reason);
    }
}
