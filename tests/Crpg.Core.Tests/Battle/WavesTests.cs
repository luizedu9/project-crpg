using Crpg.Core.Abilities;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Tests.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Waves (Rulebook §15): sound (no sight, walls don't shelter, cast while Blind), Silenced and Hush, the Draw (the nearest
/// charges, also from the spell's own area; §9.7), light (Flare, Searing Beam, Mirage, Sunburst; Dazzled) and dark (Bend
/// Light and Veiled, Shroud and darkness; §4.9). 'A' is the test mage (Might 2, Intellect 0, 10 mana, Defense
/// 12); other letters are 30 HP dummies (Defense 12, Strike and Bow) unless said. <see cref="Charge"/> is a lab spell (no
/// roll, no mana, no sight) that makes a unit Charged. Initiative rolls come first, one per unit in argument order.
/// </summary>
public sealed class WavesTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private const string Charged = "charged";
    private const string Silenced = "silenced";
    private const string Dazzled = "dazzled";
    private const string Veiled = "veiled";

    private static readonly AbilityDefinition Charge = TestContent.WithArea(new RadiusArea(0), TestContent.Spell(
        "charge", SpellSchool.Electric, Delivery.Ranged, 0, 8, TargetRule.Cell, "1d1", new ManaCost(0),
        new ApplyConditionEffect(Charged))) with { Attack = AttackAttribute.None, RequiresLineOfSight = false };

    private static readonly AbilityDefinition Thunderclap = Sound(TestContent.WithIntellect(TestContent.WithArea(
        new RadiusArea(2), TestContent.Spell(
            "thunderclap", SpellSchool.Waves, Delivery.Ranged, 2, 8, TargetRule.Cell, "1d6",
            new ChargeCost(3) { FromArea = true }, new DamageEffect(DiceExpression.Parse("1d6")),
            new ApplyConditionEffect(Silenced)))));

    private static readonly AbilityDefinition ResonantPulse = Sound(TestContent.WithIntellect(TestContent.WithArea(
        new RadiusArea(3), TestContent.Spell(
            "resonant_pulse", SpellSchool.Waves, Delivery.Melee, 0, 0, TargetRule.Self, "1d6",
            new ChargeCost(2) { FromArea = true }, new DamageEffect(DiceExpression.Parse("1d6")),
            new LoseReactionEffect()))))
        is var pulse ? pulse with { Spell = pulse.Spell! with { SparesCaster = true } } : null!;

    private static readonly AbilityDefinition Hush = Sound(TestContent.WithArea(new RadiusArea(1), TestContent.Spell(
        "hush", SpellSchool.Waves, Delivery.Ranged, 2, 8, TargetRule.Cell, "1d1", new ManaCost(4),
        new ZoneEffect(AreaEffect.Hush, 3))))
        is var hush ? hush with { Attack = AttackAttribute.None, Spell = hush.Spell! with { CasterCondition = Charged } }
        : null!;

    private static readonly AbilityDefinition SearingBeam = Beam("searing_beam", fromArea: true);

    private static readonly AbilityDefinition Flare = TestContent.WithIntellect(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "flare", SpellSchool.Waves, Delivery.Ranged, 2, 6, TargetRule.Cell, "1d1",
            new ChargeCost(1) { FromArea = true }, new FlareEffect(1), new ApplyConditionEffect(Dazzled))));

    private static readonly AbilityDefinition BendLight = TestContent.WithTokens(2, TestContent.Spell(
        "bend_light", SpellSchool.Waves, Delivery.Melee, 0, 0, TargetRule.Self, "1d1", new ManaCost(2),
        new ApplyConditionEffect(Veiled)))
        is var bend ? bend with { Attack = AttackAttribute.None, Spell = bend.Spell! with { CasterCondition = Charged } }
        : null!;

    private static readonly AbilityDefinition Shroud = TestContent.WithTokens(3, TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "shroud", SpellSchool.Waves, Delivery.Ranged, 0, 0, TargetRule.Self, "1d1", new ManaCost(3),
            new DarknessEffect())))
        is var shroud ? shroud with { Attack = AttackAttribute.None, Spell = shroud.Spell! with { CasterCondition = Charged } }
        : null!;

    private static readonly AbilityDefinition Mirage = TestContent.Spell(
        "mirage", SpellSchool.Waves, Delivery.Melee, 0, 0, TargetRule.Self, "1d1", new ChargeCost(1),
        new MirageEffect()) with { Cost = AbilityCost.Reaction, Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Sunburst = TestContent.WithIntellect(
        TestContent.WithArea(new RadiusArea(1), TestContent.Spell(
            "sunburst", SpellSchool.Waves, Delivery.Ranged, 2, 8, TargetRule.Cell, "1d6",
            new ChargeCost(4, Draw: 2) { FromArea = true },
            new FlareEffect(1, Unveils: false, SeesIntoDarkness: false),
            new DamageEffect(DiceExpression.Parse("1d6")), new ApplyConditionEffect("blinded"))))
        is var flash ? flash with { DamageType = DamageType.Luminous }
        : null!;

    /// <summary>A lab ranged area blast (Electric, radius 1, 1d6 + Might, no cost) for an enemy caster.</summary>
    private static readonly AbilityDefinition Blast = TestContent.WithIntellect(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell("blast", SpellSchool.Electric, Delivery.Ranged, 2, 8, TargetRule.Cell, "1d6", new ManaCost(0),
            new DamageEffect(DiceExpression.Parse("1d6")))));

    private static readonly AbilityDefinition BlindSelf = SelfCondition("blind_self", "blinded");

    private static readonly AbilityDefinition SilenceSelf = SelfCondition("silence_self", Silenced);

    // ---- sound: Thunderclap

    [Fact]
    public void Thunderclap_ReachesBehindAWall_DrawsFromAChargedEnemyInItsArea_DamagesAndSilences()
    {
        var battle = Started(
            ["A.#..", ".d#c.", "..#.."], new FixedDiceRoller(20, 2, 1, 15, 3), Caster(Charge, Thunderclap),
            Foe('c'), Foe('d'));
        battle.Use('A', Charge, 'c'); // c is 3 away: only the area can pay

        var result = battle.Use('A', Thunderclap, 'c'); // no sight needed; d is behind the wall from the centre

        Assert.True(result.IsAccepted);
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.Equal(7, battle.UnitOf('A').Mana.Value);
        Assert.Equal((25, 25), (battle.UnitOf('c').Hp, battle.UnitOf('d').Hp));
        Assert.True(battle.UnitOf('c').HasCondition(Silenced));
        Assert.True(battle.UnitOf('d').HasCondition(Silenced));
    }

    [Fact]
    public void Thunderclap_CanBeCastWhileBlind_UnlikeOtherRangedSpells()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1), Caster(Charge, BlindSelf, Thunderclap), Foe('c'));
        battle.Use('A', Charge, 'A');
        battle.Use('A', BlindSelf, 'A');

        Assert.True(Validate(battle, 'A', Thunderclap, battle.UnitOf('c').Position).IsValid);
        Assert.Equal(ValidationReason.Blinded, Validate(battle, 'A', Charge, battle.UnitOf('c').Position).Reason);
    }

    // ---- the Draw: the nearest Charged units, any side, never picked (Rulebook §9.7)

    [Fact]
    public void ADraw_TakesTheNearestChargedUnit_AnySide_AndCantBePicked()
    {
        var battle = Started(["AcB......."], new FixedDiceRoller(20, 1, 1), Caster(Charge, Thunderclap),
            Foe('c'), ('B', TestContent.Dummy(hp: 30), P));
        battle.Use('A', Charge, 'c');
        battle.Use('A', Charge, 'B');

        Assert.Equal(ValidationReason.InvalidChosenCell, // no picking
            battle.Use('A', Thunderclap, new GridPos(8, 0), battle.UnitOf('B').Position).Reason);

        var result = battle.Use('A', Thunderclap, new GridPos(8, 0));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.False(battle.UnitOf('c').HasCondition(Charged)); // the enemy, 1 away
        Assert.True(battle.UnitOf('B').HasCondition(Charged)); // the ally, 2 away
    }

    [Fact]
    public void ADraw_InGodMode_StillSpendsTheCharge()
    {
        var battle = Started(["Ac........"], new FixedDiceRoller(20, 1), Caster(Charge, Thunderclap), Foe('c'));
        battle.Use('A', Charge, 'c');
        Assert.True(battle.Engine.Execute(new CheatCommand(new Crpg.Core.Units.UnitId("A"), CheatKind.God, null)).IsAccepted);

        Assert.True(battle.Use('A', Thunderclap, new GridPos(8, 0)).IsAccepted);

        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.Equal(ValidationReason.NoChargeToSpend, battle.Use('A', Thunderclap, new GridPos(8, 0)).Reason);
    }

    // ---- Silenced

    [Fact]
    public void Silenced_NoSpells_NorReactionSpells_UntilItEnds()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 4), Caster(Charge, SilenceSelf, Mirage), Foe('c'));
        battle.Use('A', Charge, 'A');
        battle.Use('A', SilenceSelf, 'A');
        battle.EndTurn('A');

        var strike = battle.Use('c', TestContent.Strike, 'A');
        battle.EndTurn('c');

        Assert.DoesNotContain(strike.Events, e => e is AttackMiraged or ReactionUsed);
        Assert.True(battle.UnitOf('A').HasCondition(Charged));
        Assert.Equal(ValidationReason.Silenced, Validate(battle, 'A', Charge, new GridPos(0, 0)).Reason);
    }

    // ---- Hush

    [Fact]
    public void Hush_SilencesUnitsInside_ForThreeRoundEnds_AndChargesTheCaster()
    {
        var battle = Started(
            ["A....c"], new FixedDiceRoller(20, 1), Caster(Hush), ('c', TestContent.Arcwright() with { Spells = [Charge] }, E));

        var result = battle.Use('A', Hush, 'c');

        Assert.True(result.IsAccepted);
        var at = battle.UnitOf('c').Position;
        Assert.Equal(3, battle.State.AreaEffects.RoundsLeft(at, AreaEffect.Hush));
        Assert.True(battle.UnitOf('A').HasCondition(Charged));
        battle.EndTurn('A');
        Assert.Equal(ValidationReason.Silenced, Validate(battle, 'c', Charge, at).Reason);
        Assert.True(battle.Move('c', new GridPos(3, 0)).IsAccepted); // out of the zone
        Assert.True(Validate(battle, 'c', Charge, new GridPos(3, 0)).IsValid);
    }

    // ---- Resonant Pulse

    [Fact]
    public void ResonantPulse_SparesItsCaster_ReachesBehindWalls_AndTakesTheReactionOnAHit()
    {
        var battle = Started(["A#.c"], new FixedDiceRoller(20, 1, 15, 3), Caster(Charge, ResonantPulse), Foe('c'));
        battle.Use('A', Charge, 'c');

        var result = battle.Use('A', ResonantPulse, 'A');

        Assert.True(result.IsAccepted);
        Assert.Equal(25, battle.UnitOf('c').Hp);
        Assert.False(battle.UnitOf('c').HasReaction);
        Assert.False(battle.UnitOf('c').HasCondition(Charged)); // 3 away, paid from the area
        Assert.Equal(20, battle.UnitOf('A').Hp);
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    // ---- light: Flare

    [Fact]
    public void Flare_DrawsOneCharge_DazzlesEveryUnitInItsArea_AlliesIncluded_AndLightsDarkness()
    {
        var battle = Started(["A.....", "......", "...bc!", "....d."], new FixedDiceRoller(20, 1, 1, 1, 15, 15, 15),
            Caster(Charge, Flare), Friend('b'), Foe('c'), Foe('d'));
        Assert.Equal(ValidationReason.NoChargeToSpend, battle.Use('A', Flare, 'd').Reason); // no charge anywhere
        battle.Use('A', Charge, 'c');

        var result = battle.Use('A', Flare, 'd'); // any unit: d isn't Charged; c's charge in the area pays

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(3, result.Events.OfType<AttackRolled>().Count()); // b (an ally), c and d
        Assert.All(new[] { 'b', 'c', 'd' }, m => Assert.True(battle.UnitOf(m).HasCondition(Dazzled)));
        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.State.AreaEffects.Has(new GridPos(5, 2), AreaEffect.Darkness));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Flare_OnAMiss_StillSpendsItsCharge()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 2), Caster(Charge, Flare), Foe('c'));
        battle.Use('A', Charge, 'c');

        battle.Use('A', Flare, 'c');

        Assert.False(battle.UnitOf('c').HasCondition(Charged));
        Assert.False(battle.UnitOf('c').HasCondition(Dazzled));
    }

    [Fact]
    public void Flare_ReachesAUnitInDarkness_WithoutLineOfSight()
    {
        var engine = Dark(["A.#.c", "..#.."], new FixedDiceRoller(20, 1, 15), [new GridPos(4, 0)],
            Caster(Charge, Flare), Foe('c'));
        engine.Execute(new UseAbilityCommand(Id('A'), Charge.Id, new GridPos(4, 0)));

        var result = engine.Execute(new UseAbilityCommand(Id('A'), Flare.Id, new GridPos(4, 0)));

        Assert.True(result.IsAccepted);
        Assert.True(engine.State.GetUnit(Id('c')).HasCondition(Dazzled));
        Assert.False(engine.State.AreaEffects.Has(new GridPos(4, 0), AreaEffect.Darkness));
    }

    // ---- light: Mirage

    [Fact]
    public void Mirage_LowersAnAttackOnYouOneTier_AndSpendsOneCharged()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 4), Caster(Charge, Mirage), Foe('c'));
        battle.Use('A', Charge, 'A');
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, 'A');

        Assert.Contains(result.Events, e => e is AttackMiraged);
        Assert.Equal(RollOutcome.Graze, result.Events.OfType<AttackRolled>().Single().Outcome); // a Hit, lowered
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Mirage_LowersANatural20ToAHit_AndIsNotOfferedWithoutACharged()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 20, 4), Caster(Charge, Mirage), Foe('c'));
        battle.Use('A', Charge, 'A');
        battle.EndTurn('A');
        var crit = battle.Use('c', TestContent.Strike, 'A');
        Assert.Equal(RollOutcome.Hit, crit.Events.OfType<AttackRolled>().Single().Outcome);

        var bare = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 4), Caster(Mirage), Foe('c'));
        bare.EndTurn('A');
        var hit = bare.Use('c', TestContent.Strike, 'A');
        Assert.DoesNotContain(hit.Events, e => e is AttackMiraged);
        Assert.Equal(RollOutcome.Hit, hit.Events.OfType<AttackRolled>().Single().Outcome);
    }

    // ---- light: Searing Beam, a Draw on its line

    [Fact]
    public void SearingBeam_DrawsFromAUnitOnItsLine_DazzlesAndHeats_ButNotWithoutTheAreaDraw()
    {
        var narrow = Beam("narrow_beam", fromArea: false);
        var battle = Started(["A...c."], new FixedDiceRoller(20, 1, 15, 3), Caster(Charge, SearingBeam, narrow), Foe('c'));
        battle.Use('A', Charge, 'c');

        Assert.Equal(ValidationReason.NoChargeToSpend, Validate(battle, 'A', narrow, new GridPos(5, 0)).Reason);
        var result = battle.Use('A', SearingBeam, new GridPos(5, 0));

        Assert.True(result.IsAccepted);
        var c = battle.UnitOf('c');
        Assert.Equal(25, c.Hp);
        Assert.False(c.HasCondition(Charged));
        Assert.True(c.HasCondition(Dazzled));
        Assert.True(c.HasCondition("scorched"));
    }

    // ---- light: Mirage is self only

    [Fact]
    public void Mirage_AgainstAnAreaSpell_LowersItForTheReactorOnly()
    {
        var battle = Started(
            ["Ab..c"], new FixedDiceRoller(20, 1, 2, 15, 4), Caster(Charge, Mirage), Friend('b'),
            ('c', TestContent.Arcwright() with { Spells = [Blast] }, E));
        battle.Use('A', Charge, 'A');
        battle.EndTurn('A');

        var result = battle.Use('c', Blast, 'A');

        Assert.Single(result.Events.OfType<AttackMiraged>());
        Assert.Single(result.Events.OfType<ReactionUsed>());
        Assert.Equal(
            [RollOutcome.Graze, RollOutcome.Hit],
            result.Events.OfType<AttackRolled>().OrderBy(r => r.Target == Id('A') ? 0 : 1).Select(r => r.Outcome));
        Assert.Equal((17, 24), (battle.UnitOf('A').Hp, battle.UnitOf('b').Hp)); // A: (4 + 2) halved; b: 4 + 2
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
    }

    [Fact]
    public void Mirage_IsNotOffered_ToProtectAnAlly()
    {
        var battle = Started(["A.bc"], new FixedDiceRoller(20, 1, 2, 15, 4), Caster(Charge, Mirage), Friend('b'), Foe('c'));
        battle.Use('A', Charge, 'A');
        battle.EndTurn('A');

        var result = battle.Use('c', TestContent.Strike, 'b');

        Assert.DoesNotContain(result.Events, e => e is AttackMiraged);
        Assert.Equal(RollOutcome.Hit, result.Events.OfType<AttackRolled>().Single().Outcome);
    }

    // ---- light: Sunburst

    [Fact]
    public void Sunburst_DrawsTwoCharges_LightsTheDarkness_DamagesAndBlinds()
    {
        var engine = Dark(["A...c", "....."], new FixedDiceRoller(20, 1, 15, 3), [new GridPos(3, 1)],
            Caster(Charge, Sunburst), Foe('c'));
        engine.Execute(new UseAbilityCommand(Id('A'), Charge.Id, new GridPos(4, 0)));
        engine.Execute(new UseAbilityCommand(Id('A'), Charge.Id, new GridPos(0, 0)));

        var result = engine.Execute(new UseAbilityCommand(Id('A'), Sunburst.Id, new GridPos(4, 0)));

        Assert.True(result.IsAccepted);
        var c = engine.State.GetUnit(Id('c'));
        Assert.False(c.HasCondition(Charged));
        Assert.False(engine.State.GetUnit(Id('A')).HasCondition(Charged)); // the nearest charge: yours
        Assert.False(engine.State.AreaEffects.Has(new GridPos(3, 1), AreaEffect.Darkness));
        Assert.Equal(25, c.Hp);
        Assert.True(c.HasCondition("blinded"));
    }

    [Fact]
    public void Sunburst_NeedsTwoCharges()
    {
        var alone = Dark(["A...c"], new FixedDiceRoller(20, 1), [], Caster(Charge, Sunburst), Foe('c'));
        alone.Execute(new UseAbilityCommand(Id('A'), Charge.Id, new GridPos(4, 0)));
        Assert.Equal(ValidationReason.NoChargeToSpend,
            alone.Validate(new UseAbilityCommand(Id('A'), Sunburst.Id, new GridPos(4, 0))).Reason);
    }

    // ---- dark: Bend Light, Veiled, Shroud

    [Fact]
    public void BendLight_VeilsTheCasterOnly_ChargesIt_AndOnlyAdjacentEnemiesCanTargetIt()
    {
        var battle = Started(["Ad..c", "b...."], new FixedDiceRoller(20, 2, 1, 3), Caster(BendLight), Foe('c'), Foe('d'),
            Friend('b'));

        Assert.True(battle.Use('A', BendLight, 'A').IsAccepted);
        Assert.True(battle.UnitOf('A').HasCondition(Veiled));
        Assert.False(battle.UnitOf('b').HasCondition(Veiled));
        Assert.True(battle.UnitOf('A').HasCondition(Charged));
        battle.EndTurn('A');
        battle.EndTurn('b');

        Assert.Equal(ValidationReason.TargetVeiled, battle.Use('c', TestContent.Bow, 'A').Reason); // 4 away
        battle.EndTurn('c');
        Assert.True(Validate(battle, 'd', TestContent.Strike, battle.UnitOf('A').Position).IsValid); // adjacent
    }

    [Fact]
    public void Veiled_EndsWhenItsHolderAttacks()
    {
        var battle = Started(["A...c", "b...."], new FixedDiceRoller(20, 2, 1, 15, 4, 15, 4),
            Caster(BendLight, TestContent.LabBolt), Friend('b'), Foe('c'));
        battle.Use('A', BendLight, 'A');
        battle.EndTurn('A');

        battle.Use('b', TestContent.Bow, 'c');
        Assert.True(battle.UnitOf('A').HasCondition(Veiled)); // an ally's attack doesn't end it
        battle.EndTurn('b');
        battle.EndTurn('c');

        Assert.True(battle.Use('A', TestContent.LabBolt, 'c').IsAccepted);
        Assert.False(battle.UnitOf('A').HasCondition(Veiled));
    }

    [Fact]
    public void Shroud_IsCastOnYourself_FillingTheAreaAroundYouWithDarkness_AndChargesYou()
    {
        var battle = Started(["....c", ".A...", "....."], new FixedDiceRoller(20, 1), Caster(Shroud), Foe('c'));

        var result = battle.Use('A', Shroud, 'A');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(9, result.Events.OfType<AreaEffectChanged>().Single(e => e.Effect == AreaEffect.Darkness).Added.Count);
        Assert.True(battle.State.IsDark(battle.UnitOf('A').Position));
        Assert.False(battle.State.IsDark(battle.UnitOf('c').Position));
        Assert.True(battle.UnitOf('A').HasCondition(Charged));
        battle.EndTurn('A');
        Assert.False(Validate(battle, 'c', TestContent.Bow, battle.UnitOf('A').Position).IsValid);
    }

    // ---- setup

    [Fact]
    public void Setup_OnlyAWavesAreaSpellDrawsFromItsArea()
    {
        var electric = SearingBeam with { Spell = SearingBeam.Spell! with { School = SpellSchool.Electric } };
        var single = Mirage with { Spell = Mirage.Spell! with { Cost = new ChargeCost(1) { FromArea = true } } };

        Assert.NotNull(Create(["A.c"], new FixedDiceRoller(), Caster(SearingBeam), Foe('c')));
        Assert.Throws<ArgumentException>(() => Create(["A.c"], new FixedDiceRoller(), Caster(electric), Foe('c')));
        Assert.Throws<ArgumentException>(() => Create(["A.c"], new FixedDiceRoller(), Caster(single), Foe('c')));
    }

    /// <summary>Searing Beam (a line of 8, 1d6 for short dice, Dazzled, a heating effect); a Draw from its line if <paramref name="fromArea"/>.</summary>
    private static AbilityDefinition Beam(string id, bool fromArea) =>
        TestContent.WithIntellect(TestContent.WithArea(new LineArea(8), TestContent.Spell(
            id, SpellSchool.Waves, Delivery.Melee, 1, 8, TargetRule.Cell, "1d6", new ChargeCost(3) { FromArea = fromArea },
            new DamageEffect(DiceExpression.Parse("1d6")), new ApplyConditionEffect("dazzled"), new HeatingEffect())))
        with { DamageType = DamageType.Luminous };

    /// <summary>A sound spell (Rulebook §15): walls don't shelter its area, no line of sight, cast while Blind.</summary>
    private static AbilityDefinition Sound(AbilityDefinition spell) =>
        spell with { RequiresLineOfSight = false, Spell = spell.Spell! with { Sound = true } };

    /// <summary>A lab spell giving its caster <paramref name="condition"/> (no roll, no cost).</summary>
    private static AbilityDefinition SelfCondition(string id, string condition) => TestContent.Spell(
        id, SpellSchool.Electric, Delivery.Melee, 0, 0, TargetRule.Self, "1d1", new ManaCost(0),
        new ApplyConditionEffect(condition)) with { Attack = AttackAttribute.None };

    private static ValidationResult Validate(TestBattle battle, char caster, AbilityDefinition spell, GridPos target) =>
        battle.Engine.Validate(new UseAbilityCommand(Id(caster), spell.Id, target));

    private static (char, UnitDefinition, Faction) Caster(params AbilityDefinition[] spells) =>
        ('A', TestContent.Arcwright() with { Spells = spells }, P);

    private static (char, UnitDefinition, Faction) Foe(char marker) => (marker, TestContent.Dummy(hp: 30), E);

    private static (char, UnitDefinition, Faction) Friend(char marker) => (marker, TestContent.Dummy(hp: 30), P);

    /// <summary>A started engine whose <paramref name="dark"/> cells hold darkness (Rulebook §4.9).</summary>
    private static BattleEngine Dark(
        string[] rows,
        IDiceRoller dice,
        IReadOnlyList<GridPos> dark,
        params (char Marker, UnitDefinition Definition, Faction Faction)[] units)
    {
        var parsed = TestMap.Parse(rows);
        var placements = units.Select(u => new UnitPlacement(Id(u.Marker), u.Definition, u.Faction, parsed.At(u.Marker)));
        var engine = new BattleEngine(
            new BattleSetup(parsed.Map, placements.ToList(), TestBattle.TestRules, null, BattleMode.Battle, null,
                dark.Select(c => (c, AreaEffect.Darkness)).ToList()),
            dice, AlwaysReact);
        engine.Start();
        return engine;
    }
}
