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
    public void ArcDischarge_ChainsFromTheLastUnitHit_EachJumpWithItsOwnRollFor1d6_AndGroundsEveryUnitHit()
    {
        // c is hit for 2d6 + 2; d (2 from c) and e (2 from d) are jumped to, a d20 and 1d6 + 2 each
        var battle = Started(["A..c.d.e"], new FixedDiceRoller(20, 1, 1, 1, 20, 20, 20, 15, 3, 3, 15, 4, 15, 1),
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
        Assert.All(new[] { 'c', 'd', 'e' }, u => Assert.False(battle.UnitOf(u).HasCondition(Charged)));
    }

    [Fact]
    public void ArcDischarge_NeverJumpsToAnAlly_AndStopsAfterThreeJumps()
    {
        // B (a Charged ally beside c) is skipped; c → d → e → f, and g is never reached
        var battle = Started(["A..cBdefg"], new FixedDiceRoller(
                20, 1, 1, 1, 1, 1, 1, 20, 20, 20, 20, 20, 20, 15, 1, 1, 15, 1, 15, 1, 15, 1),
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
        var grazed = Started(["A..c.d.e"], new FixedDiceRoller(20, 1, 1, 1, 20, 20, 20, 15, 3, 3, 10, 4),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.ArcDischarge), P), Foe('c'),
            Foe('d'), Foe('e'));
        grazed.Use('A', TestContent.ChargeField(2), new GridPos(5, 0));

        var result = grazed.Use('A', TestContent.ArcDischarge, 'c');

        Assert.Equal([(Id('c'), 8), (Id('d'), 3)], result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.Single(result.Events.OfType<LightningJumped>());
        Assert.True(grazed.UnitOf('d').HasCondition(Charged)); // a Graze doesn't ground
        Assert.True(grazed.UnitOf('e').HasCondition(Charged));

        var missed = Started(["A..c.d.e"], new FixedDiceRoller(20, 1, 1, 1, 20, 20, 20, 15, 3, 3, 2),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.ArcDischarge), P), Foe('c'),
            Foe('d'), Foe('e'));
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

    // ---- Magnetic Aura

    [Fact]
    public void MagneticAura_ChargesTheBearer_AndUnitsWithinTwo_AtOnce_AndAUnitThatWalksIntoIt()
    {
        var battle = Started(["......", "AB.d.c"], new FixedDiceRoller(20, 1, 1, 1),
            ('A', TestContent.Electrician(TestContent.MagneticAura), P), ('B', TestContent.Dummy(hp: 30), P), Foe('d'),
            Foe('c'));

        battle.Use('A', TestContent.MagneticAura, 'A');
        Assert.True(battle.UnitOf('A').HasCondition(Charged));
        Assert.True(battle.UnitOf('B').HasCondition(Charged));
        Assert.False(battle.UnitOf('d').HasCondition(Charged)); // 3 away

        battle.EndTurn('A');
        battle.EndTurn('B');
        var result = battle.Move('d', new GridPos(2, 1));

        Assert.Contains(new ConditionApplied(Id('d'), Charged, "Charged", 2, Id('d')), result.Events);
    }

    [Fact]
    public void MagneticAura_ChargesTheBearer_AndAUnitInReach_AtTheStartOfTheirTurns()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Electrician(TestContent.MagneticAura), P), Foe('c'));
        battle.Use('A', TestContent.MagneticAura, 'A');

        var theirs = battle.EndTurn('A');
        var mine = battle.EndTurn('c');

        Assert.Contains(theirs.Events.OfType<ConditionApplied>(), e => e.Unit == Id('c') && e.ConditionId == Charged);
        Assert.Contains(mine.Events.OfType<ConditionApplied>(), e => e.Unit == Id('A') && e.ConditionId == Charged);
    }

    // ---- Static Charge

    [Fact]
    public void StaticCharge_OnAnAlly_ItsNextShotChargesTheTarget_ThenItEnds()
    {
        var battle = Started(["A.B...c"], new FixedDiceRoller(20, 1, 1, 15, 3),
            ('A', TestContent.Electrician(TestContent.StaticCharge), P), ('B', TestContent.Emberwarden, P), Foe('c'));

        Assert.True(battle.Use('A', TestContent.StaticCharge, 'B').IsAccepted);
        Assert.True(battle.UnitOf('B').HasCondition("static_charge"));
        battle.EndTurn('A');
        battle.Use('B', TestContent.RecurveBow.Abilities[0], 'c');

        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('B').HasCondition("static_charge"));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void StaticCharge_AlsoChargesWithAMeleeBlow()
    {
        var battle = Started(["A.Bc"], new FixedDiceRoller(20, 1, 1, 15, 3),
            ('A', TestContent.Electrician(TestContent.StaticCharge), P), ('B', TestContent.Dummy(hp: 30), P), Foe('c'));
        battle.Use('A', TestContent.StaticCharge, 'B');
        battle.EndTurn('A');

        Assert.True(battle.Use('B', TestContent.Strike, 'c').IsAccepted);

        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('B').HasCondition("static_charge"));
    }

    [Fact]
    public void StaticCharge_IsUsedUpByAMiss_AndLastsUntilTheEndOfTheCastersNextTurn()
    {
        var missed = Started(["A.B...c"], new FixedDiceRoller(20, 1, 1, 2),
            ('A', TestContent.Electrician(TestContent.StaticCharge), P), ('B', TestContent.Emberwarden, P), Foe('c'));
        missed.Use('A', TestContent.StaticCharge, 'B');
        missed.EndTurn('A');
        missed.Use('B', TestContent.RecurveBow.Abilities[0], 'c');

        Assert.False(missed.UnitOf('B').HasCondition("static_charge"));
        Assert.False(missed.UnitOf('c').HasCondition(Charged));

        var unused = Started(["A.B...c"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Electrician(TestContent.StaticCharge), P), ('B', TestContent.Emberwarden, P), Foe('c'));
        unused.Use('A', TestContent.StaticCharge, 'B');
        unused.EndTurn('A');
        unused.EndTurn('B');
        unused.EndTurn('c');
        Assert.True(unused.UnitOf('B').HasCondition("static_charge"));
        unused.EndTurn('A');
        Assert.False(unused.UnitOf('B').HasCondition("static_charge"));
    }

    // ---- Jolt and Draw

    [Fact]
    public void Jolt_DrawsTheReactorsCharge_TheAttackIsLost_AndTheAttackerTakes1d4PlusMightElectric()
    {
        var battle = Started(["...cA."], new FixedDiceRoller(20, 1, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Jolt), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(0), 'A'); // only A: no roll on oneself
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, 'A');

        Assert.True(result.IsAccepted);
        Assert.Contains(result.Events.OfType<ReactionUsed>(), r => r.Reactor == Id('A') && r.Trigger == ReactionTrigger.MeleeAttack);
        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.Equal(
            [(Id('c'), 5, DamageType.Electric)],
            result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount, d.Type)));
        Assert.Equal(new GridPos(3, 0), battle.UnitOf('c').Position);
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        Assert.False(battle.UnitOf('c').HasCondition("scorched")); // it wasn't Charged: nothing to ground
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Jolt_AnAttackerStillCharged_IsGrounded_ItLosesChargedAndIsScorched()
    {
        var battle = Started(["...cA."], new FixedDiceRoller(20, 1, 20, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(1), TestContent.Jolt), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(1), 'A'); // A, and c on a roll
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, 'A'); // Jolt draws A's own charge first

        Assert.Equal(
            [(Id('c'), 5, DamageType.Electric)],
            result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount, d.Type)));
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.True(battle.UnitOf('c').HasCondition("scorched"));
    }

    [Fact]
    public void Jolt_CanDrawTheAttackersOwnCharge_ThenItIsNotGrounded()
    {
        var battle = Started(["...cA."], new FixedDiceRoller(20, 1, 20, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Jolt), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(0), 'c');
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, 'A');

        Assert.Single(result.Events.OfType<ReactionUsed>());
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('c').HasCondition("scorched"));
    }

    [Fact]
    public void Jolt_IsNotOffered_WithNoChargeWithin2_OrAgainstARangedAttack()
    {
        var ranged = Started(["c...A."], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Jolt), P), Foe('c'));
        ranged.Use('A', TestContent.ChargeField(0), 'A');
        ranged.EndTurn('A');
        var shot = ranged.Use('c', TestContent.Bow, 'A');

        Assert.Empty(shot.Events.OfType<ReactionUsed>());
        Assert.True(ranged.UnitOf('A').HasCondition(Charged));

        var uncharged = Started(["...cA."], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Electrician(TestContent.Jolt), P), Foe('c'));
        uncharged.EndTurn('A');
        var blow = uncharged.Use('c', TestContent.Strike, 'A');

        Assert.Empty(blow.Events.OfType<ReactionUsed>());
        Assert.Single(blow.Events.OfType<AttackRolled>());
    }

    [Fact]
    public void Draw_SuggestsYourOwnCharge_ThenTheNearestAllys_ThenTheNearestEnemys_AllWithin2()
    {
        var battle = Started(["B.A.c", "....."], new FixedDiceRoller(20, 1, 1, 20, 20),
            ('A', TestContent.Electrician(TestContent.ChargeField(0)), P), ('B', TestContent.Dummy(hp: 30), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(0), 'c');
        battle.Use('A', TestContent.ChargeField(0), 'B');
        var a = battle.UnitOf('A');

        Assert.Equal([Id('B'), Id('c')], new ChargeCost(1).Sources(battle.State, a).Select(u => u.Id));
        Assert.Equal(Id('B'), new ChargeCost(1).Plan(a, battle.State).SpentConditions.Single().Unit);
        Assert.Equal(2, new ChargeCost(1, Draw: 2).Plan(a, battle.State).SpentConditions.Count);
        Assert.Equal(
            ValidationReason.NoChargeToSpend, new ChargeCost(1, Draw: 3).Plan(a, battle.State).Reason);
        Assert.Equal( // picked first: the enemy's charge
            Id('c'), new ChargeCost(1).Plan(a, battle.State, [battle.UnitOf('c').Position]).SpentConditions.Single().Unit);
    }

    // ---- Conduit Line

    [Fact]
    public void ConduitLine_HitsEveryUnitOnTheLine_AlliesIncluded_AndGroundsEveryUnitHit()
    {
        var battle = Started(["A.cfBd"], new FixedDiceRoller(20, 1, 1, 1, 1, 20, 20, 20, 20, 15, 5, 15, 5, 15, 5, 15, 5),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.ConduitLine), P), Foe('c'), Foe('f'),
            ('B', TestContent.Dummy(hp: 30), P), Foe('d'));
        battle.Use('A', TestContent.ChargeField(2), new GridPos(4, 0)); // c, f, B, d (the ally rolls too)

        var result = UsePair(battle, TestContent.ConduitLine, 'c', 'd');

        Assert.True(result.IsAccepted);
        Assert.Equal(new[] { 7, 7, 7, 7 }, result.Events.OfType<DamageDealt>().Select(d => d.Amount));
        Assert.Equal(23, battle.UnitOf('B').Hp);
        Assert.All(new[] { 'c', 'f', 'B', 'd' }, u => Assert.False(battle.UnitOf(u).HasCondition(Charged)));
    }

    [Fact]
    public void ConduitLine_AUnitItMisses_IsUnharmed_AndStaysCharged()
    {
        var battle = Started(["A.cfd"], new FixedDiceRoller(20, 1, 1, 1, 20, 20, 20, 15, 5, 2, 15, 5),
            ('A', TestContent.Electrician(TestContent.ChargeField(1), TestContent.ConduitLine), P), Foe('c'), Foe('f'),
            Foe('d'));
        battle.Use('A', TestContent.ChargeField(1), new GridPos(3, 0)); // c, f, d

        UsePair(battle, TestContent.ConduitLine, 'c', 'd');

        Assert.Equal(30, battle.UnitOf('f').Hp);
        Assert.True(battle.UnitOf('f').HasCondition(Charged));
        Assert.False(battle.UnitOf('d').HasCondition(Charged));
    }

    [Fact]
    public void ConduitLine_NeedsTwoChargedTargets()
    {
        var battle = Started(["A.c..d"], new FixedDiceRoller(20, 1, 1, 20),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.ConduitLine), P), Foe('c'), Foe('d'));
        battle.Use('A', TestContent.ChargeField(0), new GridPos(2, 0)); // only c

        Assert.Equal(ValidationReason.SecondTargetMissing, battle.Use('A', TestContent.ConduitLine, 'c').Reason);
        Assert.Equal(ValidationReason.TargetLacksCondition, UsePair(battle, TestContent.ConduitLine, 'c', 'd').Reason);
        Assert.Equal(ValidationReason.TargetLacksCondition, UsePair(battle, TestContent.ConduitLine, 'd', 'c').Reason);
        Assert.Contains(new GridPos(2, 0), battle.Engine.GetTargetingArea(Id('A'), TestContent.ConduitLine.Id).ValidTargets);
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
    public void ForkedSpark_RollsAgainstTwoEnemiesSeparately_AndChargesEach()
    {
        var battle = Started(["A.c.d"], new FixedDiceRoller(20, 1, 1, 15, 3, 15, 4),
            ('A', TestContent.Electrician(TestContent.ForkedSpark), P), Foe('c'), Foe('d'));

        var result = UsePair(battle, TestContent.ForkedSpark, 'c', 'd');

        Assert.True(result.IsAccepted);
        Assert.Equal(2, result.Events.OfType<AttackRolled>().Count());
        Assert.Equal([(Id('c'), 5), (Id('d'), 6)], result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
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

    // ---- Arc Step

    [Fact]
    public void ArcStep_TeleportsBesideAChargedUnit_SpendingItsCharge_WithNoOpportunityAttack()
    {
        var battle = Started(["A...c.", "b....."], new FixedDiceRoller(20, 1, 1, 20),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.ArcStep), P), Foe('b'), Foe('c'));
        battle.Use('A', TestContent.ChargeField(0), 'c');

        var result = battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), TestContent.ArcStep.Id, battle.UnitOf('c').Position, new GridPos(5, 0)));

        Assert.True(result.IsAccepted);
        Assert.Equal(new GridPos(5, 0), battle.UnitOf('A').Position);
        Assert.Single(result.Events.OfType<UnitTeleported>());
        Assert.Empty(result.Events.OfType<OpportunityAttackMade>());
        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('c').HasCondition("scorched")); // spent, not grounded
    }

    [Fact]
    public void ArcStep_LandsOnlyNextToItsTarget_AndNeedsItCharged()
    {
        var battle = Started(["A...c."], new FixedDiceRoller(20, 1, 20),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.ArcStep), P), Foe('c'));
        var cell = battle.UnitOf('c').Position;

        Assert.False(battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), TestContent.ArcStep.Id, cell, new GridPos(5, 0))).IsAccepted); // not Charged yet
        battle.Use('A', TestContent.ChargeField(0), 'c');
        Assert.Equal(
            ValidationReason.InvalidDestination,
            battle.Engine.Execute(new UseAbilityCommand(Id('A'), TestContent.ArcStep.Id, cell, new GridPos(2, 0))).Reason);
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
        Assert.Equal(27, c.Hp);
        battle.EndTurn('c');
        battle.EndTurn('A');
        Assert.Equal(27, c.Hp); // starting its turn there: the same Electrify shocks it only once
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

        Assert.Equal(Id('c'), end.Events.OfType<OrbStruck>().Single().Target);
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

    // ---- Superconductor

    [Fact]
    public void Superconductor_YourLightningJumpsThroughTheAllyHarmlessly_AndTheJumpLeavingItDeals1d6More()
    {
        var battle = Started(["A..cBd"], new FixedDiceRoller(20, 1, 1, 1, 20, 15, 1, 1, 15, 1, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Superconductor, TestContent.ArcDischarge), P),
            Foe('c'), ('B', TestContent.Dummy(hp: 30), P), Foe('d'));
        battle.Use('A', TestContent.ChargeField(0), 'd');
        battle.Use('A', TestContent.Superconductor, 'B');
        battle.EndTurn('A');
        battle.EndTurn('B'); // initiative ties: the player side first
        battle.EndTurn('c');
        battle.EndTurn('d');

        var result = battle.Use('A', TestContent.ArcDischarge, 'c');

        Assert.Equal(
            [(Id('c'), Id('B')), (Id('B'), Id('d'))],
            result.Events.OfType<LightningJumped>().Select(j => (j.From, j.To)));
        Assert.Equal([(Id('c'), 4), (Id('d'), 4)], result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.True(battle.UnitOf('B').HasCondition("superconductor"));
        Assert.False(battle.UnitOf('d').HasCondition(Charged));
    }

    // ---- Paralyze and Stunned

    [Fact]
    public void Paralyze_OnAHit_StunsAndGrounds_AndTheTargetStartsItsNextTurnWithOneTokenLess()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1, 20, 15),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.Paralyze), P), Foe('c'));
        var full = battle.UnitOf('A').Resources.Tokens;
        battle.Use('A', TestContent.ChargeField(2), 'A'); // A, and c on a roll
        battle.EndTurn('A');
        battle.EndTurn('c');

        var result = battle.Use('A', TestContent.Paralyze, 'c'); // draws A's own charge

        Assert.True(result.IsAccepted);
        Assert.True(battle.UnitOf('c').HasCondition("stunned"));
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.True(battle.UnitOf('c').HasCondition("scorched"));
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        battle.EndTurn('A');
        Assert.Equal(full - 1, battle.UnitOf('c').Resources.Tokens);
        Assert.False(battle.UnitOf('c').HasCondition("stunned"));
    }

    [Fact]
    public void Paralyze_OnAMiss_TheTargetKeepsItsCharge_ButTheDrawnChargeIsSpent()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1, 20, 2),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.Paralyze), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(2), 'A');
        battle.EndTurn('A');
        battle.EndTurn('c');

        battle.Use('A', TestContent.Paralyze, 'c');

        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('c').HasCondition("stunned"));
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        Assert.Equal(7, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Paralyze_CantDrawItsTargetsOwnCharge()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1, 20),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Paralyze), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(0), 'c');
        battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.Equal(ValidationReason.NoChargeToSpend, battle.Use('A', TestContent.Paralyze, 'c').Reason);
    }
}
