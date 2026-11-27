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
/// 10 mana) with a lab Charge Field (bonus action, free: every unit in a radius becomes Charged, a d20 per enemy). The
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
    public void ArcDischarge_JumpsThroughAChargedAlly_ToAChargedEnemy_AndGroundsBoth()
    {
        // c is hit; B (ally, 2 from c) conducts; d (1 from B) takes the lightning; e is 3 from d: out of reach.
        var battle = Started(["A..c.Bd..e"], new FixedDiceRoller(20, 1, 1, 1, 1, 20, 20, 20, 15, 3, 3, 4, 4),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.ArcDischarge), P), Foe('c'),
            ('B', TestContent.Dummy(hp: 30), P), Foe('d'), Foe('e'));
        battle.Use('A', TestContent.ChargeField(2), new GridPos(7, 0)); // B, d, e (the ally rolls too)

        var result = battle.Use('A', TestContent.ArcDischarge, 'c');

        Assert.Equal(
            new[] { new LightningJumped(Id('c'), Id('B'), true), new LightningJumped(Id('B'), Id('d'), false) },
            result.Events.OfType<LightningJumped>());
        Assert.Equal(
            new[] { (Id('c'), 8), (Id('d'), 10) },
            result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
        Assert.False(battle.UnitOf('B').HasCondition(Charged));
        Assert.False(battle.UnitOf('d').HasCondition(Charged));
        Assert.True(battle.UnitOf('e').HasCondition(Charged));
        Assert.Equal(30, battle.UnitOf('B').Hp);
    }

    [Fact]
    public void ArcDischarge_HasNoJumpLimit_EachUnitOnce()
    {
        var battle = Started(["A..cdefg"], new FixedDiceRoller(
                20, 1, 1, 1, 1, 1, 20, 20, 20, 20, 20, 15, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.ArcDischarge), P), Foe('c'),
            Foe('d'), Foe('e'), Foe('f'), Foe('g'));
        battle.Use('A', TestContent.ChargeField(2), new GridPos(5, 0)); // c, d, e, f, g

        var result = battle.Use('A', TestContent.ArcDischarge, 'c');

        Assert.Equal(4, result.Events.OfType<LightningJumped>().Count());
        Assert.Equal(5, result.Events.OfType<DamageDealt>().Count());
        Assert.All(new[] { 'c', 'd', 'e', 'f', 'g' }, u => Assert.Equal(26, battle.UnitOf(u).Hp));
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
    public void MagneticAura_ChargesNeighboursAtOnce_AndAUnitThatWalksInto_It()
    {
        var battle = Started([".....", "AB..c"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Electrician(TestContent.MagneticAura), P), ('B', TestContent.Dummy(hp: 30), P), Foe('c'));

        battle.Use('A', TestContent.MagneticAura, 'A');
        Assert.True(battle.UnitOf('B').HasCondition(Charged));
        Assert.False(battle.UnitOf('A').HasCondition(Charged)); // never the holder

        battle.EndTurn('A');
        battle.EndTurn('B');
        var result = battle.Move('c', new GridPos(1, 0));

        Assert.Contains(new ConditionApplied(Id('c'), Charged, "Charged", 2, Id('c')), result.Events);
    }

    [Fact]
    public void MagneticAura_ChargesAUnitStartingItsTurnInReach()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Electrician(TestContent.MagneticAura), P), Foe('c'));
        battle.Use('A', TestContent.MagneticAura, 'A');
        // c was charged by the pulse; its own turn start refreshes it

        var result = battle.EndTurn('A');

        Assert.Contains(result.Events.OfType<ConditionApplied>(), e => e.Unit == Id('c') && e.ConditionId == Charged);
    }

    // ---- Static Bolt

    [Fact]
    public void StaticBolt_ChargesTheTargetOfAnAllysHit()
    {
        var battle = Started(["A.B...c"], new FixedDiceRoller(1, 20, 1, 15, 3),
            ('A', TestContent.Electrician(TestContent.StaticBolt), P), ('B', TestContent.Emberwarden, P), Foe('c'));

        var result = battle.Use('B', TestContent.RecurveBow.Abilities[0], 'c');

        Assert.Contains(result.Events.OfType<ReactionUsed>(), r => r.Reactor == Id('A'));
        Assert.True(battle.UnitOf('c').HasCondition(Charged));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    // ---- Conduit Line

    [Fact]
    public void ConduitLine_HitsEveryEnemyOnTheLine_SparesAllies_AndGroundsEveryone()
    {
        var battle = Started(["A.cfBd"], new FixedDiceRoller(20, 1, 1, 1, 1, 20, 20, 20, 20, 15, 5, 15, 5, 15, 5),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.ConduitLine), P), Foe('c'), Foe('f'),
            ('B', TestContent.Dummy(hp: 30), P), Foe('d'));
        battle.Use('A', TestContent.ChargeField(2), new GridPos(4, 0)); // c, f, B, d (the ally rolls too)

        var result = UsePair(battle, TestContent.ConduitLine, 'c', 'd');

        Assert.True(result.IsAccepted);
        Assert.Equal(new[] { 7, 7, 7 }, result.Events.OfType<DamageDealt>().Select(d => d.Amount));
        Assert.Equal(30, battle.UnitOf('B').Hp);
        Assert.All(new[] { 'c', 'f', 'B', 'd' }, u => Assert.False(battle.UnitOf(u).HasCondition(Charged)));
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

    // ---- Lodestone

    [Fact]
    public void Lodestone_PullsTwoChargedUnitsTogether_AndBothTakeTheCollision()
    {
        var battle = Started(["A.c...d"], new FixedDiceRoller(20, 1, 1, 20, 20, 15, 15, 3, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.Lodestone), P), Foe('c'), Foe('d'));
        battle.Use('A', TestContent.ChargeField(2), new GridPos(4, 0)); // c and d

        var result = UsePair(battle, TestContent.Lodestone, 'c', 'd');

        Assert.True(result.IsAccepted);
        Assert.Equal(new GridPos(5, 0), battle.UnitOf('c').Position);
        Assert.Equal(new GridPos(6, 0), battle.UnitOf('d').Position);
        Assert.Equal(new[] { 8, 8 }, result.Events.OfType<DamageDealt>().Select(d => d.Amount));
        Assert.True(battle.UnitOf('c').HasCondition(Charged)); // magnetism doesn't ground
    }

    [Fact]
    public void Lodestone_AResistedTarget_IsNotPulled_OnlyThePulledOneIsHurt()
    {
        var battle = Started(["A.c...d"], new FixedDiceRoller(20, 1, 1, 20, 20, 1, 15, 3, 3),
            ('A', TestContent.Electrician(TestContent.ChargeField(2), TestContent.Lodestone), P), Foe('c'), Foe('d'));
        battle.Use('A', TestContent.ChargeField(2), new GridPos(4, 0));

        var result = UsePair(battle, TestContent.Lodestone, 'c', 'd');

        Assert.Equal(new GridPos(2, 0), battle.UnitOf('c').Position);
        Assert.Equal(new GridPos(3, 0), battle.UnitOf('d').Position);
        Assert.Equal(new[] { (Id('d'), 8) }, result.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount)));
    }

    // ---- AI

    [Fact]
    public void CasterBrain_PrefersArcDischarge_WhenItWouldJump_ElseSpark()
    {
        var spells = TestContent.Electrician(TestContent.ChargeField(0), TestContent.Spark, TestContent.ArcDischarge);
        var lone = Started(["A...c"], new FixedDiceRoller(20, 1), ('A', spells, E), ('c', TestContent.Dummy(hp: 30), P));
        Assert.Equal(TestContent.Spark.Id, ((UseAbilityCommand)new CasterBrain().ChooseNext(new AiContext(lone.Engine))).Ability);

        var pair = Started(["A...cd"], new FixedDiceRoller(20, 1, 1, 20),
            ('A', spells, E), ('c', TestContent.Dummy(hp: 30), P), ('d', TestContent.Dummy(hp: 30), P));
        pair.Use('A', TestContent.ChargeField(0), new GridPos(5, 0));
        Assert.Equal(
            TestContent.ArcDischarge.Id,
            ((UseAbilityCommand)new CasterBrain().ChooseNext(new AiContext(pair.Engine))).Ability);
    }
}
