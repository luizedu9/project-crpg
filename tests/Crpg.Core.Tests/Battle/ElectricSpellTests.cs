using Crpg.Core.Abilities;
using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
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
            ('c', TestContent.Dummy(hp: 30), P), ('A', TestContent.Dummy(hp: 30), E));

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

    // ---- Static Bolt

    [Fact]
    public void StaticBolt_OnAnAlly_ItsNextShotChargesTheTarget_ThenItEnds()
    {
        var battle = Started(["A.B...c"], new FixedDiceRoller(20, 1, 1, 15, 3),
            ('A', TestContent.Electrician(TestContent.StaticBolt), P), ('B', TestContent.Emberwarden, P), Foe('c'));

        Assert.True(battle.Use('A', TestContent.StaticBolt, 'B').IsAccepted);
        Assert.True(battle.UnitOf('B').HasCondition("static_bolt"));
        battle.EndTurn('A');
        battle.Use('B', TestContent.RecurveBow.Abilities[0], 'c');

        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('B').HasCondition("static_bolt"));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void StaticBolt_IsUsedUpByAMiss_AndLastsUntilTheEndOfTheCastersNextTurn()
    {
        var missed = Started(["A.B...c"], new FixedDiceRoller(20, 1, 1, 2),
            ('A', TestContent.Electrician(TestContent.StaticBolt), P), ('B', TestContent.Emberwarden, P), Foe('c'));
        missed.Use('A', TestContent.StaticBolt, 'B');
        missed.EndTurn('A');
        missed.Use('B', TestContent.RecurveBow.Abilities[0], 'c');

        Assert.False(missed.UnitOf('B').HasCondition("static_bolt"));
        Assert.False(missed.UnitOf('c').HasCondition(Charged));

        var unused = Started(["A.B...c"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Electrician(TestContent.StaticBolt), P), ('B', TestContent.Emberwarden, P), Foe('c'));
        unused.Use('A', TestContent.StaticBolt, 'B');
        unused.EndTurn('A');
        unused.EndTurn('B');
        unused.EndTurn('c');
        Assert.True(unused.UnitOf('B').HasCondition("static_bolt"));
        unused.EndTurn('A');
        Assert.False(unused.UnitOf('B').HasCondition("static_bolt"));
    }

    // ---- Repel

    [Fact]
    public void Repel_ChargedTarget_SlidesTheMeleeAttackerTwoAway_TheAttackIsLost_AndTheChargeIsSpent()
    {
        var battle = Started(["...cA."], new FixedDiceRoller(20, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Repel), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(0), 'A'); // only A: no roll on oneself
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, 'A');

        Assert.True(result.IsAccepted);
        Assert.Contains(result.Events.OfType<ReactionUsed>(), r => r.Reactor == Id('A') && r.Trigger == ReactionTrigger.MeleeAttack);
        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.Empty(result.Events.OfType<DamageDealt>());
        Assert.Equal(new GridPos(1, 0), battle.UnitOf('c').Position);
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Repel_AChargedAttacker_LosesItsCharge_AndTakes1d4PlusMightElectric()
    {
        var battle = Started(["...cA."], new FixedDiceRoller(20, 1, 20, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(1), TestContent.Repel), P), Foe('c'));
        battle.Use('A', TestContent.ChargeField(1), 'A'); // A, and c on a roll
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, 'A');

        Assert.Equal(
            [(Id('c'), 5, DamageType.Electric)],
            result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount, d.Type)));
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
    }

    [Fact]
    public void Repel_IsNotOffered_WithoutCharged_OrAgainstARangedAttack()
    {
        var ranged = Started(["c...A."], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Electrician(TestContent.ChargeField(0), TestContent.Repel), P), Foe('c'));
        ranged.Use('A', TestContent.ChargeField(0), 'A');
        ranged.EndTurn('A');
        var shot = ranged.Use('c', TestContent.Bow, 'A');

        Assert.Empty(shot.Events.OfType<ReactionUsed>());
        Assert.True(ranged.UnitOf('A').HasCondition(Charged));

        var uncharged = Started(["...cA."], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Electrician(TestContent.Repel), P), Foe('c'));
        uncharged.EndTurn('A');
        var blow = uncharged.Use('c', TestContent.Strike, 'A');

        Assert.Empty(blow.Events.OfType<ReactionUsed>());
        Assert.Single(blow.Events.OfType<AttackRolled>());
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
}
