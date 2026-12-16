using Crpg.Core.Abilities;
using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The Electric school (Rulebook §14). 'A' is an electrician: the test mage (Might 2, Finesse 0, Intellect 0,
/// 10 mana) with a lab Charge Field (1 token, free: every unit in a radius becomes Charged, a d20 per unit). The
/// other letters are 30 HP dummies (Defense 12, Finesse 0). Initiative rolls come first, one per unit in argument order.
/// </summary>
public sealed class ElectricSpellTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private const string Charged = "charged";

    private static (char, UnitDefinition, Faction) Foe(char marker) => (marker, TestContent.Dummy(hp: 30), E);

    private static AbilityDefinition Innate(AbilityDefinition ability) => ability with { Source = AbilitySource.Innate };

    private static CommandResult UsePair(TestBattle battle, AbilityDefinition spell, char first, char second) =>
        battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), spell.Id, battle.UnitOf(first).Position, battle.UnitOf(second).Position));

    // ---- Spark and Charged

    [Fact]
    public void Spark_Deals1d6PlusMight_AndChargesTheTarget()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 4),
            ('A', TestContent.Electrician(TestContent.Spark), P), Foe('c'));

        var result = battle.Use('A', TestContent.Spark, 'c');

        Assert.Equal(6, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Charged_WearsOffAfterTwoOfTheUnitsOwnTurns()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 4),
            ('A', TestContent.Electrician(TestContent.Spark), P), Foe('c'));
        battle.Use('A', TestContent.Spark, 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('A');

        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        battle.EndTurn('c');
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
    }

    [Fact]
    public void ReachingFullKinetic_ChargesTheUnit()
    {
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { KineticMax = 2 } };
        var battle = Started(["c......", "......A"], new FixedDiceRoller(20, 1), rules,
            ('c', TestContent.WithKineticPool(TestContent.Dummy(hp: 30)), P), ('A', TestContent.Dummy(hp: 30), E));

        var result = battle.Move('c', new GridPos(6, 0)); // a Stride 6 cells away: +2, the max (2 + Might 0)

        Assert.Equal(2, battle.UnitOf('c').Kinetic.Value);
        Assert.Contains(new ConditionApplied(Id('c'), Charged, "Charged", 2, Id('c')), result.Events);
    }

    // ---- Arc Discharge

    [Fact]
    public void ArcDischarge_ChainsFromTheLastUnitHit_OnTheCastsOneD20_For1d6_AndGroundsEveryUnitHit()
    {
        // c is hit for 2d6 + 2; d (2 from c) and e (2 from d) are jumped to: the same d20, then 1d6 + 2 each
        var battle = Started(["A..c.d.e"], new FixedDiceRoller(20, 1, 1, 1, 20, 15, 3, 3, 4, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.ArcDischarge), P), Foe('c'),
            Foe('d'), Foe('e'));
        battle.Use('A', TestContent.ChargeField(2), new GridPos(5, 0)); // c, d, e

        var result = battle.Use('A', TestContent.ArcDischarge, 'c');

        Assert.Equal(
            [new LightningJumped(Id('c'), Id('d')), new LightningJumped(Id('d'), Id('e'))],
            result.Events.OfType<LightningJumped>());
        Assert.Equal(
            [(Id('c'), 8), (Id('d'), 6), (Id('e'), 3)],
            result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.Equal(3, result.Events.OfType<AttackRolled>().Count());
        Assert.All(result.Events.OfType<AttackRolled>(), a => Assert.Equal(15, a.NaturalRoll));
        Assert.All(new[] { 'c', 'd', 'e' }, u => Assert.False(battle.UnitOf(u).HasCondition(Charged)));
    }

    [Fact]
    public void ArcDischarge_NeverJumpsToAnAlly_AndStopsAfterThreeJumps()
    {
        // B (a Charged ally beside c) is skipped; c → d → e → f, and g is never reached
        var battle = Started(["A..cBdefg"], new FixedDiceRoller(
                20, 1, 1, 1, 1, 1, 1, 20, 15, 1, 1, 1, 1, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(3), TestContent.ArcDischarge), P), Foe('c'),
            ('B', TestContent.Dummy(hp: 30), P), Foe('d'), Foe('e'), Foe('f'), Foe('g'));
        battle.Use('A', TestContent.ChargeField(3), new GridPos(6, 0)); // c, B, d, e, f, g (the ally rolls too)

        var result = battle.Use('A', TestContent.ArcDischarge, 'c');

        Assert.Equal(
            [(Id('c'), Id('d')), (Id('d'), Id('e')), (Id('e'), Id('f'))],
            result.Events.OfType<LightningJumped>().Select(j => (j.From, j.To)));
        Assert.Equal(30, battle.UnitOf('B').Hp);
        Assert.True(battle.UnitOf('B').HasCondition(Charged));
        Assert.Equal(30, battle.UnitOf('g').Hp);
        Assert.True(battle.UnitOf('g').HasCondition(Charged));
    }

    [Fact]
    public void ArcDischarge_AGrazedJump_DealsHalf_AndStopsTheChain_AMissedOneDealsNothing()
    {
        // the cast's 13 hits c (Defense 12) and is judged again against d's own Defense: 14 grazes, 20 misses
        var grazed = Started(["A..c.d.e"], new FixedDiceRoller(20, 1, 1, 1, 20, 13, 3, 3, 4),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.ArcDischarge), P), Foe('c'),
            ('d', TestContent.Dummy(hp: 30, defense: 14), E), Foe('e'));
        grazed.Use('A', TestContent.ChargeField(2), new GridPos(5, 0));

        var result = grazed.Use('A', TestContent.ArcDischarge, 'c');

        Assert.Equal([(Id('c'), 8), (Id('d'), 3)], result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.Single(result.Events.OfType<LightningJumped>());
        Assert.True(grazed.UnitOf('d').HasCondition(Charged)); // a Graze doesn't ground
        Assert.True(grazed.UnitOf('e').HasCondition(Charged));

        var missed = Started(["A..c.d.e"], new FixedDiceRoller(20, 1, 1, 1, 20, 13, 3, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.ArcDischarge), P), Foe('c'),
            ('d', TestContent.Dummy(hp: 30, defense: 20), E), Foe('e'));
        missed.Use('A', TestContent.ChargeField(2), new GridPos(5, 0));

        var miss = missed.Use('A', TestContent.ArcDischarge, 'c');

        Assert.Equal([Id('c')], miss.Events.OfType<DamageDealt>().Select(d => d.Target));
        Assert.Single(miss.Events.OfType<LightningJumped>());
        Assert.Equal(30, missed.UnitOf('e').Hp);
    }

    [Fact]
    public void ArcDischarge_JumpsToTheNearestEnemy_TiesGoToTheOneNearestTheCaster()
    {
        // d and e are both 1 from c; d is nearer the caster, though e was placed first
        var battle = Started(["..d..", "A..ce"], new FixedDiceRoller(20, 1, 1, 1, 20, 20, 20),
            ('A', TestContent.Electrician(TestContent.ChargeField(1), TestContent.ArcDischarge), P), Foe('c'),
            Foe('e'), Foe('d'));
        battle.Use('A', TestContent.ChargeField(1), new GridPos(3, 1)); // d (row 0), c, e

        var jumps = battle.Engine.PreviewChain(Id('A'), TestContent.ArcDischarge.Id, battle.UnitOf('c').Position);

        Assert.Equal([(Id('c'), Id('d')), (Id('d'), Id('e'))], jumps);
    }

    [Fact]
    public void ArcDischarge_ThatMisses_DoesNotJump()
    {
        var battle = Started(["A..c.d"], new FixedDiceRoller(20, 1, 1, 20, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.ArcDischarge), P), Foe('c'),
            Foe('d'));
        battle.Use('A', TestContent.ChargeField(0), new GridPos(5, 0));

        var result = battle.Use('A', TestContent.ArcDischarge, 'c');

        Assert.Empty(result.Events.OfType<LightningJumped>());
        Assert.True(battle.UnitOf('d').HasCondition(Charged));
        Assert.Equal(7, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void PreviewChain_ShowsTheJumps()
    {
        var battle = Started(["A..c.d"], new FixedDiceRoller(20, 1, 1, 20),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.ArcDischarge), P), Foe('c'),
            Foe('d'));
        battle.Use('A', TestContent.ChargeField(0), new GridPos(5, 0));

        var jumps = battle.Engine.PreviewChain(Id('A'), TestContent.ArcDischarge.Id, new GridPos(3, 0));

        Assert.Equal(new[] { (Id('c'), Id('d')) }, jumps);
    }

    // ---- Magnetic Outburst

    [Fact]
    public void MagneticOutburst_ChargesYouAndEveryUnitWithinThree_OnlyOnCast()
    {
        var battle = Started(["......", "AB.d.c"], new FixedDiceRoller(20, 1, 1, 1),
            ('A', TestContent.Electrician(TestContent.MagneticOutburst), P), ('B', TestContent.Dummy(hp: 30), P), Foe('d'),
            Foe('c'));

        Assert.True(battle.Use('A', TestContent.MagneticOutburst, 'A').IsAccepted);

        Assert.True(battle.UnitOf('A').HasCondition(Charged));
        Assert.True(battle.UnitOf('B').HasCondition(Charged)); // allies too
        Assert.True(battle.UnitOf('d').HasCondition(Charged)); // 3 away
        Assert.False(battle.UnitOf('c').HasCondition(Charged)); // 5 away
        battle.EndTurn('A');
        battle.EndTurn('B');
        var result = battle.Move('c', new GridPos(4, 1));
        Assert.DoesNotContain(result.Events.OfType<ConditionApplied>(), e => e.ConditionId == Charged); // no aura stays
    }

    // ---- Static Charge

    [Fact]
    public void StaticCharge_ChargesYouOrAnAlly_WithNoRoll()
    {
        var battle = Started(["A.B...c"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Electrician(TestContent.StaticCharge), P), ('B', TestContent.Dummy(hp: 30), P), Foe('c'));

        var ally = battle.Use('A', TestContent.StaticCharge, 'B');
        var self = battle.Use('A', TestContent.StaticCharge, 'A');

        Assert.True(ally.IsAccepted, ally.Reason.ToString());
        Assert.True(self.IsAccepted, self.Reason.ToString());
        Assert.Empty(ally.Events.Concat(self.Events).OfType<AttackRolled>());
        Assert.True(battle.UnitOf('B').HasCondition(Charged));
        Assert.True(battle.UnitOf('A').HasCondition(Charged));
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void StaticCharge_RollsAgainstAnEnemy()
    {
        var hit = Started(["A...c"], new FixedDiceRoller(20, 1, 15),
            ('A', TestContent.Electrician(TestContent.StaticCharge), P), Foe('c'));
        var missed = Started(["A...c"], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Electrician(TestContent.StaticCharge), P), Foe('c'));

        Assert.Single(hit.Use('A', TestContent.StaticCharge, 'c').Events.OfType<AttackRolled>());
        missed.Use('A', TestContent.StaticCharge, 'c');

        Assert.True(hit.UnitOf('c').HasCondition(Charged));
        Assert.False(missed.UnitOf('c').HasCondition(Charged));
    }

    // ---- Jolt and Draw

    [Fact]
    public void Jolt_AnEnemyWalkingIntoYourReach_IsRolledAgainst_AndOnAHitTakes1d6PlusMight_AndBecomesCharged()
    {
        var battle = Started(["c...A."], new FixedDiceRoller(20, 1, 15, 3),
            ('A', TestContent.Electrician(TestContent.Jolt), P), Foe('c'));
        battle.EndTurn('A');

        var result = battle.Move('c', new GridPos(3, 0));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Contains(result.Events.OfType<ReactionUsed>(),
            r => r.Reactor == Id('A') && r.Trigger == ReactionTrigger.EnteredReach);
        Assert.Equal(RollOutcome.Hit, Assert.Single(result.Events.OfType<AttackRolled>()).Outcome);
        Assert.Equal(
            [(Id('c'), 5, DamageType.Electric)],
            result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount, d.Type)));
        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Jolt_ThatMisses_DealsNothing_AndChargesNoOne()
    {
        var battle = Started(["c...A."], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Electrician(TestContent.Jolt), P), Foe('c'));
        battle.EndTurn('A');

        var result = battle.Move('c', new GridPos(3, 0));

        Assert.Single(result.Events.OfType<ReactionUsed>());
        Assert.Empty(result.Events.OfType<DamageDealt>());
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Jolt_NeverGrounds_AChargedMover_AndTheWalkGoesOn()
    {
        var battle = Started(["c.....", "....A."], new FixedDiceRoller(20, 1, 15, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Jolt), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(0), 'c');
        battle.EndTurn('A');

        var result = battle.Move('c', new GridPos(5, 0)); // into A's reach at (3, 0), on to (5, 0)

        Assert.Single(result.Events.OfType<ReactionUsed>());
        Assert.Equal(new GridPos(5, 0), battle.UnitOf('c').Position);
        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('c').HasCondition("scorched"));
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
    }

    [Fact]
    public void Jolt_IsNotOffered_ToAStepThatStaysInReach_NorToAnAttack()
    {
        var battle = Started(["..A", ".c."], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Electrician(TestContent.Jolt), P), Foe('c'));
        battle.EndTurn('A');

        var step = battle.Move('c', new GridPos(2, 1)); // already beside A
        var blow = battle.Use('c', TestContent.Strike, 'A');

        Assert.Empty(step.Events.OfType<ReactionUsed>());
        Assert.Empty(blow.Events.OfType<ReactionUsed>());
        Assert.Single(blow.Events.OfType<AttackRolled>());
    }

    [Fact]
    public void Draw_TakesTheNearestCharges_AnySide_Within2_AndIgnoresAPick()
    {
        // the ally B is 2 away, the enemy c 1 away, the enemy d 4 away (out of reach)
        var battle = Started(["B.Ac..d"], new FixedDiceRoller(20, 1, 1, 1, 20, 20, 20),
            ('A', TestContent.Electrician(TestContent.ChargeField(0)), P), ('B', TestContent.Dummy(hp: 30), P), Foe('c'),
            Foe('d'));
        battle.Use('A', TestContent.ChargeField(0), 'c');
        battle.Use('A', TestContent.ChargeField(0), 'B');
        battle.Use('A', TestContent.ChargeField(0), 'd');
        var a = battle.UnitOf('A');

        Assert.Equal([Id('c'), Id('B')], new ChargeCost(1).Sources(battle.State, a).Select(u => u.Id));
        Assert.Equal(Id('c'), new ChargeCost(1).Plan(a, battle.State).SpentConditions.Single().Unit);
        Assert.Equal(2, new ChargeCost(1, Draw: 2).Plan(a, battle.State).SpentConditions.Count);
        Assert.Equal(
            ValidationReason.NoChargeToSpend, new ChargeCost(1, Draw: 3).Plan(a, battle.State).Reason);
        Assert.Equal( // a Draw is never picked (Rulebook §9.7): the nearest still pays
            Id('c'), new ChargeCost(1).Plan(a, battle.State, [battle.UnitOf('B').Position]).SpentConditions.Single().Unit);
    }

    // ---- Lightning Bolt

    [Fact]
    public void LightningBolt_HitsEveryUnitOnTheLine_AlliesIncluded_OneRollForAll_AndGroundsTheCharged()
    {
        var battle = Started(["A.cB...d.."], new FixedDiceRoller(20, 1, 1, 1, 15, 15, 1, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.LightningBolt), P), Foe('c'),
            ('B', TestContent.Dummy(hp: 30), P), Foe('d'));
        battle.Use('A', TestContent.ChargeField(0), 'c');
        battle.EndTurn('A');
        battle.EndTurn('B');
        battle.EndTurn('c');
        battle.EndTurn('d');

        var result = battle.Use('A', TestContent.LightningBolt, new GridPos(9, 0));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Single(result.Events.OfType<DiceRolled>(), r => r.Purpose == RollPurpose.Attack && !r.Repeat);
        Assert.Equal(
            [(Id('c'), 4), (Id('B'), 4), (Id('d'), 4)],
            result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.True(battle.UnitOf('c').HasCondition("scorched"));
    }

    // ---- AI

    [Fact]
    public void CasterBrain_PrefersArcDischarge_WhenItsChainBeatsSpark_ElseSpark()
    {
        // Per token (PROJECT_SPEC §4.8): Spark (◆, 1d6 + Might, Charged) beats a lone Arc Discharge (◆ ◆); a three-jump
        // chain makes Arc Discharge worth more.
        var spells = TestContent.Electrician(TestContent.ChargeField(1), TestContent.Spark, TestContent.ArcDischarge);
        var lone = Started(["A...c"], new FixedDiceRoller(20, 1), ('A', spells, E), ('c', TestContent.Dummy(hp: 30), P));
        Assert.Equal(TestContent.Spark.Id, ((UseAbilityCommand)new CasterBrain().ChooseNext(new AiContext(lone.Engine))).Ability);

        var chain = Started(["A...cdef"], new FixedDiceRoller(20, 1, 1, 1, 1, 20, 20, 20),
            ('A', spells, E), ('c', TestContent.Dummy(hp: 30), P), ('d', TestContent.Dummy(hp: 30), P),
            ('e', TestContent.Dummy(hp: 30), P), ('f', TestContent.Dummy(hp: 30), P));
        chain.Use('A', TestContent.ChargeField(1), new GridPos(6, 0)); // d, e and f Charged
        Assert.Equal(
            (TestContent.ArcDischarge.Id, new GridPos(4, 0)),
            ((UseAbilityCommand)new CasterBrain().ChooseNext(new AiContext(chain.Engine))) is var cast
                ? (cast.Ability, cast.Target)
                : default);
    }

    // ---- Shock and Forked Spark

    [Fact]
    public void Shock_InMelee_Deals1d8PlusMight_AndChargesTheTarget()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 5),
            ('A', TestContent.Electrician(TestContent.Shock), P), Foe('c'));

        var result = battle.Use('A', TestContent.Shock, 'c');

        Assert.Equal(7, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.True(battle.UnitOf('c').HasCondition(Charged));
    }

    [Fact]
    public void ForkedSpark_RollsOneD20_AndOneDamage_ForBothEnemies_AndChargesEach()
    {
        var battle = Started(["A.c.d"], new FixedDiceRoller(20, 1, 1, 15, 3),
            ('A', TestContent.Electrician(TestContent.ForkedSpark), P), Foe('c'), Foe('d'));

        var result = UsePair(battle, TestContent.ForkedSpark, 'c', 'd');

        Assert.True(result.IsAccepted);
        Assert.Equal(2, result.Events.OfType<AttackRolled>().Count());
        Assert.Equal([(Id('c'), 5), (Id('d'), 5)], result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.True(battle.UnitOf('d').HasCondition(Charged));
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void ForkedSpark_NeedsTheTwoEnemiesWithin3OfEachOther()
    {
        var battle = Started(["A.c...d"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Electrician(TestContent.ForkedSpark), P), Foe('c'), Foe('d'));

        var result = UsePair(battle, TestContent.ForkedSpark, 'c', 'd');

        Assert.Equal(ValidationReason.TargetsTooFar, result.Reason);
    }

    // ---- Electric Boost

    [Fact]
    public void ElectricBoost_OnAChargedAlly_SpendsItsCharge_AndItsNextTurnHasOneMoreToken()
    {
        var battle = Started(["A.B..c"], new FixedDiceRoller(20, 1, 1, 20),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.ElectricBoost), P),
            ('B', TestContent.Dummy(hp: 30), P), Foe('c'));
        Assert.Equal(ValidationReason.TargetLacksCondition,
            battle.Use('A', TestContent.ElectricBoost, 'B').Reason); // not Charged yet
        battle.Use('A', TestContent.ChargeField(0), 'B');

        var result = battle.Use('A', TestContent.ElectricBoost, 'B');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.False(battle.UnitOf('B').HasCondition(Charged));
        Assert.False(battle.UnitOf('B').HasCondition("scorched")); // spent, not grounded
        battle.EndTurn('A');
        Assert.Equal(4, battle.UnitOf('B').Resources.Tokens);
        battle.EndTurn('B');
        Assert.False(battle.UnitOf('B').HasCondition("boosted"));
    }

    [Fact]
    public void ElectricBoost_OnYourself_AfterStaticChargeChargesYou()
    {
        var battle = Started(["A.B..c"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Electrician(TestContent.StaticCharge, TestContent.ElectricBoost), P),
            ('B', TestContent.Dummy(hp: 30), P), Foe('c'));
        battle.Use('A', TestContent.StaticCharge, 'A');
        Assert.True(battle.UnitOf('A').HasCondition(Charged));

        Assert.True(battle.Use('A', TestContent.ElectricBoost, 'A').IsAccepted);
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        battle.EndTurn('A');
        battle.EndTurn('B');
        battle.EndTurn('c');
        Assert.Equal(4, battle.UnitOf('A').Resources.Tokens);
    }

    // ---- Electric Wand

    [Fact]
    public void WandZap_SpendsTheUsersOwnChargeFirst_ThenTheNearest_AndNeedsOne()
    {
        var battle = Started(["A.B.c.d"], new FixedDiceRoller(20, 1, 1, 1, 20, 15, 4, 15, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(2)) with { InnateAbilities = [Innate(TestContent.WandZap)] }, P),
            ('B', TestContent.Dummy(hp: 30), P), Foe('c'), Foe('d'));
        Assert.Equal(ValidationReason.NoChargeToSpend, battle.Use('A', Innate(TestContent.WandZap), 'd').Reason);
        battle.Use('A', TestContent.ChargeField(2), 'B'); // A (no roll), B and c

        var first = battle.Use('A', Innate(TestContent.WandZap), 'd');

        Assert.True(first.IsAccepted, first.Reason.ToString());
        Assert.Equal(DamageType.Electric, first.Events.OfType<DamageDealt>().Single().Type);
        Assert.Equal(24, battle.UnitOf('d').Hp); // 4 + Might 2
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        Assert.True(battle.UnitOf('B').HasCondition(Charged));

        Assert.Equal( // next: the nearest within 3 (B, 2 away), not c, 4 away
            Id('B'), ChargedWeapon.Source(battle.State, battle.UnitOf('A'), TestContent.WandZap)?.Id);
    }

    // ---- Thunderbolt and grounding

    [Fact]
    public void Thunderbolt_OnAHit_GroundsItsChargedTarget_ChargedEnds_AndAHeatingEffectFollows()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 20, 15, 1, 1, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Thunderbolt), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(0), 'c');

        var result = battle.Use('A', TestContent.Thunderbolt, 'c');

        Assert.Equal(5, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.True(battle.UnitOf('c').HasCondition("scorched"));
    }

    [Fact]
    public void Thunderbolt_OnAGraze_DoesntGround()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 20, 11, 1, 1, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Thunderbolt), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(0), 'c');

        var result = battle.Use('A', TestContent.Thunderbolt, 'c');

        Assert.Equal(RollOutcome.Graze, result.Events.OfType<AttackRolled>().Single().Outcome);
        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('c').HasCondition("scorched"));
    }

    // ---- Electrify

    [Fact]
    public void Electrify_AUnitWalkingIn_IsShockedOnce_ForItsDamageAndCharged()
    {
        var battle = Started(["A.....c", "......."], new FixedDiceRoller(20, 1, 4),
            ('A', TestContent.Electrician(TestContent.Electrify), P), Foe('c'));
        Assert.True(battle.Use('A', TestContent.Electrify, new GridPos(4, 0)).IsAccepted);
        Assert.True(battle.State.AreaEffects.Has(new GridPos(3, 1), AreaEffect.Electrified));
        battle.EndTurn('A');

        var walk = battle.Move('c', new GridPos(2, 0)); // across three electrified columns

        Assert.Equal([(Id('c'), 4, DamageType.Electric)], walk.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount, d.Type)));
        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.Equal(new GridPos(2, 0), battle.UnitOf('c').Position);
    }

    [Fact]
    public void Electrify_SpreadsThroughConnectedWetCells_ShocksOncePerUnit_UntilTheNextRoundEnds()
    {
        var battle = Started(["A.....", "...,,,", "....,c"], new FixedDiceRoller(20, 1, 3),
            ('A', TestContent.Electrician(TestContent.Electrify), P), Foe('c'));
        battle.Use('A', TestContent.Electrify, new GridPos(3, 0));

        Assert.True(battle.State.AreaEffects.Has(new GridPos(5, 1), AreaEffect.Electrified)); // wet, connected
        Assert.True(battle.State.AreaEffects.Has(new GridPos(4, 2), AreaEffect.Electrified));
        Assert.False(battle.State.AreaEffects.Has(new GridPos(5, 0), AreaEffect.Electrified)); // dry, outside
        Assert.False(battle.State.AreaEffects.Has(new GridPos(5, 2), AreaEffect.Electrified)); // dry: the unit's cell

        var c = battle.UnitOf('c');
        battle.EndTurn('A');
        Assert.Equal(30, c.Hp); // its cell is dry
        battle.Move('c', new GridPos(4, 2));
        Assert.Equal(24, c.Hp); // 3, +3 as the water made it Wet (Electric Vulnerability 3)
        battle.EndTurn('c');
        battle.EndTurn('A');
        Assert.Equal(24, c.Hp); // starting its turn there: the same Electrify shocks it only once
        battle.EndTurn('c'); // the second round end since the cast
        Assert.False(battle.State.AreaEffects.Has(new GridPos(4, 2), AreaEffect.Electrified));
    }

    // ---- Ball Lightning

    [Fact]
    public void BallLightning_AtTheRoundsEnd_StrikesTheNearestChargedEnemy_GroundingIt_AndIsGoneAfterTwo()
    {
        var battle = Started(["A....c.d"], new FixedDiceRoller(20, 1, 1, 20, 15, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.BallLightning), P), Foe('c'), Foe('d'));
        battle.Use('A', TestContent.ChargeField(0), 'c');
        Assert.True(battle.Use('A', TestContent.BallLightning, new GridPos(4, 0)).IsAccepted);
        battle.EndTurn('A');
        battle.EndTurn('c');

        var end = battle.EndTurn('d');

        Assert.Equal([Id('c')], end.Events.OfType<OrbStruck>().Single().Targets);
        Assert.Equal([(Id('c'), 5)], end.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.True(battle.UnitOf('c').HasCondition("scorched"));
        Assert.True(battle.State.AreaEffects.Has(new GridPos(4, 0), AreaEffect.BallLightning));
        battle.EndTurn('A');
        battle.EndTurn('c');
        var second = battle.EndTurn('d');
        Assert.Empty(second.Events.OfType<OrbStruck>()); // no Charged or Wet enemy within 3 now
        Assert.False(battle.State.AreaEffects.Has(new GridPos(4, 0), AreaEffect.BallLightning));
    }

    [Fact]
    public void BallLightning_StrikesEveryChargedEnemyInRange_WithOneRollForAll()
    {
        var battle = Started(["A...c.d"], new FixedDiceRoller(20, 1, 1, 15, 15, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(1), TestContent.BallLightning), P), Foe('c'), Foe('d'));
        battle.Use('A', TestContent.ChargeField(1), new GridPos(5, 0)); // c and d
        Assert.True(battle.Use('A', TestContent.BallLightning, new GridPos(5, 0)).IsAccepted);
        battle.EndTurn('A');
        battle.EndTurn('c');

        var end = battle.EndTurn('d');

        Assert.Equal([Id('c'), Id('d')], end.Events.OfType<OrbStruck>().Single().Targets);
        Assert.Single(end.Events.OfType<DiceRolled>(), r => r.Purpose == RollPurpose.Attack && !r.Repeat);
        Assert.Equal([(Id('c'), 5), (Id('d'), 5)], end.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.True(battle.UnitOf('c').HasCondition("scorched"));
        Assert.True(battle.UnitOf('d').HasCondition("scorched"));
    }

    [Fact]
    public void BallLightning_NeedsAnEmptyCell()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Electrician(TestContent.BallLightning), P), Foe('c'));

        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.BallLightning, 'c').Reason);
    }

    // ---- Grid Collapse

    [Fact]
    public void GridCollapse_StrikesOnlyTheChargedOrWetEnemies_AndGroundsThem()
    {
        var battle = Started(["c.A.d", "..B.."], new FixedDiceRoller(20, 1, 1, 1, 20, 20, 15, 1, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.GridCollapse), P), Foe('c'), Foe('d'),
            ('B', TestContent.Dummy(hp: 30), P));
        battle.Use('A', TestContent.ChargeField(0), 'c');
        battle.Use('A', TestContent.ChargeField(0), 'B'); // a Charged ally isn't struck
        battle.EndTurn('A');
        battle.EndTurn('B'); // initiative ties: the player side first
        battle.EndTurn('c');
        battle.EndTurn('d');

        var result = battle.Use('A', TestContent.GridCollapse, 'A');

        Assert.Equal([(Id('c'), 4)], result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.True(battle.UnitOf('B').HasCondition(Charged));
    }

    [Fact]
    public void GridCollapse_RollsOneAttackAndOneDamageForEveryEnemy()
    {
        var battle = Started(["c.A.d"], new FixedDiceRoller(20, 1, 1, 15, 15, 15, 1, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.GridCollapse), P), Foe('c'), Foe('d'));
        battle.Use('A', TestContent.ChargeField(0), 'c');
        battle.Use('A', TestContent.ChargeField(0), 'd');
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('d');

        var result = battle.Use('A', TestContent.GridCollapse, 'A');

        Assert.Single(result.Events.OfType<DiceRolled>(), r => r.Purpose == RollPurpose.Attack && !r.Repeat);
        Assert.Equal([(Id('c'), 4), (Id('d'), 4)], result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('d').HasCondition(Charged));
    }

    // ---- Capacitor

    [Fact]
    public void Capacitor_RemovesEveryChargeWithinThree_AGainsAStackForEach_AtMostThree()
    {
        var battle = Started(["Acxd...e"], new FixedDiceRoller(20, 1, 1, 1, 1, 15),
            ('A', TestContent.Electrician(TestContent.ChargeField(9), TestContent.Capacitor), P), Foe('c'), Foe('d'), Foe('x'),
            Foe('e'));
        battle.Use('A', TestContent.ChargeField(9), 'A'); // everyone

        Assert.True(battle.Use('A', TestContent.Capacitor, 'A').IsAccepted);

        Assert.Equal(3, battle.UnitOf('A').Conditions.Single(c => c.Definition.Id == "capacitor").Stacks);
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('d').HasCondition(Charged));
        Assert.False(battle.UnitOf('x').HasCondition(Charged)); // a fourth charge: removed, no fourth stack
        Assert.True(battle.UnitOf('e').HasCondition(Charged)); // beyond 3
        Assert.False(battle.UnitOf('c').HasCondition("scorched")); // drawn, not grounded
    }

    [Fact]
    public void Capacitor_AddsADiePerStackToAnyElectricDamage_EvenASpark()
    {
        var spark = TestContent.Spark with { DamageType = DamageType.Electric };
        var battle = Started(["Ac.d.e"], new FixedDiceRoller(20, 1, 1, 1, 15, 15, 1, 1, 1, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(9), TestContent.Capacitor, spark), P),
            Foe('c'), Foe('d'), Foe('e'));
        battle.Use('A', TestContent.ChargeField(9), 'A');
        battle.Use('A', TestContent.Capacitor, 'A'); // A, c and d: 3 stacks
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('d');
        battle.EndTurn('e');

        var result = battle.Use('A', spark, 'e');

        Assert.Equal([(Id('e'), 6)], result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount))); // 4d6 of 1s + 2
        Assert.False(battle.UnitOf('A').HasCondition("capacitor"));
    }

    [Fact]
    public void Capacitor_NeedsACharge()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Electrician(TestContent.Capacitor), P), Foe('c'));

        Assert.Equal(ValidationReason.NoChargeToSpend, battle.Use('A', TestContent.Capacitor, 'A').Reason);
    }

    [Fact]
    public void Capacitor_AddsADiePerStackToTheNextThunderbolt_ThenIsSpent()
    {
        var battle = Started(["Ac.d.e"], new FixedDiceRoller(20, 1, 1, 1, 15, 15, 1, 1, 1, 1, 1, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(9), TestContent.Capacitor, TestContent.Thunderbolt), P),
            Foe('c'), Foe('d'), Foe('e'));
        battle.Use('A', TestContent.ChargeField(9), 'A');
        battle.Use('A', TestContent.Capacitor, 'A'); // A, c and d: 3 stacks
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('d');
        battle.EndTurn('e');

        var result = battle.Use('A', TestContent.Thunderbolt, 'e');

        Assert.Equal([(Id('e'), 8)], result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount))); // 6d6 of 1s + 2
        Assert.False(battle.UnitOf('A').HasCondition("capacitor"));
    }

    // ---- Paralyze and Stunned

    [Fact]
    public void Paralyze_OnAHit_StunsAndGrounds_TheTargetStartsItsNextTurnWithOneTokenLess_AndCantMove()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1, 20, 15),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.Paralyze), P), Foe('c'));
        var full = battle.UnitOf('A').Resources.Tokens;
        battle.Use('A', TestContent.ChargeField(2), 'A'); // A, and c on a roll
        battle.EndTurn('A');
        battle.EndTurn('c');

        var result = battle.Use('A', TestContent.Paralyze, 'c');

        Assert.True(result.IsAccepted);
        Assert.True(battle.UnitOf('c').HasCondition("stunned"));
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.True(battle.UnitOf('c').HasCondition("scorched"));
        Assert.True(battle.UnitOf('A').HasCondition(Charged)); // no Draw: the caster's own charge is kept
        battle.EndTurn('A');
        Assert.Equal(full - 1, battle.UnitOf('c').Resources.Tokens);
        Assert.True(battle.UnitOf('c').HasCondition("stunned"));
        Assert.False(battle.Move('c', new GridPos(1, 0)).IsAccepted); // can't Stride
        battle.EndTurn('c');
        Assert.False(battle.UnitOf('c').HasCondition("stunned"));
    }

    [Fact]
    public void Paralyze_OnAMiss_TheTargetKeepsItsCharge_AndTheManaIsSpent()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1, 20, 2),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.Paralyze), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(2), 'A');
        battle.EndTurn('A');
        battle.EndTurn('c');

        battle.Use('A', TestContent.Paralyze, 'c');

        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('c').HasCondition("stunned"));
        Assert.True(battle.UnitOf('A').HasCondition(Charged));
        Assert.Equal(7, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Paralyze_NeedsOnlyTheTargetsCharge_AndCostsTwoTokens()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1, 20, 15),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Paralyze), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(0), 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');

        var tokens = battle.UnitOf('A').Resources.Tokens;

        Assert.True(battle.Use('A', TestContent.Paralyze, 'c').IsAccepted);
        Assert.Equal(tokens - 2, battle.UnitOf('A').Resources.Tokens);
        Assert.True(battle.UnitOf('c').HasCondition("stunned"));
    }
}
