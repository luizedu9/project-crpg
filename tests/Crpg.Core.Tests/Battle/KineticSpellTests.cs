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
/// The M18 Kinetic spells (MAGIC_SPEC §7.7–§7.12). 'K' is a kineticist: the test mage (Might 2, Finesse 0, 10 mana,
/// AC 12, 20 HP) with a Longsword (1d8). It earns kinetic by walking first. 'c' is a dummy (AC 12, Strike 1d6+2).
/// </summary>
public sealed class KineticSpellTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static IEnumerable<Type> Shape(IEnumerable<IBattleEvent> events) =>
        events.Where(e => e is not ResourceChanged and not DiceRolled).Select(e => e.GetType());

    // ---- Haste

    [Fact]
    public void Haste_SpendsTheBonusAction_AndGivesTwoMovePoints()
    {
        var battle = Started(["K.........c"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Kineticist(TestContent.Haste), P), ('c', TestContent.Dummy(), E));
        battle.Move('K', new GridPos(2, 0));

        var result = battle.Use('K', TestContent.Haste, 'K');

        Assert.True(result.IsAccepted);
        Assert.Contains(new MovePointsGained(Id('K'), 2, 6), result.Events);
        var k = battle.UnitOf('K');
        Assert.Equal(6, k.Resources.MovePoints);
        Assert.Equal(2, k.Resources.SpellMovePoints);
        Assert.Equal(0, k.Resources.BonusActions);
        Assert.Equal(1, k.Resources.Actions);
        Assert.Equal(0, k.Kinetic.Value);
        Assert.Equal(9, k.Mana.Value);
    }

    [Fact]
    public void HastedSteps_GiveNoKinetic()
    {
        var battle = Started(["K.........c"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Kineticist(TestContent.Haste), P), ('c', TestContent.Dummy(), E));
        battle.Move('K', new GridPos(2, 0));
        battle.Use('K', TestContent.Haste, 'K');

        battle.Move('K', new GridPos(8, 0)); // 4 own steps, then the 2 hasted ones

        var k = battle.UnitOf('K');
        Assert.Equal(4, k.Kinetic.Value);
        Assert.Equal(0, k.Resources.MovePoints);
        Assert.Equal(0, k.Resources.SpellMovePoints);
    }

    // ---- Momentum Strike

    [Theory]
    [InlineData(6, 3)]
    [InlineData(5, 2)] // the odd point is lost
    public void MomentumStrike_SpendsAllKinetic_AndAddsOnePerTwo_WithoutKineticFromTheHit(int steps, int bonus)
    {
        var battle = Started(["K" + new string('.', steps) + "c"], new FixedDiceRoller(20, 1, 15, 5),
            ('K', TestContent.Kineticist(TestContent.MomentumStrike), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Move('K', new GridPos(steps, 0)); // one kinetic per step, beside c

        var preview = battle.Engine.PreviewAbility(Id('K'), TestContent.MomentumStrike.Id, new GridPos(steps + 1, 0));
        var result = battle.Use('K', TestContent.MomentumStrike, 'c');

        Assert.Equal((1 + 2 + bonus, 8 + 2 + bonus), (preview.MinDamage, preview.MaxDamage));
        Assert.True(result.IsAccepted);
        var damage = result.Events.OfType<DamageDealt>().Single();
        Assert.Equal(5 + 2 + bonus, damage.Amount);
        Assert.Equal(DamageType.Slashing, damage.Type);
        Assert.Equal(0, battle.UnitOf('K').Kinetic.Value);
        Assert.Equal(9, battle.UnitOf('K').Mana.Value);
    }

    [Fact]
    public void MomentumStrike_NeedsTwoKinetic_AndAMeleeAttack()
    {
        var armed = Started(["Kc"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Kineticist(TestContent.MomentumStrike), P), ('c', TestContent.Dummy(), E));
        var unarmed = Started(["Kc"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Mage() with { Spells = [TestContent.MomentumStrike] }, P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.NotEnoughResources, armed.Use('K', TestContent.MomentumStrike, 'c').Reason);
        Assert.Equal(ValidationReason.NoMeleeAttack, unarmed.Use('K', TestContent.MomentumStrike, 'c').Reason);
    }

    // ---- Arrest

    [Fact]
    public void Arrest_StopsTheTargetsReactions_AndHalvesItsNextSpeed()
    {
        var battle = Started(["K...c"], new FixedDiceRoller(20, 1, 15),
            ('K', TestContent.Kineticist(TestContent.Arrest), P), ('c', TestContent.Dummy(), E));
        battle.Move('K', new GridPos(3, 0)); // 3 kinetic, beside c

        var cast = battle.Use('K', TestContent.Arrest, 'c');
        var walk = battle.Move('K', new GridPos(0, 0)); // out of c's reach: no opportunity attack
        battle.EndTurn('K');

        Assert.Contains(new ConditionApplied(Id('c'), "arrested", "Arrested", 1), cast.Events);
        Assert.Empty(walk.Events.OfType<OpportunityAttackMade>());
        Assert.Equal(3, battle.UnitOf('c').Resources.MovePoints);
        Assert.False(battle.UnitOf('c').CanReact);
        var end = battle.EndTurn('c');
        Assert.Contains(new ConditionRemoved(Id('c'), "arrested", "Arrested"), end.Events);
        Assert.True(battle.UnitOf('c').CanReact);
    }

    // ---- Accelerate Shot

    /// <summary>Mage 'M' (Accelerate Shot) walks 4 cells (4 kinetic, 2 after its turn's decay) beside the Archer 'S'.</summary>
    private static TestBattle ArcherWithAccelerator(ReactionPolicy policy, params int[] rolls)
    {
        var battle = StartedWith(["M....S...c"], new FixedDiceRoller([20, 10, 1, .. rolls]), policy,
            ('M', TestContent.Kineticist(TestContent.AccelerateShot), P), ('S', TestContent.Archer, P),
            ('c', TestContent.Dummy(hp: 30), E));
        battle.Move('M', new GridPos(4, 0));
        battle.EndTurn('M');
        Assert.Equal(2, battle.UnitOf('M').Kinetic.Value);
        return battle;
    }

    [Fact]
    public void AccelerateShot_GivesAnAllysArrowPlusTwoToHitAndOneD4()
    {
        var battle = ArcherWithAccelerator(AlwaysReact, 7, 3, 2); // 7 + 4 + 2 = 13 vs 12; 3 + 2 + Might 2

        var result = battle.Use('S', TestContent.Shortbow.Abilities[0], 'c');

        var used = result.Events.OfType<ReactionUsed>().Single();
        Assert.Equal((Id('M'), ReactionTrigger.ProjectileAttack, Id('S')), (used.Reactor, used.Trigger, used.Source));
        var roll = result.Events.OfType<DiceRolled>().First(d => d.Purpose == RollPurpose.Attack);
        Assert.Equal(4 + 2, roll.Modifier);
        Assert.True(result.Events.OfType<AttackRolled>().Single().Hit);
        Assert.Equal(7, result.Events.OfType<DamageDealt>().Single().Amount);
        var mage = battle.UnitOf('M');
        Assert.False(mage.HasReaction);
        Assert.Equal((0, 9), (mage.Kinetic.Value, mage.Mana.Value));
    }

    [Fact]
    public void AccelerateShot_IsAskedBeforeTheRoll_AndDecliningKeepsTheReaction()
    {
        var battle = ArcherWithAccelerator(AskEveryReaction, 7);

        var shot = battle.Use('S', TestContent.Shortbow.Abilities[0], 'c');
        var rest = battle.React(false);

        Assert.Equal(ReactionTrigger.ProjectileAttack, shot.Pending?.Trigger);
        Assert.Empty(shot.Events.OfType<DiceRolled>());
        Assert.False(rest.Events.OfType<AttackRolled>().Single().Hit); // 7 + 4 = 11 vs 12
        Assert.True(battle.UnitOf('M').HasReaction);
    }

    // ---- Deflect

    /// <summary>Kineticist 'K' (Deflect) walks 4 cells (2 kinetic after decay); the enemy Archer 'S' shoots it next.</summary>
    private static TestBattle DeflectorUnderFire(params int[] rolls)
    {
        var battle = Started(["K.........S"], new FixedDiceRoller([20, 1, .. rolls]),
            ('K', TestContent.Kineticist(TestContent.Deflect), P), ('S', TestContent.Archer, E));
        battle.Move('K', new GridPos(4, 0));
        battle.EndTurn('K');
        return battle;
    }

    [Fact]
    public void Deflect_TurnsAProjectileHitIntoAMiss()
    {
        var battle = DeflectorUnderFire(10); // 10 + 4 = 14 hits AC 12, misses 16

        var result = battle.Use('S', TestContent.Shortbow.Abilities[0], 'K');

        Assert.Equal(
            new[] { typeof(AbilityUsed), typeof(ItemConsumed), typeof(ReactionUsed), typeof(AttackDeflected), typeof(AttackRolled) },
            Shape(result.Events));
        var rolled = result.Events.OfType<AttackRolled>().Single();
        Assert.False(rolled.Hit);
        Assert.Equal(12 + 4, rolled.TargetAc);
        Assert.Equal(20, battle.UnitOf('K').Hp);
        Assert.False(battle.UnitOf('K').HasReaction);
    }

    [Theory]
    [InlineData(new[] { 15, 3 })]    // 19 beats AC 12 + 4 anyway
    [InlineData(new[] { 20, 3, 3 })] // a natural 20 always hits
    public void Deflect_IsNotOffered_WhenItCouldNotTurnTheHitIntoAMiss(int[] rolls)
    {
        var battle = DeflectorUnderFire(rolls);

        var result = battle.Use('S', TestContent.Shortbow.Abilities[0], 'K');

        Assert.Empty(result.Events.OfType<ReactionUsed>());
        Assert.True(result.Events.OfType<AttackRolled>().Single().Hit);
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
            Spell = TestContent.Deflect.Spell! with { Effects = [new DeflectEffect(4), new HasteEffect(2)] },
        };

        Assert.Throws<ArgumentException>(() => Create(["Kc"], new FixedDiceRoller(),
            ('K', TestContent.Kineticist(mixed), P), ('c', TestContent.Dummy(), E)));
    }
}
