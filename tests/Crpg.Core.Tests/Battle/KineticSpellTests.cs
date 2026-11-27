using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The M18 Kinetic spells (Rulebook §10). 'K' is a kineticist: the test mage (Might 2, Finesse 0, 10 mana,
/// Defense 12, 20 HP) with a Longsword (1d8). It earns kinetic by walking first. 'c' is a dummy (Defense 12, Strike 1d6+2).
/// </summary>
public sealed class KineticSpellTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static IEnumerable<Type> Shape(IEnumerable<IBattleEvent> events) =>
        events.Where(e => e is not ResourceChanged and not DiceRolled).Select(e => e.GetType());

    // ---- Surge

    [Fact]
    public void Surge_CostsAToken_EndsTheStride_AndGivesEveryLaterStrideTwoPoints()
    {
        var battle = Started(["K.........c"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Kineticist(TestContent.Surge), P), ('c', TestContent.Dummy(), E));
        battle.Move('K', new GridPos(2, 0));

        var result = battle.Use('K', TestContent.Surge, 'K');

        Assert.True(result.IsAccepted);
        Assert.Contains(new MovePointsGained(Id('K'), 2, 2), result.Events);
        var k = battle.UnitOf('K');
        Assert.Equal(0, k.Resources.MovePoints); // the Stride under way ended: its 4 points are lost
        Assert.Equal(2, k.Resources.StrideBonus);
        Assert.Equal(1, k.Resources.Tokens);
        Assert.Equal(8, k.StridePerToken);
        Assert.Equal(0, k.Kinetic.Value);
        Assert.Equal(9, k.Mana.Value);
    }

    [Fact]
    public void SurgeSteps_GiveNoKinetic()
    {
        // each Stride ending 2+ cells away gives +2; the second one's distance is measured without its Surge steps
        var battle = Started(["K...........c"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Kineticist(TestContent.Surge), P), ('c', TestContent.Dummy(), E));
        battle.Move('K', new GridPos(2, 0));
        battle.Use('K', TestContent.Surge, 'K');

        battle.Move('K', new GridPos(10, 0)); // a new Stride: 6 own steps, then the 2 Surge ones

        var k = battle.UnitOf('K');
        Assert.Equal(2 - 2 + 2, k.Kinetic.Value); // first Stride +2, Surge costs 2, the second Stride +2
        Assert.Equal(0, k.Resources.MovePoints);
        Assert.Equal(0, k.Resources.SpellMovePoints);
    }

    // ---- Momentum Strike

    [Theory]
    [InlineData(6, 2)]
    [InlineData(5, 1)] // the 2 points left over add nothing
    [InlineData(3, 1)]
    public void MomentumStrike_SpendsAllKinetic_AndAdds1d4PerThree_WithoutKineticFromTheHit(int steps, int dice)
    {
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { KineticPerStride = steps } };
        var rolls = new[] { 20, 1, 15, 5 }.Concat(Enumerable.Repeat(3, dice)).ToArray(); // d8 5, each d4 3
        var battle = Started(["K" + new string('.', steps) + "c"], new FixedDiceRoller(rolls), rules,
            ('K', TestContent.Kineticist(TestContent.MomentumStrike), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Move('K', new GridPos(steps, 0)); // this Stride gives `steps` kinetic, beside c

        var preview = battle.Engine.PreviewAbility(Id('K'), TestContent.MomentumStrike.Id, new GridPos(steps + 1, 0));
        var result = battle.Use('K', TestContent.MomentumStrike, 'c');

        Assert.Equal((1 + dice + 2, 8 + (4 * dice) + 2), (preview.MinDamage, preview.MaxDamage));
        Assert.True(result.IsAccepted);
        var damage = result.Events.OfType<DamageDealt>().Single();
        Assert.Equal(5 + (3 * dice) + 2, damage.Amount);
        Assert.Equal(DamageType.Physical, damage.Type);
        Assert.Equal(0, battle.UnitOf('K').Kinetic.Value);
        Assert.Equal(9, battle.UnitOf('K').Mana.Value);
    }

    [Fact]
    public void MomentumStrike_Critical_DoublesTheBonusDice()
    {
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { KineticPerStride = 6 } };
        var battle = Started(["K......c"], new FixedDiceRoller(20, 1, 20, 5, 5, 3, 3, 3, 3), rules,
            ('K', TestContent.Kineticist(TestContent.MomentumStrike), P), ('c', TestContent.Dummy(hp: 40), E));
        battle.Move('K', new GridPos(6, 0)); // 6 kinetic: 2d4

        var result = battle.Use('K', TestContent.MomentumStrike, 'c');

        Assert.Equal(5 + 5 + (4 * 3) + 2, result.Events.OfType<DamageDealt>().Single().Amount); // 2d8 + 4d4 + Might
    }

    [Fact]
    public void MomentumStrike_NeedsThreeKinetic_AndAMeleeAttack()
    {
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { KineticPerStride = 2 } };
        var two = Started(["K..c"], new FixedDiceRoller(20, 1), rules,
            ('K', TestContent.Kineticist(TestContent.MomentumStrike), P), ('c', TestContent.Dummy(), E));
        two.Move('K', new GridPos(2, 0)); // 2 kinetic: one short
        Assert.Equal(ValidationReason.NotEnoughResources, two.Use('K', TestContent.MomentumStrike, 'c').Reason);

        var armed = Started(["Kc"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Kineticist(TestContent.MomentumStrike), P), ('c', TestContent.Dummy(), E));
        var unarmed = Started(["Kc"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Arcwright() with { Spells = [TestContent.MomentumStrike] }, P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.NotEnoughResources, armed.Use('K', TestContent.MomentumStrike, 'c').Reason);
        Assert.Equal(ValidationReason.NoMeleeAttack, unarmed.Use('K', TestContent.MomentumStrike, 'c').Reason);
    }

    // ---- Arrest

    [Fact]
    public void Arrest_StopsTheTargetsReactions_AndHalvesItsNextStride()
    {
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { KineticPerStride = 3 } };
        var battle = Started(["K...c"], new FixedDiceRoller(20, 1, 15), rules,
            ('K', TestContent.Kineticist(TestContent.Arrest), P), ('c', TestContent.Dummy(), E));
        battle.Move('K', new GridPos(3, 0)); // 3 kinetic (this test's rules), beside c

        var cast = battle.Use('K', TestContent.Arrest, 'c');
        var walk = battle.Move('K', new GridPos(0, 0)); // out of c's reach: no opportunity attack
        battle.EndTurn('K');

        Assert.Contains(new ConditionApplied(Id('c'), "arrested", "Arrested", 1, Id('c')), cast.Events);
        Assert.Empty(walk.Events.OfType<OpportunityAttackMade>());
        Assert.Equal(3, battle.UnitOf('c').StridePerToken); // Stride 6 halved for each Stride action
        Assert.False(battle.UnitOf('c').CanReact);
        var end = battle.EndTurn('c');
        Assert.Contains(new ConditionRemoved(Id('c'), "arrested", "Arrested"), end.Events);
        Assert.True(battle.UnitOf('c').CanReact);
    }

    // ---- Accelerate Shot

    /// <summary>Arcwright 'M' (Accelerate Shot) walks 4 cells (4 kinetic, 2 after its turn's decay) beside the Emberwarden 'S'.</summary>
    private static TestBattle EmberwardenWithAccelerator(ReactionPolicy policy, params int[] rolls)
    {
        var battle = StartedWith(["M....S...c"], new FixedDiceRoller([20, 10, 1, .. rolls]), policy,
            ('M', TestContent.Kineticist(TestContent.AccelerateShot), P), ('S', TestContent.Emberwarden, P),
            ('c', TestContent.Dummy(hp: 30), E));
        battle.Move('M', new GridPos(4, 0));
        battle.EndTurn('M');
        Assert.Equal(2, battle.UnitOf('M').Kinetic.Value);
        return battle;
    }

    [Fact]
    public void AccelerateShot_GivesAnAllysArrowPlusTwoToHitAndOneD4()
    {
        var battle = EmberwardenWithAccelerator(AlwaysReact, 7, 3, 2); // 7 + 4 + 2 = 13 vs 12; 3 + 2 + Might 2

        var result = battle.Use('S', TestContent.RecurveBow.Abilities[0], 'c');

        var used = result.Events.OfType<ReactionUsed>().Single();
        Assert.Equal((Id('M'), ReactionTrigger.ProjectileAttack, Id('S')), (used.Reactor, used.Trigger, used.Source));
        var roll = result.Events.OfType<DiceRolled>().First(d => d.Purpose == RollPurpose.Attack);
        Assert.Equal(4 + 2, roll.Modifier);
        Assert.True(result.Events.OfType<AttackRolled>().Single().Hit);
        Assert.Equal(7, result.Events.OfType<DamageDealt>().Single().Amount);
        var arcwright = battle.UnitOf('M');
        Assert.False(arcwright.HasReaction);
        Assert.Equal((0, 9), (arcwright.Kinetic.Value, arcwright.Mana.Value));
    }

    [Fact]
    public void AccelerateShot_IsAskedBeforeTheRoll_AndDecliningKeepsTheReaction()
    {
        var battle = EmberwardenWithAccelerator(AskEveryReaction, 3);

        var shot = battle.Use('S', TestContent.RecurveBow.Abilities[0], 'c');
        var rest = battle.React(false);

        Assert.Equal(ReactionTrigger.ProjectileAttack, shot.Pending?.Trigger);
        Assert.Empty(shot.Events.OfType<DiceRolled>());
        Assert.Equal(RollOutcome.Miss, rest.Events.OfType<AttackRolled>().Single().Outcome); // 3 + 4 = 7 vs 12
        Assert.True(battle.UnitOf('M').HasReaction);
    }

    // ---- Deflect

    /// <summary>Kineticist 'K' (Deflect) walks 4 cells (2 kinetic after decay); the enemy Emberwarden 'S' shoots it next.</summary>
    private static TestBattle DeflectorUnderFire(params int[] rolls)
    {
        var battle = Started(["K.........S"], new FixedDiceRoller([20, 1, .. rolls]),
            ('K', TestContent.Kineticist(TestContent.Deflect), P), ('S', TestContent.Emberwarden, E));
        battle.Move('K', new GridPos(4, 0));
        battle.EndTurn('K');
        return battle;
    }

    [Fact]
    public void Deflect_TurnsAProjectileGrazeIntoAMiss()
    {
        var battle = DeflectorUnderFire(7); // 7 + 4 = 11 grazes Defense 12, misses 16

        var result = battle.Use('S', TestContent.RecurveBow.Abilities[0], 'K');

        Assert.Equal(
            new[] { typeof(AbilityUsed), typeof(ItemConsumed), typeof(ReactionUsed), typeof(AttackDeflected), typeof(AttackRolled) },
            Shape(result.Events));
        var rolled = result.Events.OfType<AttackRolled>().Single();
        Assert.Equal(RollOutcome.Miss, rolled.Outcome);
        Assert.Equal(12 + 4, rolled.TargetDefense);
        Assert.Equal(20, battle.UnitOf('K').Hp);
        Assert.False(battle.UnitOf('K').HasReaction);
    }

    [Fact]
    public void Deflect_TurnsAHitIntoAGraze_WhichStillDealsHalf()
    {
        var battle = DeflectorUnderFire(10, 4); // 10 + 4 = 14 hits Defense 12, grazes 16

        var result = battle.Use('S', TestContent.RecurveBow.Abilities[0], 'K');

        Assert.Equal(RollOutcome.Graze, result.Events.OfType<AttackRolled>().Single().Outcome);
        Assert.True(battle.UnitOf('K').Hp < 20);
    }

    [Fact]
    public void Deflect_DowngradesANatural20Critical_ToAHit()
    {
        var battle = DeflectorUnderFire(20, 3); // without Deflect: two d6

        var result = battle.Use('S', TestContent.RecurveBow.Abilities[0], 'K');

        Assert.Equal(RollOutcome.Hit, result.Events.OfType<AttackRolled>().Single().Outcome);
        Assert.Single(result.Events.OfType<AttackDeflected>());
    }

    [Theory]
    [InlineData(new[] { 15, 3 })] // 19 hits Defense 12 + 4 anyway
    [InlineData(new[] { 1 })]     // a natural 1 misses: nothing to deflect
    public void Deflect_IsNotOffered_WhenItWouldNotChangeTheOutcome(int[] rolls)
    {
        var battle = DeflectorUnderFire(rolls);

        var result = battle.Use('S', TestContent.RecurveBow.Abilities[0], 'K');

        Assert.Empty(result.Events.OfType<ReactionUsed>());
        Assert.True(battle.UnitOf('K').HasReaction);
    }

    // ---- Absorb Impact

    [Fact]
    public void AbsorbImpact_ReducesMeleeDamage_AndTurnsItIntoKinetic()
    {
        var battle = Started(["cK"], new FixedDiceRoller(20, 1, 15, 5, 4), // hit, 5 + 2 = 7, absorb 4
            ('c', TestContent.Dummy(), E), ('K', TestContent.Kineticist(TestContent.AbsorbImpact), P));

        var result = battle.Use('c', TestContent.Strike, 'K');

        Assert.Contains(new DamageAbsorbed(Id('K'), 7, 4), result.Events);
        Assert.Equal(3, result.Events.OfType<DamageDealt>().Single().Amount);
        var k = battle.UnitOf('K');
        Assert.Equal((17, 4, 9), (k.Hp, k.Kinetic.Value, k.Mana.Value));
        Assert.False(k.HasReaction);
    }

    [Fact]
    public void AbsorbImpact_IgnoresRangedHits()
    {
        var battle = Started(["c.K"], new FixedDiceRoller(20, 1, 15, 3),
            ('c', TestContent.Dummy(), E), ('K', TestContent.Kineticist(TestContent.AbsorbImpact), P));

        var result = battle.Use('c', TestContent.Bow, 'K');

        Assert.Empty(result.Events.OfType<ReactionUsed>());
        Assert.Equal(17, battle.UnitOf('K').Hp);
    }

    // ---- Content rules (setup)

    [Fact]
    public void Setup_RejectsAKineticSpellThatNeitherCostsNorProducesKinetic()
    {
        var manaOnly = TestContent.Arrest with
        {
            Spell = TestContent.Arrest.Spell! with { Cost = new ManaCost(1) },
        };

        Assert.Throws<ArgumentException>(() => Create(["Kc"], new FixedDiceRoller(),
            ('K', TestContent.Kineticist(manaOnly), P), ('c', TestContent.Dummy(), E)));
    }

    [Fact]
    public void Setup_RejectsAReactionSpellWithAnotherEffect()
    {
        var mixed = TestContent.Deflect with
        {
            Spell = TestContent.Deflect.Spell! with { Effects = [new DeflectEffect(4), new SurgeEffect(2)] },
        };

        Assert.Throws<ArgumentException>(() => Create(["Kc"], new FixedDiceRoller(),
            ('K', TestContent.Kineticist(mixed), P), ('c', TestContent.Dummy(), E)));
    }
}
