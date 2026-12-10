using Crpg.Core.Abilities;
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
/// The Gravity school (Rulebook §11) and the conditions it plays with (Slow, Levitated; §7). 'A' is the test
/// mage (Might 2, Finesse 0, Intellect 0, 10 mana, Defense 12); other letters are 30 HP dummies (Defense 12). Most tests
/// use lab versions (<see cref="Free"/>: 1 token, no kinetic) so a test isolates one rule; the real costs have their own
/// test. Initiative rolls come first, one per unit in argument order (A rolls 20).
/// </summary>
public sealed class GravityTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>A lab single-target Slow (Dilation's Slow on one unit, rolled with Intellect).</summary>
    private static readonly AbilityDefinition SlowLab = TestContent.WithIntellect(TestContent.Spell(
        "slow_lab", SpellSchool.Gravity, Delivery.Ranged, 1, 6, TargetRule.AnyUnit, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 3, 1), new ApplyConditionEffect("slow")));

    private static readonly AbilityDefinition Pull = TestContent.WithTokens(2, TestContent.Spell(
        "gravitic_pull", SpellSchool.Gravity, Delivery.Ranged, 2, 6, TargetRule.AnyUnit, "1d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 3, 1), new PullEffect(3, 1, DiceExpression.Parse("1d6"))));

    private static readonly AbilityDefinition Levitate = TestContent.WithIntellect(TestContent.WithTokens(2, TestContent.Spell(
        "levitate", SpellSchool.Gravity, Delivery.Ranged, 1, 6, TargetRule.AnyUnit, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 4, 2), new ApplyConditionEffect("levitated"))));

    private static readonly AbilityDefinition Drop = TestContent.Spell(
        "drop", SpellSchool.Gravity, Delivery.Ranged, 1, 8, TargetRule.OtherUnit, "2d6", new ManaCost(1),
        new DropEffect(DiceExpression.Parse("2d6"), DiceExpression.Parse("4d6"), DiceExpression.Parse("1d6")))
        is var drop ? drop with { Spell = drop.Spell! with { TargetCondition = "levitated" } } : null!;

    /// <summary>Lab Dilation as the Rulebook has it: radius 1, enemies only, Slow and a delayed turn.</summary>
    private static readonly AbilityDefinition Dilation = Enemies(Free(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "dilation", SpellSchool.Gravity, Delivery.Ranged, 2, 6, TargetRule.Cell, "1d1",
            new ResourceAndManaCost(EnergyKind.Kinetic, 3, 1), new ApplyConditionEffect("slow"), new DelayTurnEffect()))));

    /// <summary>Lab Orbit Lock as the Rulebook has it: two enemies within 4 of each other, 2d6 + Might when they meet.</summary>
    private static readonly AbilityDefinition OrbitLock = Free(TestContent.Spell(
        "orbit_lock", SpellSchool.Gravity, Delivery.Ranged, 2, 6, TargetRule.Enemy, "2d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 5, 3), new OrbitLockEffect(DiceExpression.Parse("2d6"))))
        is var orbit ? orbit with { Spell = orbit.Spell! with { SecondTarget = true, PairRange = 4 } } : null!;

    /// <summary>A lab area Gravitic Pull on a cell (radius 1, enemies only), to show the nearest-first order.</summary>
    private static readonly AbilityDefinition PullArea = Enemies(Free(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "pull_area", SpellSchool.Gravity, Delivery.Ranged, 2, 8, TargetRule.Cell, "1d6",
            new ResourceAndManaCost(EnergyKind.Kinetic, 5, 3), new PullEffect(3, 1, DiceExpression.Parse("2d6"))))));

    /// <summary>Lab Gravitic Pull as the Rulebook has it: cast on the caster, every enemy within 3, pulled 2 (Graze 1).</summary>
    private static readonly AbilityDefinition PullAround = Free(TestContent.Spell(
        "pull_around", SpellSchool.Gravity, Delivery.Ranged, 0, 0, TargetRule.Self, "1d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 5, 3), new PullEffect(2, 1, DiceExpression.Parse("2d6"))))
        is var around ? around with { Spell = around.Spell! with { Area = new RadiusArea(3), EnemiesOnly = true } } : null!;

    /// <summary>Lab Upheaval as the Rulebook has it: radius 2, every enemy in the area Levitated.</summary>
    private static readonly AbilityDefinition Upheaval = Enemies(Free(TestContent.WithArea(new RadiusArea(2),
        TestContent.Spell(
            "upheaval", SpellSchool.Gravity, Delivery.Ranged, 3, 8, TargetRule.Cell, "1d1",
            new ResourceAndManaCost(EnergyKind.Kinetic, 6, 4), new ApplyConditionEffect("levitated")))));

    /// <summary>A lab zone spell: radius 1, no roll.</summary>
    private static AbilityDefinition Zone(AreaEffect zone) => Free(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            $"zone_{zone}", SpellSchool.Gravity, Delivery.Ranged, 0, 8, TargetRule.Cell, "1d1",
            new ResourceAndManaCost(EnergyKind.Kinetic, 3, 1), new ZoneEffect(zone, 2)))) with
    {
        Attack = AttackAttribute.None,
    };

    /// <summary>A lab Gravity Well that leaves its well for 2 round ends.</summary>
    private static readonly AbilityDefinition WellZone = Free(TestContent.WithArea(new RadiusArea(3),
        TestContent.Spell(
            "gravity_well_zone", SpellSchool.Gravity, Delivery.Ranged, 3, 8, TargetRule.Cell, "1d8",
            new ResourceAndManaCost(EnergyKind.Kinetic, 7, 4), new GravityWellEffect(2, 1, DiceExpression.Parse("1d8")),
            new ZoneEffect(AreaEffect.GravityWell, 2))));

    private static AbilityDefinition Enemies(AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { EnemiesOnly = true } };

    private static readonly AbilityDefinition Well = TestContent.WithTokens(3, TestContent.WithArea(new RadiusArea(3),
        TestContent.Spell(
            "gravity_well", SpellSchool.Gravity, Delivery.Ranged, 3, 8, TargetRule.Cell, "1d8",
            new ResourceAndManaCost(EnergyKind.Kinetic, 6, 3),
            new GravityWellEffect(2, 1, DiceExpression.Parse("1d8")))));

    private static readonly AbilityDefinition Anchor = TestContent.Spell(
        "anchor", SpellSchool.Gravity, Delivery.Melee, 0, 1, TargetRule.SelfOrAlly, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), new AnchorEffect())
        with { Cost = AbilityCost.Reaction, Attack = AttackAttribute.None };

    /// <summary>A lab version of <paramref name="spell"/>: 1 token and no kinetic (same mana).</summary>
    private static AbilityDefinition Free(AbilityDefinition spell) => spell with
    {
        Tokens = 1,
        Spell = spell.Spell! with
        {
            Cost = spell.Spell.Cost is ResourceAndManaCost cost ? cost with { Amount = 0 } : spell.Spell.Cost,
        },
    };

    private static readonly AbilityDefinition LabPush = Free(TestContent.Push);

    private static (char, UnitDefinition, Faction) Caster(params AbilityDefinition[] spells) =>
        ('A', TestContent.Arcwright() with { Spells = spells }, P);

    private static (char, UnitDefinition, Faction) Foe(char marker) => (marker, TestContent.Dummy(hp: 30), E);

    private static (char, UnitDefinition, Faction) Friend(char marker) => (marker, TestContent.Dummy(hp: 30), P);

    /// <summary>A 30 HP enemy mage knowing a free Anchor (1 mana).</summary>
    private static (char, UnitDefinition, Faction) Anchored(char marker) =>
        (marker, TestContent.Arcwright() with { MaxHp = 30, Spells = [Free(Anchor) with { Tokens = 1 }] }, E);

    private static GridPos At(TestBattle battle, char marker) => battle.UnitOf(marker).Position;

    // ---- Slow

    [Fact]
    public void Slow_PaysKineticAndMana_AndMakesAnAllySlow_WithoutARoll()
    {
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { KineticPerStride = 3 } };
        var battle = Started(["A....b", "....z."], new FixedDiceRoller(20, 1, 1), rules, Caster(SlowLab), Friend('b'), Foe('z'));
        Assert.Equal(ValidationReason.NotEnoughResources, battle.Use('A', SlowLab, 'b').Reason);
        battle.Move('A', new GridPos(2, 0)); // a Stride ending 2 away: +3 kinetic

        var result = battle.Use('A', SlowLab, 'b');

        Assert.True(result.IsAccepted);
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.True(battle.UnitOf('b').HasCondition("slow"));
        Assert.True(battle.UnitOf('b').IsSlow);
        Assert.Equal(6, battle.UnitOf('b').StridePerToken); // Slow doubles the steps' cost, not the Stride
        Assert.Equal(0, battle.UnitOf('A').Kinetic.Value);
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Slow_OnAnEnemy_IsRolledWithIntellect_AndAGrazeGivesNothing()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 10), Caster(Free(SlowLab)), Foe('c'));

        var result = battle.Use('A', Free(SlowLab), 'c');

        Assert.Contains(result.Events, e => e is AttackRolled { Outcome: RollOutcome.Graze });
        Assert.False(battle.UnitOf('c').HasCondition("slow"));
    }

    // ---- Gravitic Pull

    [Fact]
    public void GraviticPull_PullsThreeCellsStraightTowardTheCaster()
    {
        var battle = Started(["A.....c"], new FixedDiceRoller(20, 1, 15), Caster(Free(Pull)), Foe('c'));

        var result = battle.Use('A', Free(Pull), 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(new GridPos(3, 0), At(battle, 'c'));
        Assert.Contains(result.Events, e => e is UnitPushed { StoppedEarly: false, CellsMoved: 3 });
        Assert.Equal(30, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void GraviticPull_BumpsIntoTheCaster_AndOnlyThePulledUnitTakesTheCollision()
    {
        // c is pulled 3 from 2: it reaches 1, then bumps into A: 1d6 (4) + Might 2, all of it to c
        var battle = Started(["A.c..."], new FixedDiceRoller(20, 1, 15, 4), Caster(Free(Pull)), Foe('c'));

        var result = battle.Use('A', Free(Pull), 'c');

        Assert.Equal(new GridPos(1, 0), At(battle, 'c'));
        Assert.Contains(result.Events, e => e is UnitPushed { StoppedEarly: true });
        Assert.Equal(30 - 6, battle.UnitOf('c').Hp);
        Assert.Equal(20, battle.UnitOf('A').Hp);
    }

    [Fact]
    public void GraviticPull_EndingBesideTheCaster_WithNoDistanceLeft_DoesntCollide()
    {
        var battle = Started(["A...c."], new FixedDiceRoller(20, 1, 15), Caster(Free(Pull)), Foe('c'));

        var result = battle.Use('A', Free(Pull), 'c');

        Assert.Equal(new GridPos(1, 0), At(battle, 'c'));
        Assert.DoesNotContain(result.Events, e => e is DiceRolled { Purpose: RollPurpose.CollisionDamage });
        Assert.Equal(30, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void GraviticPull_Graze_PullsOneCell()
    {
        var battle = Started(["A.....c"], new FixedDiceRoller(20, 1, 10), Caster(Free(Pull)), Foe('c'));

        battle.Use('A', Free(Pull), 'c');

        Assert.Equal(new GridPos(5, 0), At(battle, 'c'));
    }

    [Fact]
    public void GraviticPull_StoppedByAUnit_SplitsTheCollision()
    {
        // c is pulled from 4 to 3 and hits b on 2: 1d6 (4) + Might 2 = 6, half (3) each
        var battle = Started(["A.b.c"], new FixedDiceRoller(20, 1, 1, 15, 4), Caster(Free(Pull)), Friend('b'), Foe('c'));

        battle.Use('A', Free(Pull), 'c');

        Assert.Equal(new GridPos(3, 0), At(battle, 'c'));
        Assert.Equal(27, battle.UnitOf('c').Hp);
        Assert.Equal(27, battle.UnitOf('b').Hp);
    }

    [Fact]
    public void GraviticPull_OnASlowUnit_MovesItsFullDistance()
    {
        var battle = Started(["A.....c"], new FixedDiceRoller(20, 1, 15, 15), Caster(Free(SlowLab), Free(Pull)), Foe('c'));
        battle.Use('A', Free(SlowLab), 'c');

        battle.Use('A', Free(Pull), 'c');

        Assert.Equal(new GridPos(3, 0), At(battle, 'c')); // Slow changes walking, not forced movement
    }

    // ---- Levitate and Levitated

    [Fact]
    public void Levitated_CantMakeOrReceiveMeleeAttacks()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15), Caster(Free(Levitate), TestContent.IceGrasp), Foe('c'));

        Assert.True(battle.Use('A', Free(Levitate), 'c').IsAccepted);
        Assert.True(battle.UnitOf('c').HasCondition("levitated"));

        Assert.Equal(ValidationReason.Levitated, battle.Use('A', TestContent.IceGrasp, 'c').Reason);
        battle.EndTurn('A');
        Assert.Equal(ValidationReason.Levitated, battle.Use('c', TestContent.Strike, 'A').Reason);
        Assert.Equal(0, battle.UnitOf('c').StridePerToken);
    }

    [Fact]
    public void Levitated_RangedAttacksAgainstItGetPlusTwo()
    {
        // Thermal Bolt's d20 10 (+0) would Graze Defense 12; +2 against a Levitated target makes it a Hit
        var bolt = TestContent.LabBolt with { Tokens = 1 };
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1, 15, 10, 1), Caster(Free(Levitate), bolt), Foe('c'));
        var before = battle.Engine.PreviewAbility(Id('A'), bolt.Id, At(battle, 'c'));
        battle.Use('A', Free(Levitate), 'c');
        var after = battle.Engine.PreviewAbility(Id('A'), bolt.Id, At(battle, 'c'));

        var result = battle.Use('A', bolt, 'c');

        Assert.Contains(result.Events, e => e is AttackRolled { NaturalRoll: 10, Total: 12, Outcome: RollOutcome.Hit });
        Assert.Equal(before.HitChance + 0.1, after.HitChance, 3); // two more faces hit
    }

    [Fact]
    public void Levitated_LastsUntilTheEndOfItsCastersNextTurn()
    {
        var battle = Started(["A.b...c"], new FixedDiceRoller(20, 1, 1), Caster(Free(Levitate)), Friend('b'), Foe('c'));
        battle.Use('A', Free(Levitate), 'b');

        battle.EndTurn('A');
        battle.EndTurn('b');
        battle.EndTurn('c');
        Assert.True(battle.UnitOf('b').HasCondition("levitated")); // b's own turn doesn't count it down
        var ended = battle.EndTurn('A');

        Assert.False(battle.UnitOf('b').HasCondition("levitated"));
        Assert.Contains(new ConditionRemoved(Id('b'), "levitated", "Levitated"), ended.Events);
    }

    [Fact]
    public void Levitate_OnAnAlly_IsntRolled_AndOnAnEnemyIs()
    {
        var battle = Started(["A.b.c"], new FixedDiceRoller(20, 1, 1, 15), Caster(Free(Levitate)), Friend('b'), Foe('c'));

        var lifted = battle.Use('A', Free(Levitate), 'b');
        var rolled = battle.Use('A', Free(Levitate), 'c');

        Assert.DoesNotContain(lifted.Events, e => e is AttackRolled);
        Assert.Single(rolled.Events.OfType<AttackRolled>());
        Assert.True(battle.UnitOf('b').HasCondition("levitated"));
        Assert.True(battle.UnitOf('c').HasCondition("levitated"));
    }

    [Fact]
    public void Upheaval_LevitatesEveryEnemyInTheArea_NotAllies_AndAGrazeGivesNothing()
    {
        // one d20 for the area (Rulebook §4.7): 15 hits both enemies; the ally b is never rolled against
        var battle = Started(["A...bc", ".....d", "......", "......", "e....."], new FixedDiceRoller(20, 1, 1, 1, 1, 15),
            Caster(Upheaval), Friend('b'), Foe('c'), Foe('d'), Foe('e'));

        Assert.True(battle.Use('A', Upheaval, new GridPos(5, 1)).IsAccepted);

        Assert.False(battle.UnitOf('b').HasCondition("levitated"));
        Assert.True(battle.UnitOf('c').HasCondition("levitated"));
        Assert.True(battle.UnitOf('d').HasCondition("levitated"));
        Assert.False(battle.UnitOf('e').HasCondition("levitated")); // out of the area
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Levitated_MakesNoOpportunityAttacks(bool levitated)
    {
        // c (initiative 5) acts before b (1) and walks out of b's reach; a Levitated b can't strike it
        var battle = Started(["Ab...", "..c..", ".....", "....."], new FixedDiceRoller(20, 1, 5, 15, 1), // b's strike
            Caster(Free(Levitate)), Friend('b'), Foe('c'));
        if (levitated)
        {
            battle.Use('A', Free(Levitate), 'b');
        }

        battle.EndTurn('A');
        var walk = battle.Move('c', new GridPos(4, 3));

        Assert.True(walk.IsAccepted);
        Assert.Equal(!levitated, walk.Events.Any(e => e is OpportunityAttackMade));
    }

    // ---- Drop

    [Fact]
    public void Drop_OnAUnitThatIsntLevitated_IsRefused()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1), Caster(Drop), Foe('c'));

        Assert.Equal(ValidationReason.TargetLacksCondition, battle.Use('A', Drop, 'c').Reason);
    }

    [Fact]
    public void Drop_DropsOnlyItsTarget()
    {
        var give = TerrainTests.Give("levitated");
        var battle = Started(["A..c.d"], new FixedDiceRoller(20, 1, 1, 3, 3), Caster(give, Drop), Foe('c'), Foe('d'));
        battle.Use('A', give, 'c');
        battle.Use('A', give, 'd');

        var result = battle.Use('A', Drop, 'd');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.True(battle.UnitOf('c').HasCondition("levitated"));
        Assert.False(battle.UnitOf('d').HasCondition("levitated"));
        Assert.Equal(30 - 8, battle.UnitOf('d').Hp); // 2d6 (3, 3) + Might 2
        Assert.Equal(30, battle.UnitOf('c').Hp); // 2 cells from the landing: no shockwave
    }

    [Fact]
    public void Drop_IsAnAutomaticHit_EndsLevitated_AndItsShockwaveHitsEnemiesBesideTheLanding()
    {
        // Levitate c (15); the fall 2d6 (3, 3) + 2; d beside c is rolled against (15) for 1d6 (4), no Might; b is an ally
        var battle = Started(["A..cd", "...b."], new FixedDiceRoller(20, 1, 1, 1, 15, 3, 3, 15, 4),
            Caster(Free(Levitate), Drop), Foe('c'), Foe('d'), Friend('b'));
        battle.Use('A', Free(Levitate), 'c');

        var result = battle.Use('A', Drop, 'c');

        Assert.True(result.IsAccepted);
        Assert.Single(result.Events.OfType<AttackRolled>()); // only d's shockwave roll
        Assert.False(battle.UnitOf('c').HasCondition("levitated"));
        Assert.Equal(30 - 8, battle.UnitOf('c').Hp);
        Assert.Equal(30 - 4, battle.UnitOf('d').Hp);
        Assert.Equal(30, battle.UnitOf('b').Hp);
    }

    [Fact]
    public void Drop_OnASlowTarget_Falls4d6()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 15, 1, 1, 1, 1),
            Caster(Free(SlowLab), Free(Levitate), Drop), Foe('c'));
        battle.Use('A', Free(SlowLab), 'c');
        battle.Use('A', Free(Levitate), 'c');

        battle.Use('A', Drop, 'c');

        Assert.Equal(30 - 6, battle.UnitOf('c').Hp); // 4 × 1 + Might 2
        Assert.True(battle.UnitOf('c').HasCondition("slow")); // Levitated removes no other condition
    }

    // ---- Gravity Well

    [Fact]
    public void GravityWell_DrawsUnitsTowardTheCenter_AndDamagesOnlyThoseMoved()
    {
        // center (5,0): c (dist 3) slides 2 and takes 1d8 (5) + 2; d on the center is hit but doesn't move
        var battle = Started(["A....d..c"], new FixedDiceRoller(20, 1, 1, 15, 5),
            Caster(Free(Well)), Foe('c'), Foe('d'));

        var result = battle.Use('A', Free(Well), new GridPos(5, 0));

        Assert.True(result.IsAccepted);
        Assert.Equal(new GridPos(6, 0), At(battle, 'c'));
        Assert.Equal(30 - 7, battle.UnitOf('c').Hp);
        Assert.Equal(new GridPos(5, 0), At(battle, 'd'));
        Assert.Equal(30, battle.UnitOf('d').Hp);
        Assert.DoesNotContain(result.Events, e => e is DiceRolled { Purpose: RollPurpose.CollisionDamage });
    }

    [Fact]
    public void GravityWell_Graze_SlidesOneCell_ForHalfDamage()
    {
        var battle = Started(["A....d..c"], new FixedDiceRoller(20, 1, 1, 10, 6), Caster(Free(Well)), Foe('c'),
            ('d', TestContent.Dummy(hp: 30, defense: 20), E)); // one d20 (10): c grazed, d missed

        battle.Use('A', Free(Well), new GridPos(5, 0));

        Assert.Equal(new GridPos(7, 0), At(battle, 'c'));
        Assert.Equal(30 - 4, battle.UnitOf('c').Hp); // (6 + 2) halved
    }

    [Fact]
    public void GravityWell_ResolvesTheFarthestFirst_AndStopsBeforeOccupiedCells()
    {
        // c (dist 3) is resolved before e (dist 2): c can't move into e's cell; then e slides to the center's side
        var battle = Started(["A......ec"], new FixedDiceRoller(20, 1, 1, 15, 3), Caster(Free(Well)), Foe('c'), Foe('e'));

        battle.Use('A', Free(Well), new GridPos(5, 0));

        Assert.Equal(new GridPos(8, 0), At(battle, 'c'));
        Assert.Equal(30, battle.UnitOf('c').Hp);
        Assert.Equal(new GridPos(5, 0), At(battle, 'e'));
        Assert.Equal(30 - 5, battle.UnitOf('e').Hp);
    }

    // ---- Anchor

    [Fact]
    public void Anchor_StopsAPush()
    {
        var battle = Started(["Ac..."], new FixedDiceRoller(20, 1, 15), Caster(LabPush), Anchored('c'));

        var result = battle.Use('A', LabPush, 'c');

        Assert.Contains(new MovementAnchored(Id('c'), Id('A'), Id('c')), result.Events);
        Assert.Equal(new GridPos(1, 0), At(battle, 'c'));
        Assert.DoesNotContain(result.Events, e => e is UnitPushed);
        Assert.False(battle.UnitOf('c').HasReaction);
        Assert.Equal(9, battle.UnitOf('c').Mana.Value);
    }

    [Fact]
    public void Anchor_HoldsTheWholeGroup_ForTheRestOfTheSpell()
    {
        // e anchors c (beside it); e itself is in the group, so the well doesn't draw it either (no second offer)
        var battle = Started(["A....d..c", "........e"], new FixedDiceRoller(20, 1, 1, 1, 15, 15, 15),
            Caster(Free(Well)), Foe('c'), Foe('d'), Anchored('e'));

        var result = battle.Use('A', Free(Well), new GridPos(5, 0));

        Assert.Contains(new MovementAnchored(Id('e'), Id('A'), Id('c')), result.Events);
        Assert.Contains(new MovementAnchored(Id('e'), Id('A'), Id('e')), result.Events);
        Assert.Single(result.Events.OfType<ReactionUsed>());
        Assert.Equal(new GridPos(8, 0), At(battle, 'c'));
        Assert.Equal(new GridPos(8, 1), At(battle, 'e'));
        Assert.Equal(30, battle.UnitOf('c').Hp);
        Assert.Equal(30, battle.UnitOf('e').Hp);
    }

    [Fact]
    public void Anchor_IsNotOffered_WhenNothingWouldMove()
    {
        // a Pinned target can't be moved: Anchor isn't offered (its reaction stays)
        var pin = TestContent.WithIntellect(TestContent.Spell(
            "pin", SpellSchool.Gravity, Delivery.Melee, 1, 4, TargetRule.AnyUnit, "1d1", new ManaCost(0),
            new ApplyConditionEffect("pinned")));
        var battle = Started(["Ac..."], new FixedDiceRoller(20, 1, 15, 15), Caster(pin, LabPush), Anchored('c'));
        battle.Use('A', pin, 'c');

        var result = battle.Use('A', LabPush, 'c');

        Assert.DoesNotContain(result.Events, e => e is MovementAnchored);
        Assert.True(battle.UnitOf('c').HasReaction);
    }

    // ---- Area spells as the Rulebook has them

    [Fact]
    public void GraviticPull_CastOnTheCaster_PullsEachEnemyWithinThreeTwoCells()
    {
        // c and d are 3 away (15, 15): each pulled 2 cells; e is 5 away, out of the area
        var battle = Started(["c..A..d.e"], new FixedDiceRoller(20, 1, 1, 1, 15, 15), Caster(PullAround),
            Foe('c'), Foe('d'), Foe('e'));

        var result = battle.Use('A', PullAround, 'A');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new GridPos(2, 0), At(battle, 'c'));
        Assert.Equal(new GridPos(4, 0), At(battle, 'd'));
        Assert.Equal(new GridPos(8, 0), At(battle, 'e'));
    }

    [Fact]
    public void GraviticPull_PullsTheNearestEnemyFirst()
    {
        // d (nearer) moves first, so c (farther) isn't stopped by it: no collision
        var battle = Started(["c.d....A"], new FixedDiceRoller(20, 1, 1, 15, 15), Caster(PullArea), Foe('c'), Foe('d'));

        var result = battle.Use('A', PullArea, new GridPos(1, 0));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new GridPos(5, 0), At(battle, 'd'));
        Assert.Equal(new GridPos(3, 0), At(battle, 'c'));
        Assert.DoesNotContain(result.Events, e => e is DiceRolled { Purpose: RollPurpose.CollisionDamage });
    }


    // ---- Dilation

    [Fact]
    public void Dilation_SlowsEachEnemyHit_AndMovesItsTurnToTheEnd_AGrazeGivesNothing()
    {
        // order A (20), c (15), d (10), b (5); one d20 (15): c is hit, d (Defense 17) grazed, b is an ally
        var battle = Started(["A...cd", "....b."], new FixedDiceRoller(20, 15, 10, 5, 15),
            Caster(Dilation), Foe('c'), ('d', TestContent.Dummy(hp: 30, defense: 17), E), Friend('b'));

        var result = battle.Use('A', Dilation, new GridPos(4, 0));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.True(battle.UnitOf('c').HasCondition("slow"));
        Assert.False(battle.UnitOf('d').HasCondition("slow"));
        Assert.False(battle.UnitOf('b').HasCondition("slow"));
        Assert.Equal([Id('A'), Id('d'), Id('b'), Id('c')], battle.State.TurnOrder);
        Assert.Contains(result.Events, e => e is TurnDelayed { Unit.Value: "c" });
        battle.EndTurn('A');
        Assert.Equal(Id('d'), battle.State.ActiveUnit);
    }

    [Fact]
    public void Dilation_DoesntMoveAUnitThatAlreadyActed()
    {
        // c acts first (20), then A (10): c has acted, so its place stays
        var battle = Started(["A...c"], new FixedDiceRoller(10, 20, 15), Caster(Dilation), Foe('c'));
        battle.EndTurn('c');

        var result = battle.Use('A', Dilation, new GridPos(4, 0));

        Assert.True(battle.UnitOf('c').HasCondition("slow"));
        Assert.DoesNotContain(result.Events, e => e is TurnDelayed);
        Assert.Equal([Id('c'), Id('A')], battle.State.TurnOrder);
    }

    // ---- Orbit Lock

    private static CommandResult UsePair(TestBattle battle, AbilityDefinition spell, char first, char second) =>
        battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), spell.Id, battle.UnitOf(first).Position, battle.UnitOf(second).Position));

    [Fact]
    public void OrbitLock_DrawsTheTwoTogether_AndWhenTheyMeet_EachTakesDamageAndIsPinned()
    {
        // one d20 (15) for both: both hit; c 2 → 3 → 4, d 6 → 5: they meet; one 2d6 roll (3, 3) + Might 2 to each
        var battle = Started(["A.c...d"], new FixedDiceRoller(20, 1, 1, 15, 3, 3), Caster(OrbitLock), Foe('c'), Foe('d'));

        var result = UsePair(battle, OrbitLock, 'c', 'd');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new GridPos(4, 0), At(battle, 'c'));
        Assert.Equal(new GridPos(5, 0), At(battle, 'd'));
        Assert.Equal(30 - 8, battle.UnitOf('c').Hp);
        Assert.Equal(30 - 8, battle.UnitOf('d').Hp);
        Assert.True(battle.UnitOf('c').HasCondition("pinned"));
        Assert.True(battle.UnitOf('d').HasCondition("pinned"));
        Assert.False(battle.UnitOf('c').HasCondition("orbit_locked"));
        Assert.Contains(result.Events, e => e is OrbitLockChanged { Locked: false });
        Assert.Single(result.Events.OfType<DiceRolled>(), d => d.Purpose == RollPurpose.Attack && !d.Repeat); // one roll for both
    }

    [Fact]
    public void OrbitLock_NeedsBothHit_AndTheTwoWithinFourOfEachOther()
    {
        var far = Started(["A.c....d"], new FixedDiceRoller(20, 1, 1), Caster(OrbitLock), Foe('c'), Foe('d'));
        Assert.False(UsePair(far, OrbitLock, 'c', 'd').IsAccepted);

        // d (Defense 17) is grazed: nothing moves
        var grazed = Started(["A.c...d"], new FixedDiceRoller(20, 1, 1, 15), Caster(OrbitLock), Foe('c'),
            ('d', TestContent.Dummy(hp: 30, defense: 17), E));
        var result = UsePair(grazed, OrbitLock, 'c', 'd');
        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new GridPos(2, 0), At(grazed, 'c'));
        Assert.Equal(new GridPos(6, 0), At(grazed, 'd'));
        Assert.False(grazed.UnitOf('c').HasCondition("orbit_locked"));
    }

    [Fact]
    public void OrbitLock_HeldApart_DrawsOneCellEachRoundEnd_AndMeetsThen()
    {
        // c is Pinned for the cast: only d slides (6 → 4); at the round end c (no longer Pinned) slides 2 → 3: they meet
        var pin = TerrainTests.Give("pinned");
        var battle = Started(["A.c...d"], new FixedDiceRoller(20, 1, 1, 15, 1, 1), Caster(pin, OrbitLock),
            Foe('c'), Foe('d'));
        battle.Use('A', pin, 'c');

        var result = UsePair(battle, OrbitLock, 'c', 'd');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(new GridPos(2, 0), At(battle, 'c'));
        Assert.Equal(new GridPos(4, 0), At(battle, 'd'));
        Assert.True(battle.UnitOf('c').HasCondition("orbit_locked"));
        Assert.True(battle.UnitOf('d').HasCondition("orbit_locked"));
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('d');

        Assert.Equal(new GridPos(3, 0), At(battle, 'c'));
        Assert.Equal(30 - 4, battle.UnitOf('d').Hp); // 1 + 1 + 2
        Assert.True(battle.UnitOf('d').HasCondition("pinned"));
        Assert.False(battle.UnitOf('d').HasCondition("orbit_locked"));
    }

    [Fact]
    public void OrbitLock_ThatNeverMeets_EndsAfterTwoRoundEnds()
    {
        // a wall keeps them apart: c 2 → 3, d 6 → 5, then nothing moves
        var battle = Started(["..c.#.d", ".......", "....A.."], new FixedDiceRoller(20, 1, 1, 15),
            Caster(OrbitLock), Foe('c'), Foe('d'));
        Assert.True(UsePair(battle, OrbitLock, 'c', 'd').IsAccepted);
        Assert.Equal(new GridPos(3, 0), At(battle, 'c'));
        Assert.Equal(new GridPos(5, 0), At(battle, 'd'));

        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('d'); // round end 1
        Assert.True(battle.UnitOf('c').HasCondition("orbit_locked"));
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('d'); // round end 2

        Assert.False(battle.UnitOf('c').HasCondition("orbit_locked"));
        Assert.False(battle.UnitOf('d').HasCondition("orbit_locked"));
        Assert.Equal(30, battle.UnitOf('c').Hp);
    }

    // ---- Warp Field

    [Fact]
    public void WarpField_AlliesInsideShootAtPlusTwo_AndEnemyShotsCrossingItGetMinusTwo()
    {
        // A's field covers S (1..3); S (Finesse 4) shoots from inside: +2; e's shot at S crosses it: −2
        var warp = Zone(AreaEffect.WarpField);
        var battle = Started(["A.S....e"], new FixedDiceRoller(20, 10, 5, 1, 1),
            Caster(warp), ('S', TestContent.Emberwarden, P), ('e', TestContent.Emberwarden, E));
        Assert.True(battle.Use('A', warp, 'S').IsAccepted);
        battle.EndTurn('A');

        var shot = battle.Use('S', TestContent.RecurveBow.Abilities[0], 'e');
        battle.EndTurn('S');
        var back = battle.Use('e', TestContent.RecurveBow.Abilities[0], 'S');

        Assert.True(shot.IsAccepted, shot.Reason.ToString());
        Assert.Equal(4 + 2, shot.Events.OfType<DiceRolled>().First(d => d.Purpose == RollPurpose.Attack).Modifier);
        Assert.True(back.IsAccepted, back.Reason.ToString());
        Assert.Equal(4 - 2, back.Events.OfType<DiceRolled>().First(d => d.Purpose == RollPurpose.Attack).Modifier);
    }

    [Fact]
    public void WarpField_BendsRangedSpellsToo()
    {
        // e (an enemy mage) Sparks b; with A's field over b, the spell crosses it: −2
        int SparkModifier(bool warped)
        {
            var warp = Zone(AreaEffect.WarpField);
            var battle = Started(["A.b...e"], new FixedDiceRoller(20, 10, 5, 1), Caster(warp), Friend('b'),
                ('e', TestContent.Electrician(TestContent.Spark), E));
            if (warped)
            {
                battle.Use('A', warp, 'b');
            }

            battle.EndTurn('A');
            battle.EndTurn('b');
            var result = battle.Use('e', TestContent.Spark, 'b');
            Assert.True(result.IsAccepted, result.Reason.ToString());
            return result.Events.OfType<DiceRolled>().First(d => d.Purpose == RollPurpose.Attack).Modifier;
        }

        Assert.Equal(SparkModifier(warped: false) - 2, SparkModifier(warped: true));
    }

    [Fact]
    public void WarpField_AlliesInsideShootPastWalls()
    {
        var bow = TestContent.RecurveBow.Abilities[0];
        var plain = Started(["S.#..e"], new FixedDiceRoller(20, 5), ('S', TestContent.Emberwarden, P), Foe('e'));
        Assert.Equal(ValidationReason.NoLineOfSight, plain.Use('S', bow, 'e').Reason);

        var warp = Zone(AreaEffect.WarpField);
        var battle = Started(["AS#..e"], new FixedDiceRoller(20, 10, 5, 1), Caster(warp),
            ('S', TestContent.Emberwarden, P), Foe('e'));
        battle.Use('A', warp, 'S');
        battle.EndTurn('A');

        Assert.Contains(new GridPos(5, 0), battle.Engine.GetTargetingArea(Id('S'), bow.Id).ValidTargets);
        Assert.True(battle.Use('S', bow, 'e').IsAccepted);
    }

    // ---- Zones

    [Fact]
    public void GravityWell_LeavesAWell_ThatDrawsItsUnitsOneCellAtTheRoundEnd()
    {
        // c (3 from the center) is drawn 2 cells now (15; 1d8 5 + 2), then 1 more at the round end, no roll, no damage
        var battle = Started(["A........c"], new FixedDiceRoller(20, 1, 15, 5), Caster(WellZone), Foe('c'));

        battle.Use('A', WellZone, new GridPos(6, 0));
        Assert.Equal(new GridPos(7, 0), At(battle, 'c'));
        battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.Equal(new GridPos(6, 0), At(battle, 'c'));
        Assert.Equal(30 - 7, battle.UnitOf('c').Hp);
        Assert.True(battle.State.AreaEffects.Has(new GridPos(6, 0), AreaEffect.GravityWell));
    }
}
