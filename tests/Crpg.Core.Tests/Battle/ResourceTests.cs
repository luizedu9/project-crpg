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

    /// <summary>No thermal decay, thermal limited to ±2 — makes limits reachable in one cast.</summary>
    private static readonly RulesConfig TightThermal = RulesConfig.Default with
    {
        Magic = MagicRules.Default with { ThermalMin = -2, ThermalMax = 2, ThermalDecayPerTurn = 0 },
    };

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
        Assert.Equal(new ResourcePool(-6, 6, 0), arcwright.Thermal);
        Assert.Equal(0, battle.UnitOf('c').Mana.Value);
        Assert.Equal(0, battle.UnitOf('c').Mana.Max);
    }

    [Fact]
    public void Walking4Cells_Gives4Kinetic_HalvedAtEndOfOwnTurn()
    {
        var battle = ArcwrightVsDummy(["A.....", "......", "c....."], new FixedDiceRoller(20, 1));

        var move = battle.Move('A', new GridPos(4, 0));
        Assert.Contains(new ResourceChanged(Id('A'), PoolKind.Kinetic, 0, 4, ResourceChangeCause.Gain), move.Events);
        Assert.Equal(4, battle.UnitOf('A').Kinetic.Value);

        var end = battle.EndTurn('A');

        Assert.Equal(2, battle.UnitOf('A').Kinetic.Value);
        var decay = end.Events.ToList().IndexOf(
            new ResourceChanged(Id('A'), PoolKind.Kinetic, 4, 2, ResourceChangeCause.Decay));
        Assert.True(decay >= 0 && decay < end.Events.ToList().FindIndex(e => e is TurnEnded));
    }

    [Fact]
    public void Kinetic_CountsSteps_NotPathCost()
    {
        var battle = ArcwrightVsDummy(["A...", "....", "....", "...c"], new FixedDiceRoller(20, 1));

        battle.Move('A', new GridPos(2, 2)); // two diagonal steps cost 3 points

        Assert.Equal(2, battle.UnitOf('A').Kinetic.Value);
    }

    [Fact]
    public void Kinetic_IsClampedToMax()
    {
        var battle = Started(["A.........c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Arcwright(attributes: new Attributes(0, 0, 0, 0)) with { Stride = 10 }, P),
            ('c', TestContent.Dummy(), E));

        battle.Move('A', new GridPos(9, 0));

        Assert.Equal(8, battle.UnitOf('A').Kinetic.Value); // Might 0: max 8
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
    public void EndOfTurn_MovesThermalTowardZero_OnlyForThatUnit()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1, 2)); // Thermal Bolt misses
        battle.Use('A', TestContent.ThermalBolt, 'c');
        Assert.Equal(-2, battle.UnitOf('A').Thermal.Value);

        var end = battle.EndTurn('A');

        Assert.Equal(-1, battle.UnitOf('A').Thermal.Value);
        Assert.DoesNotContain(end.Events, e => e is ResourceChanged { Pool: PoolKind.Mana });
        Assert.DoesNotContain(end.Events, e => e is ResourceChanged r && r.Unit == Id('c'));
    }

    [Fact]
    public void Mana_DoesNotRegenerate()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1, 2)); // Thermal Bolt misses, 2 mana paid
        battle.Use('A', TestContent.ThermalBolt, 'c');

        var end = battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
        Assert.DoesNotContain(end.Events, e => e is ResourceChanged { Pool: PoolKind.Mana });
    }

    [Fact]
    public void ThermalSpell_CostsOnlyMana()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1, 2));

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        var cost = Assert.Single(result.Events.OfType<ResourceChanged>(), e => e.Cause == ResourceChangeCause.Cost);
        Assert.Equal(new ResourceChanged(Id('A'), PoolKind.Mana, 10, 8, ResourceChangeCause.Cost), cost);
    }

    [Fact]
    public void KineticSpell_NeedsKineticAndMana_AndPaysBoth()
    {
        var battle = ArcwrightVsDummy(["A....c"], new FixedDiceRoller(20, 1, 2));
        battle.Move('A', new GridPos(4, 0)); // 4 kinetic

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
    public void NotEnoughMana_IsRejected_PayingAndRollingNothing()
    {
        var dice = new FixedDiceRoller(20, 1, 15);
        var battle = ArcwrightVsDummy(["A..c"], dice, maxMana: 1);

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal(ValidationReason.NotEnoughResources, result.Reason);
        Assert.Equal(1, battle.UnitOf('A').Mana.Value);
        Assert.Equal(0, battle.UnitOf('A').Thermal.Value);
        Assert.Equal(1, dice.Remaining);
    }

    [Fact]
    public void Setup_RejectsSpellsWhoseCostBreaksTheSchoolRule()
    {
        var kineticForMana = TestContent.Push with { Spell = TestContent.Push.Spell! with { Cost = new ManaCost(2) } };
        var thermalForKinetic = TestContent.ThermalBolt with
        {
            Spell = TestContent.ThermalBolt.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Kinetic, 2, 2) },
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
    public void ManaCost_Plan()
    {
        var battle = ArcwrightVsDummy(["A.c"], new FixedDiceRoller(20, 1));
        var arcwright = battle.UnitOf('A');

        Assert.Equal([new PoolChange(PoolKind.Mana, -3)], new ManaCost(3).Plan(arcwright).Changes);
        Assert.Equal(ValidationReason.NotEnoughResources, new ManaCost(11).Plan(arcwright).Reason);
    }

    [Fact]
    public void Consequence_ShiftsTheCastersThermal_AfterTheSpell_HitOrMiss()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1, 2)); // miss

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.IsType<AttackRolled>(result.Events[^2]);
        Assert.Equal(new ResourceChanged(Id('A'), PoolKind.Thermal, 0, -2, ResourceChangeCause.Consequence), result.Events[^1]);
    }

    [Fact]
    public void Consequence_NeverBlocks_AndPastTheLimitOverloadsTheCaster_WithoutIntellectBonus()
    {
        // Limits ±2, no decay: the second Thermal Bolt takes the caster from −2 to −4 — it is cast anyway, then the caster
        // overloads: thermal 0, Frostbite for 2 turns (its own Intellect 2 doesn't lengthen it), 1d4 = 3 damage.
        var arcwright = TestContent.Arcwright(attributes: new Attributes(2, 0, 2, 0));
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 2, 2, 3), TightThermal,
            ('A', arcwright, P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.ThermalBolt, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');

        var second = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.True(second.IsAccepted);
        Assert.Contains(new ResourceChanged(Id('A'), PoolKind.Thermal, -2, 0, ResourceChangeCause.Overload), second.Events);
        Assert.Contains(new ConditionApplied(Id('A'), "frostbite", "Frostbite", 2), second.Events);
        Assert.Equal(20 - 3, battle.UnitOf('A').Hp);
    }

    [Fact]
    public void Spell_PaysItsTokens_ASecondCastNeedsMoreThanAreLeft()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1, 2));
        battle.Use('A', TestContent.ThermalBolt, 'c');

        var result = battle.Use('A', TestContent.ThermalBolt, 'c');

        Assert.Equal(ValidationReason.NoTokensLeft, result.Reason);
        Assert.Equal(1, battle.UnitOf('A').Resources.Tokens);
    }

    [Fact]
    public void Preview_ShowsTheCostToPay_AndAgreesWithValidation()
    {
        var battle = ArcwrightVsDummy(["A..c"], new FixedDiceRoller(20, 1));
        var target = battle.UnitOf('c').Position;

        var fire = battle.Engine.PreviewAbility(Id('A'), TestContent.ThermalBolt.Id, target);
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
