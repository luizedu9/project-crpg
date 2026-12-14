using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The Kinetic spells that don't move anyone (Rulebook §10; the movers are in <c>KineticMoveTests</c>). 'K' is a
/// kineticist: the test mage (Might 2, Finesse 0, 10 mana, Defense 12, 20 HP) with a Longsword (1d8). It earns kinetic by
/// walking first, or casts a lab version that costs none. 'c' is a dummy (Defense 12, Strike 1d6+2).
/// </summary>
public sealed class KineticSpellTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static IEnumerable<Type> Shape(IEnumerable<IBattleEvent> events) =>
        events.Where(e => e is not ResourceChanged and not DiceRolled).Select(e => e.GetType());

    // ---- Surge

    [Fact]
    public void Surge_CostsAToken_KeepsTheStride_AndGivesEveryLaterStrideTwoPoints()
    {
        var battle = Started(["K.........c"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Kineticist(TestContent.Surge), P), ('c', TestContent.Dummy(), E));
        battle.Move('K', new GridPos(2, 0));

        var result = battle.Use('K', TestContent.Surge, 'K');

        Assert.True(result.IsAccepted);
        Assert.Contains(new MovePointsGained(Id('K'), 2, 2), result.Events);
        var k = battle.UnitOf('K');
        Assert.Equal(4, k.Resources.MovePoints); // the Stride under way keeps its 4 points (Rulebook §4.3)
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
        var battle = Started(["K...............c"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Kineticist(TestContent.Surge), P), ('c', TestContent.Dummy(), E));
        battle.Move('K', new GridPos(6, 0)); // the whole first Stride
        battle.Use('K', TestContent.Surge, 'K');

        battle.Move('K', new GridPos(14, 0)); // a new Stride: 6 own steps, then the 2 Surge ones

        var k = battle.UnitOf('K');
        Assert.Equal(2 - 2 + 2, k.Kinetic.Value); // first Stride +2, Surge costs 2, the second Stride +2
        Assert.Equal(0, k.Resources.MovePoints);
        Assert.Equal(0, k.Resources.SpellMovePoints);
    }

    // ---- Momentum Strike

    [Theory]
    [InlineData(6, 2, 0)]
    [InlineData(5, 1, 2)] // the 2 points left over stay
    [InlineData(3, 1, 0)]
    public void MomentumStrike_SpendsKineticInStepsOfThree_AndAdds1d4PerStep_WithoutKineticFromTheHit(
        int steps, int dice, int kept)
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
        Assert.Equal(kept, battle.UnitOf('K').Kinetic.Value);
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

    // ---- Accelerate

    /// <summary>Kineticist 'M' walks 4 cells (2 kinetic) and accelerates the Emberwarden 'S' (initiative M 20, S 10, c 1).</summary>
    private static TestBattle EmberwardenAccelerated(params int[] rolls)
    {
        var battle = Started(["M....S...c"], new FixedDiceRoller([20, 10, 1, .. rolls]),
            ('M', TestContent.Kineticist(TestContent.Accelerate), P), ('S', TestContent.Emberwarden, P),
            ('c', TestContent.Dummy(hp: 30), E));
        battle.Move('M', new GridPos(4, 0));
        var cast = battle.Use('M', TestContent.Accelerate, 'S');
        Assert.True(cast.IsAccepted, cast.Reason.ToString());
        Assert.Contains(cast.Events, e => e is ConditionApplied { Unit.Value: "S", ConditionId: "accelerated" });
        Assert.Equal((0, 9), (battle.UnitOf('M').Kinetic.Value, battle.UnitOf('M').Mana.Value));
        battle.EndTurn('M');
        return battle;
    }

    [Fact]
    public void Accelerate_GivesAnAllysNextShot_PlusTwoToHitAndOneD4_ThenEnds()
    {
        var battle = EmberwardenAccelerated(7, 3, 2); // 7 + 4 + 2 = 13 vs 12; 3 + 2 + Might 2

        var result = battle.Use('S', TestContent.RecurveBow.Abilities[0], 'c');

        Assert.Contains(new ConditionRemoved(Id('S'), "accelerated", "Accelerated"), result.Events);
        var roll = result.Events.OfType<DiceRolled>().First(d => d.Purpose == RollPurpose.Attack);
        Assert.Equal(4 + 2, roll.Modifier);
        Assert.True(result.Events.OfType<AttackRolled>().Single().Hit);
        Assert.Equal(7, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.False(battle.UnitOf('S').HasCondition("accelerated"));
    }

    [Fact]
    public void Accelerated_UnusedByTheEndOfTheBearersNextTurn_Ends()
    {
        var battle = EmberwardenAccelerated();

        var end = battle.EndTurn('S');

        Assert.Contains(new ConditionRemoved(Id('S'), "accelerated", "Accelerated"), end.Events);
    }

    // ---- Brace

    [Fact]
    public void Braced_ReducesMeleeDamage_AndTurnsItIntoKinetic()
    {
        var battle = Started(["Kc"], new FixedDiceRoller(20, 1, 15, 5, 4), // hit, 5 + 2 = 7, absorb 4
            ('K', TestContent.Kineticist(TestContent.Brace), P), ('c', TestContent.Dummy(), E));
        Assert.True(battle.Use('K', TestContent.Brace, 'K').IsAccepted);
        battle.EndTurn('K');

        var result = battle.Use('c', TestContent.Strike, 'K');

        Assert.Contains(new DamageAbsorbed(Id('K'), 7, 4), result.Events);
        Assert.Equal(3, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.Empty(result.Events.OfType<ReactionUsed>());
        var k = battle.UnitOf('K');
        Assert.Equal((17, 4, 9), (k.Hp, k.Kinetic.Value, k.Mana.Value));
        Assert.True(k.HasReaction);
    }

    [Fact]
    public void Braced_IgnoresRangedHits()
    {
        var battle = Started(["K.c"], new FixedDiceRoller(20, 1, 15, 3),
            ('K', TestContent.Kineticist(TestContent.Brace), P), ('c', TestContent.Dummy(), E));
        battle.Use('K', TestContent.Brace, 'K');
        battle.EndTurn('K');

        var result = battle.Use('c', TestContent.Bow, 'K');

        Assert.Empty(result.Events.OfType<DamageAbsorbed>());
        Assert.Equal(17, battle.UnitOf('K').Hp);
    }

    [Fact]
    public void Braced_EndsWhenItsBearersNextTurnStarts()
    {
        var battle = Started(["K.c"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Kineticist(TestContent.Brace), P), ('c', TestContent.Dummy(), E));
        battle.Use('K', TestContent.Brace, 'K');
        Assert.Empty(battle.EndTurn('K').Events.OfType<ConditionRemoved>());

        var next = battle.EndTurn('c');

        var started = next.Events.ToList().IndexOf(new TurnStarted(Id('K')));
        var ended = next.Events.ToList().IndexOf(new ConditionRemoved(Id('K'), "braced", "Braced"));
        Assert.True(started >= 0 && ended == started + 1);
        Assert.False(battle.UnitOf('K').HasCondition("braced"));
    }

    // ---- Haste

    [Fact]
    public void Haste_CastFirst_RestoresOnlyItsOwnToken()
    {
        var battle = Started(["K.c"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Kineticist(TestContent.LabHaste), P), ('c', TestContent.Dummy(), E));

        var result = battle.Use('K', TestContent.LabHaste, 'K');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Contains(new TokensRestored(Id('K'), 1, 3), result.Events);
        var k = battle.UnitOf('K');
        Assert.Equal((3, 1, 2), (k.Resources.Tokens, k.Resources.Restored, k.Resources.FreeTokens));
        Assert.Equal(7, k.Mana.Value);
    }

    [Fact]
    public void HasteTokens_PayOnlyStridesAndWeaponAttacks_WhichGiveNoKinetic()
    {
        // K walks 2 (+2 kinetic, 2 tokens left), casts Haste (1 left, 2 come back: 3, of them 2 restored)
        var battle = Started(["K..c"], new FixedDiceRoller(15, 4, 15, 4),
            ('K', TestContent.Kineticist(TestContent.LabHaste, TestContent.Surge), P), ('c', TestContent.Dummy(), E));
        battle.Move('K', new GridPos(2, 0));
        Assert.Contains(new TokensRestored(Id('K'), 2, 3), battle.Use('K', TestContent.LabHaste, 'K').Events);

        Assert.True(battle.Use('K', TestContent.Surge, 'K').IsAccepted); // the one free token
        Assert.Equal(ValidationReason.NoTokensLeft, battle.Use('K', TestContent.Surge, 'K').Reason);

        var k = battle.UnitOf('K');
        var hit = battle.Use('K', TestContent.Longsword.Abilities[0], 'c'); // both restored tokens: a Hit, no kinetic
        Assert.True(hit.IsAccepted, hit.Reason.ToString());
        Assert.Contains(hit.Events, e => e is DamageDealt);
        Assert.Equal((0, 0, 0), (k.Resources.Tokens, k.Resources.Restored, k.Kinetic.Value));
    }

    [Fact]
    public void AHasteToken_PaysAStride_WhichGivesNoKinetic()
    {
        // K walks 2 (+2 kinetic), casts Haste (3 tokens, 2 restored), then walks 5 on a restored token
        var battle = Started(["K.......c"], new FixedDiceRoller(15, 4),
            ('K', TestContent.Kineticist(TestContent.LabHaste), P), ('c', TestContent.Dummy(), E));
        battle.Move('K', new GridPos(2, 0));
        battle.Use('K', TestContent.LabHaste, 'K');
        var kinetic = battle.UnitOf('K').Kinetic.Value;

        Assert.True(battle.Move('K', new GridPos(7, 0)).IsAccepted);
        var k = battle.UnitOf('K');
        Assert.Equal((2, 1, kinetic), (k.Resources.Tokens, k.Resources.Restored, k.Kinetic.Value));
    }

    // ---- Sweep

    [Fact]
    public void Sweep_StrikesEveryEnemyWithin1_WithTheWeapon_OneAttackRoll_OneDamageRoll_NotAllies()
    {
        // K (1,0); enemies c (0,0) and d (1,1); ally A (2,0). c: hit, d8 5 + 2; d: hit, the same 5 + 2
        var battle = Started(["cKA", ".d."], new FixedDiceRoller(5, 20, 3, 1, 15, 5),
            ('c', TestContent.Dummy(), E), ('K', TestContent.Kineticist(TestContent.FreeKinetic(TestContent.Sweep)), P),
            ('A', TestContent.Dummy(), P), ('d', TestContent.Dummy(), E));

        var result = battle.Use('K', TestContent.Sweep, 'K');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(2, result.Events.OfType<AttackRolled>().Count());
        Assert.Equal((3, 3, 10), (battle.UnitOf('c').Hp, battle.UnitOf('d').Hp, battle.UnitOf('A').Hp));
        Assert.Equal(0, battle.UnitOf('K').Kinetic.Value); // the blows give no kinetic
        Assert.Equal(8, battle.UnitOf('K').Mana.Value);
    }

    [Fact]
    public void Sweep_NeedsAMeleeWeapon()
    {
        var battle = Started(["Kc"], new FixedDiceRoller(20, 1),
            ('K', TestContent.Electrician(TestContent.FreeKinetic(TestContent.Sweep)), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.NoMeleeAttack, battle.Use('K', TestContent.Sweep, 'K').Reason);
    }

    // ---- Ricochet

    /// <summary>
    /// 'K' (Scraps loaded, a lab Ricochet) shoots c (5, 0); d (7, 0) is 2 from it, e (12, 0) too far — initiative K 20, c 5,
    /// d 3, e 1.
    /// </summary>
    private static TestBattle Ricocheter(string row, params int[] rolls) =>
        Started([row], new FixedDiceRoller([20, 5, 3, 1, .. rolls]),
            ('K', TestContent.Flinger(new ItemStack(TestContent.Scraps, 10)) with
            {
                Spells = [TestContent.FreeKinetic(TestContent.Ricochet)],
            }, P),
            ('c', TestContent.Dummy(hp: 30), E), ('d', TestContent.Dummy(hp: 30), E), ('e', TestContent.Dummy(hp: 30), E));

    [Fact]
    public void Ricochet_OnAHit_BouncesToTheNearestOtherEnemyWithin3_OnTheSameD20()
    {
        var battle = Ricocheter("K....c.d....e", 15, 3, 4); // one d20; c: 3 + 2; d: 4 + 2

        var result = battle.Use('K', TestContent.Ricochet, 'c');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Contains(new ShotRicocheted(Id('c'), Id('d')), result.Events);
        Assert.Equal(2, result.Events.OfType<AttackRolled>().Count());
        Assert.Equal((25, 24, 30), (battle.UnitOf('c').Hp, battle.UnitOf('d').Hp, battle.UnitOf('e').Hp));
        Assert.Single(result.Events.OfType<ItemConsumed>()); // one shot
        Assert.Equal(8, battle.UnitOf('K').Mana.Value);
    }

    [Fact]
    public void Ricochet_DoesNotBounce_OnAGraze_OrPastAWall()
    {
        var grazed = Ricocheter("K....c.d....e", 11, 4); // 11 vs 12: a Graze
        var walled = Ricocheter("K....c#d....e", 15, 3);

        var graze = grazed.Use('K', TestContent.Ricochet, 'c');
        var wall = walled.Use('K', TestContent.Ricochet, 'c');

        Assert.Empty(graze.Events.OfType<ShotRicocheted>());
        Assert.Empty(wall.Events.OfType<ShotRicocheted>());
        Assert.Equal(30, walled.UnitOf('d').Hp);
    }

    // ---- Deflect

    /// <summary>
    /// Kineticist 'K' (Deflect, Defense <paramref name="defense"/>) walks 4 cells (2 kinetic after decay); the enemy
    /// Emberwarden 'S' shoots it next.
    /// </summary>
    private static TestBattle DeflectorUnderFire(params int[] rolls) => DeflectorWithDefense(12, rolls);

    private static TestBattle DeflectorWithDefense(int defense, params int[] rolls)
    {
        var battle = Started(["K.........S"], new FixedDiceRoller([20, 1, .. rolls]),
            ('K', TestContent.Kineticist(TestContent.Deflect) with { Defense = defense }, P),
            ('S', TestContent.Emberwarden, E));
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

    [Theory]
    [InlineData(12, RollOutcome.Hit)]   // 20 + 4 = 24 hits Defense 16
    [InlineData(22, RollOutcome.Graze)] // 24 grazes Defense 26
    [InlineData(25, RollOutcome.Miss)]  // 24 misses Defense 29
    public void Deflect_JudgesANatural20Critical_ByItsTotal(int defense, RollOutcome outcome)
    {
        var battle = DeflectorWithDefense(defense, 20, 3, 3); // without Deflect: a Critical

        var result = battle.Use('S', TestContent.RecurveBow.Abilities[0], 'K');

        Assert.Equal(outcome, result.Events.OfType<AttackRolled>().Single().Outcome);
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
