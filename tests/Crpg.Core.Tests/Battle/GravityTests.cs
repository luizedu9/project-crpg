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
/// The Gravity school (Rulebook §11) and the conditions it plays with (Heavy, Buoyant, Levitated; §7). 'A' is the test
/// mage (Might 2, Finesse 0, Intellect 0, 10 mana, Defense 12); other letters are 30 HP dummies (Defense 12). Most tests
/// use lab versions (<see cref="Free"/>: 1 token, no kinetic) so a test isolates one rule; the real costs have their own
/// test. Initiative rolls come first, one per unit in argument order (A rolls 20).
/// </summary>
public sealed class GravityTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly AbilityDefinition WeighDown = TestContent.WithIntellect(TestContent.Spell(
        "weigh_down", SpellSchool.Gravity, Delivery.Ranged, 1, 6, TargetRule.AnyUnit, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 3, 1), new ApplyConditionEffect("heavy")));

    private static readonly AbilityDefinition Lighten = TestContent.WithIntellect(TestContent.Spell(
        "lighten", SpellSchool.Gravity, Delivery.Ranged, 0, 4, TargetRule.AnyUnit, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 2, 1), new ApplyConditionEffect("buoyant")));

    private static readonly AbilityDefinition Pull = TestContent.WithTokens(2, TestContent.Spell(
        "gravitic_pull", SpellSchool.Gravity, Delivery.Ranged, 2, 6, TargetRule.AnyUnit, "1d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 3, 1), new PullEffect(3, 1, DiceExpression.Parse("1d6"))));

    private static readonly AbilityDefinition Crush = TestContent.WithTokens(2, TestContent.Spell(
        "crush", SpellSchool.Gravity, Delivery.Ranged, 2, 6, TargetRule.Enemy, "2d6",
        new ResourceAndManaCost(EnergyKind.Kinetic, 4, 2),
        new DamageEffect(DiceExpression.Parse("2d6")) { BoostCondition = "heavy", BoostedDamage = DiceExpression.Parse("3d6") }));

    private static readonly AbilityDefinition Levitate = TestContent.WithIntellect(TestContent.WithTokens(2, TestContent.Spell(
        "levitate", SpellSchool.Gravity, Delivery.Ranged, 1, 6, TargetRule.AnyUnit, "1d1",
        new ResourceAndManaCost(EnergyKind.Kinetic, 4, 2), new ApplyConditionEffect("levitated"))));

    private static readonly AbilityDefinition Drop = TestContent.Spell(
        "drop", SpellSchool.Gravity, Delivery.Ranged, 0, 0, TargetRule.Self, "2d6", new ManaCost(1),
        new DropEffect(DiceExpression.Parse("2d6"), DiceExpression.Parse("4d6"), DiceExpression.Parse("1d6")))
        is var drop ? drop with { Spell = drop.Spell! with { ChoosesUnits = true } } : null!;

    /// <summary>Lab Weigh Down as the Rulebook has it: radius 1, enemies only, 2d6 + Might and Heavy.</summary>
    private static readonly AbilityDefinition WeighDownArea = Enemies(Free(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "weigh_down_area", SpellSchool.Gravity, Delivery.Ranged, 2, 6, TargetRule.Cell, "2d6",
            new ResourceAndManaCost(EnergyKind.Kinetic, 4, 2), new DamageEffect(DiceExpression.Parse("2d6")),
            new ApplyConditionEffect("heavy")))));

    /// <summary>Lab Gravitic Pull as the Rulebook has it: radius 1 here, enemies only, nearest the caster first.</summary>
    private static readonly AbilityDefinition PullArea = Enemies(Free(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "pull_area", SpellSchool.Gravity, Delivery.Ranged, 2, 8, TargetRule.Cell, "1d6",
            new ResourceAndManaCost(EnergyKind.Kinetic, 5, 3), new PullEffect(3, 1, DiceExpression.Parse("2d6"))))));

    /// <summary>Lab Crush as the Rulebook has it: radius 1, enemies only, a Frostbitten enemy shatters, Pinned.</summary>
    private static readonly AbilityDefinition CrushArea = Enemies(Free(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "crush_area", SpellSchool.Gravity, Delivery.Ranged, 2, 6, TargetRule.Cell, "3d6",
            new ResourceAndManaCost(EnergyKind.Kinetic, 5, 4), new ShatterBonusEffect(DiceExpression.Parse("1d6")),
            new DamageEffect(DiceExpression.Parse("3d6"))
            {
                BoostCondition = "heavy", BoostedDamage = DiceExpression.Parse("4d6"),
            },
            new ApplyConditionEffect("pinned")))));

    /// <summary>Lab Levitate as the Rulebook has it: radius 1 here, the caster chooses its units.</summary>
    private static readonly AbilityDefinition LevitateArea = Free(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "levitate_area", SpellSchool.Gravity, Delivery.Ranged, 3, 8, TargetRule.Cell, "1d1",
            new ResourceAndManaCost(EnergyKind.Kinetic, 4, 3), new ApplyConditionEffect("levitated"))))
        is var lift ? lift with { Spell = lift.Spell! with { ChoosesUnits = true } } : null!;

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

    // ---- Weigh Down, Lighten (Heavy and Buoyant)

    [Fact]
    public void WeighDown_PaysKineticAndMana_AndMakesAnAllyHeavy_WithoutARoll()
    {
        var rules = RulesConfig.Default with { Magic = MagicRules.Default with { KineticPerStride = 3 } };
        var battle = Started(["A....b", "....z."], new FixedDiceRoller(20, 1, 1), rules, Caster(WeighDown), Friend('b'), Foe('z'));
        Assert.Equal(ValidationReason.NotEnoughResources, battle.Use('A', WeighDown, 'b').Reason);
        battle.Move('A', new GridPos(2, 0)); // a Stride ending 2 away: +3 kinetic

        var result = battle.Use('A', WeighDown, 'b');

        Assert.True(result.IsAccepted);
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.True(battle.UnitOf('b').HasCondition("heavy"));
        Assert.Equal(3, battle.UnitOf('b').StridePerToken); // 6 halved
        Assert.Equal(0, battle.UnitOf('A').Kinetic.Value);
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Lighten_OnYourself_MakesYouBuoyant_AndWeighDownThenRemovesIt()
    {
        var battle = Started(["A..b", "...z"], new FixedDiceRoller(20, 1, 1), Caster(Free(Lighten), Free(WeighDown)), Friend('b'),
            Foe('z'));

        Assert.True(battle.Use('A', Free(Lighten), 'A').IsAccepted);
        Assert.Equal(8, battle.UnitOf('A').StridePerToken); // Stride 6 + 2
        Assert.True(battle.Use('A', Free(Lighten), 'b').IsAccepted);
        var result = battle.Use('A', Free(WeighDown), 'b');

        Assert.Contains(new ConditionRemoved(Id('b'), "buoyant", "Buoyant"), result.Events);
        Assert.True(battle.UnitOf('b').HasCondition("heavy"));
        Assert.False(battle.UnitOf('b').HasCondition("buoyant"));
    }

    [Fact]
    public void WeighDown_OnAnEnemy_IsRolledWithIntellect_AndAGrazeGivesNothing()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 10), Caster(Free(WeighDown)), Foe('c'));

        var result = battle.Use('A', Free(WeighDown), 'c');

        Assert.Contains(result.Events, e => e is AttackRolled { Outcome: RollOutcome.Graze });
        Assert.False(battle.UnitOf('c').HasCondition("heavy"));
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
    public void GraviticPull_StopsBesideTheCaster_WithoutACollision()
    {
        var battle = Started(["A.c..."], new FixedDiceRoller(20, 1, 15), Caster(Free(Pull)), Foe('c'));

        var result = battle.Use('A', Free(Pull), 'c');

        Assert.Equal(new GridPos(1, 0), At(battle, 'c'));
        Assert.DoesNotContain(result.Events, e => e is DiceRolled { Purpose: RollPurpose.CollisionDamage });
        Assert.Equal(30, battle.UnitOf('c').Hp);
        Assert.Equal(20, battle.UnitOf('A').Hp);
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
    public void GraviticPull_OnAHeavyUnit_IsHalved()
    {
        var battle = Started(["A.....c"], new FixedDiceRoller(20, 1, 15, 15), Caster(Free(WeighDown), Free(Pull)), Foe('c'));
        battle.Use('A', Free(WeighDown), 'c');

        battle.Use('A', Free(Pull), 'c');

        Assert.Equal(new GridPos(5, 0), At(battle, 'c')); // 3 halved, rounded down
    }

    // ---- Crush

    [Fact]
    public void Crush_Deals2d6PlusMight_Or3d6AgainstAHeavyTarget()
    {
        var plain = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 2, 2), Caster(Free(Crush)), Foe('c'));
        plain.Use('A', Free(Crush), 'c');
        Assert.Equal(30 - 6, plain.UnitOf('c').Hp);

        var heavy = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 15, 2, 2, 2), Caster(Free(WeighDown), Free(Crush)), Foe('c'));
        heavy.Use('A', Free(WeighDown), 'c');
        heavy.Use('A', Free(Crush), 'c');
        Assert.Equal(30 - 8, heavy.UnitOf('c').Hp);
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
    public void Levitate_AffectsTheChosenUnits_AndAChosenAllyIsntRolledAgainst()
    {
        // b (ally), c and d (enemies) are in the area; the caster chooses b and c: only c is rolled (15)
        var battle = Started(["A...bc", ".....d"], new FixedDiceRoller(20, 1, 1, 1, 15), Caster(LevitateArea),
            Friend('b'), Foe('c'), Foe('d'));

        var result = battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), LevitateArea.Id, new GridPos(4, 0), Chosen: [At(battle, 'b'), At(battle, 'c')]));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Single(result.Events.OfType<AttackRolled>());
        Assert.True(battle.UnitOf('b').HasCondition("levitated"));
        Assert.True(battle.UnitOf('c').HasCondition("levitated"));
        Assert.False(battle.UnitOf('d').HasCondition("levitated"));
    }

    [Fact]
    public void Levitate_WithNoneChosen_AffectsEveryEnemyInTheArea()
    {
        var battle = Started(["A...bc", ".....d"], new FixedDiceRoller(20, 1, 1, 1, 15, 15), Caster(LevitateArea),
            Friend('b'), Foe('c'), Foe('d'));

        Assert.True(battle.Use('A', LevitateArea, new GridPos(4, 0)).IsAccepted);

        Assert.False(battle.UnitOf('b').HasCondition("levitated"));
        Assert.True(battle.UnitOf('c').HasCondition("levitated"));
        Assert.True(battle.UnitOf('d').HasCondition("levitated"));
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
    public void Drop_WithNoLevitatedEnemy_HasNoEffect()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1), Caster(Drop), Foe('c'));

        Assert.Equal(ValidationReason.NoEffect, battle.Use('A', Drop, 'A').Reason);
    }

    [Fact]
    public void Drop_DropsOnlyTheChosenLevitatedUnits()
    {
        var give = TerrainTests.Give("levitated");
        var battle = Started(["A..c.d"], new FixedDiceRoller(20, 1, 1, 3, 3), Caster(give, Drop), Foe('c'), Foe('d'));
        battle.Use('A', give, 'c');
        battle.Use('A', give, 'd');

        var result = battle.Engine.Execute(new UseAbilityCommand(Id('A'), Drop.Id, At(battle, 'A'), Chosen: [At(battle, 'd')]));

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

        var result = battle.Use('A', Drop, 'A');

        Assert.True(result.IsAccepted);
        Assert.Single(result.Events.OfType<AttackRolled>()); // only d's shockwave roll
        Assert.False(battle.UnitOf('c').HasCondition("levitated"));
        Assert.Equal(30 - 8, battle.UnitOf('c').Hp);
        Assert.Equal(30 - 4, battle.UnitOf('d').Hp);
        Assert.Equal(30, battle.UnitOf('b').Hp);
    }

    [Fact]
    public void Drop_OnAHeavyTarget_Falls4d6()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 15, 1, 1, 1, 1),
            Caster(Free(WeighDown), Free(Levitate), Drop), Foe('c'));
        battle.Use('A', Free(WeighDown), 'c');
        battle.Use('A', Free(Levitate), 'c');

        battle.Use('A', Drop, 'A');

        Assert.Equal(30 - 6, battle.UnitOf('c').Hp); // 4 × 1 + Might 2
        Assert.True(battle.UnitOf('c').HasCondition("heavy")); // Levitated removes no other condition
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
    public void WeighDown_HitsEveryEnemyInItsArea_AndAGrazeGivesNoHeavy()
    {
        // one d20 (15): c is hit: 2d6 (3, 3) + 2 and Heavy; d (Defense 17) is grazed: the same roll, (3 + 3 + 2) / 2,
        // no Heavy; b, an ally, is spared
        var battle = Started(["A...cb", ".....d"], new FixedDiceRoller(20, 1, 1, 1, 15, 3, 3),
            Caster(WeighDownArea), Foe('c'), Friend('b'), ('d', TestContent.Dummy(hp: 30, defense: 17), E));

        var result = battle.Use('A', WeighDownArea, new GridPos(5, 0));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(30 - 8, battle.UnitOf('c').Hp);
        Assert.True(battle.UnitOf('c').HasCondition("heavy"));
        Assert.Equal(30 - 4, battle.UnitOf('d').Hp);
        Assert.False(battle.UnitOf('d').HasCondition("heavy"));
        Assert.Equal(30, battle.UnitOf('b').Hp);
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

    [Fact]
    public void Crush_ShattersAFrostbittenEnemy_AndPinsEveryEnemyHit()
    {
        // c is Frostbitten: 3d6 + 1d6 (all 1s) + 2, and its Frostbite ends; d is Heavy: 4d6 (all 1s) + 2
        var frostbite = TerrainTests.Give("frostbite");
        var heavy = TerrainTests.Give("heavy");
        var battle = Started(["A...cd"], new FixedDiceRoller(20, 1, 1, 15, 1, 1, 1, 1, 1, 1, 1, 1),
            Caster(frostbite, heavy, CrushArea), Foe('c'), Foe('d'));
        battle.Use('A', frostbite, 'c');
        battle.Use('A', heavy, 'd');

        var result = battle.Use('A', CrushArea, new GridPos(4, 0));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(30 - 6, battle.UnitOf('c').Hp);
        Assert.False(battle.UnitOf('c').HasCondition("frostbite"));
        Assert.Equal(30 - 6, battle.UnitOf('d').Hp);
        Assert.True(battle.UnitOf('c').HasCondition("pinned"));
        Assert.True(battle.UnitOf('d').HasCondition("pinned"));
    }

    // ---- Zones

    [Fact]
    public void Lighten_MakesTheUnitsInItsZoneBuoyant_EndingHeavy_UntilTheyLeave()
    {
        var heavy = TerrainTests.Give("heavy");
        var lighten = Zone(AreaEffect.Lighten);
        var battle = Started(["A.b....c"], new FixedDiceRoller(20, 1, 1), Caster(heavy, lighten), Friend('b'), Foe('c'));
        battle.Use('A', heavy, 'b');

        Assert.True(battle.Use('A', lighten, new GridPos(2, 0)).IsAccepted);

        Assert.True(battle.UnitOf('b').HasCondition("lightened"));
        Assert.False(battle.UnitOf('b').HasCondition("heavy"));
        Assert.False(battle.UnitOf('A').HasCondition("lightened")); // outside the zone
        Assert.Equal(8, battle.UnitOf('b').StridePerToken); // Stride 6 + 2
        battle.EndTurn('A');
        battle.Move('b', new GridPos(5, 0));
        Assert.False(battle.UnitOf('b').HasCondition("lightened"));
        Assert.True(battle.State.AreaEffects.Has(new GridPos(2, 0), AreaEffect.Lighten));
    }

    [Fact]
    public void Press_DoublesMovement_EndsLevitated_AndBlocksBuoyantAndLevitated()
    {
        var levitate = TerrainTests.Give("levitated");
        var press = Zone(AreaEffect.Press);
        var battle = Started(["A......c", "..b.d..."], new FixedDiceRoller(20, 1, 1, 1),
            Caster(levitate, press), Foe('c'), Friend('b'), Friend('d'));
        battle.Use('A', levitate, 'd');

        var result = battle.Use('A', press, new GridPos(3, 0));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.False(battle.UnitOf('d').HasCondition("levitated"));
        Assert.Equal(1 + 2, battle.Engine.GetReachable(Id('A')).TryGetPath(new GridPos(2, 0))!.Cost);
        battle.Use('A', levitate, 'b');
        Assert.False(battle.UnitOf('b').HasCondition("levitated"));
    }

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
