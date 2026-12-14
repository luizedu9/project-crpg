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
/// The light spells of the Waves school (Rulebook §15), their conditions (Dazzled, Veiled; §7) and darkness (§4.9).
/// 'A' is the test mage (Might 2, Intellect 0, 10 mana, Defense 12); other letters are 30 HP dummies (Defense 12, Strike
/// and Bow). <see cref="Charge"/> is a lab spell (no roll, no mana) that makes a unit Charged. Initiative rolls come first,
/// one per unit in argument order (A rolls 20).
/// </summary>
public sealed class LightTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;
    private const string Charged = "charged";
    private const string Dazzled = "dazzled";
    private const string Veiled = "veiled";

    private static readonly AbilityDefinition Charge = TestContent.WithArea(new RadiusArea(0), TestContent.Spell(
        "charge", SpellSchool.Electric, Delivery.Ranged, 0, 8, TargetRule.Cell, "1d1", new ManaCost(0),
        new ApplyConditionEffect(Charged))) with { Attack = AttackAttribute.None, RequiresLineOfSight = false };

    private static readonly AbilityDefinition Dazzle = TestContent.Spell(
        "dazzle", SpellSchool.Electric, Delivery.Ranged, 0, 8, TargetRule.AnyUnit, "1d1", new ManaCost(0),
        new ApplyConditionEffect(Dazzled)) with { Attack = AttackAttribute.None, RequiresLineOfSight = false };

    private static readonly AbilityDefinition Flare = TestContent.WithIntellect(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell(
            "flare", SpellSchool.Waves, Delivery.Ranged, 2, 6, TargetRule.Cell, "1d1",
            new ChargeCost(1) { FromArea = true, Nearest = true },
            new FlareEffect(1), new ApplyConditionEffect(Dazzled))));

    private static readonly AbilityDefinition SearingBeam = TestContent.WithIntellect(TestContent.WithTokens(2,
        TestContent.Spell(
            "searing_beam", SpellSchool.Waves, Delivery.Ranged, 2, 8, TargetRule.Enemy, "1d8", new ChargeCost(2),
            new DamageEffect(DiceExpression.Parse("1d8"))
            {
                BoostCondition = Dazzled,
                BoostedDamage = DiceExpression.Parse("2d8"),
            },
            new ApplyConditionEffect(Dazzled)))) with { DamageType = DamageType.Luminous };

    private static readonly AbilityDefinition Mirage = TestContent.Spell(
        "mirage", SpellSchool.Waves, Delivery.Melee, 0, 0, TargetRule.Self, "1d1", new ChargeCost(1),
        new MirageEffect()) with { Cost = AbilityCost.Reaction, Attack = AttackAttribute.None };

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

    /// <summary>A lab version of <paramref name="spell"/> costing 1 token.</summary>
    private static AbilityDefinition OneToken(AbilityDefinition spell) => spell with { Tokens = 1 };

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
            new BattleSetup(parsed.Map, placements.ToList(), null, null, BattleMode.Battle, null,
                dark.Select(c => (c, AreaEffect.Darkness)).ToList()),
            dice, AlwaysReact);
        engine.Start();
        return engine;
    }

    private static CommandResult Cast(BattleEngine engine, char caster, AbilityDefinition spell, GridPos target) =>
        engine.Execute(new UseAbilityCommand(Id(caster), spell.Id, target));

    // ---- Searing Beam and spending one Charged

    [Fact]
    public void SearingBeam_SpendsTheCastersCharged_Deals1d8PlusMightLuminous_AndDazzles()
    {
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 5), Caster(Charge, SearingBeam), Foe('c'));
        Assert.Equal(ValidationReason.NoChargeToSpend, battle.Use('A', SearingBeam, 'c').Reason);
        battle.Use('A', Charge, 'A');

        var result = battle.Use('A', SearingBeam, 'c');

        Assert.True(result.IsAccepted);
        var dealt = result.Events.OfType<DamageDealt>().Single();
        Assert.Equal((7, DamageType.Luminous), (dealt.Amount, dealt.Type)); // 1d8 (5) + Might 2
        Assert.True(battle.UnitOf('c').HasCondition(Dazzled));
        Assert.False(battle.UnitOf('A').HasCondition(Charged));
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void SearingBeam_AgainstADazzledTarget_Rolls2d8()
    {
        var beam = OneToken(SearingBeam);
        var battle = Started(["A..c"], new FixedDiceRoller(20, 1, 15, 5, 5), Caster(Charge, Dazzle, beam), Foe('c'));
        battle.Use('A', Charge, 'A');
        battle.Use('A', Dazzle, 'c');

        var result = battle.Use('A', beam, 'c');

        Assert.Equal(12, result.Events.OfType<DamageDealt>().Single().Amount); // 2d8 (5 + 5) + Might 2
    }

    [Fact]
    public void SpendingOneCharged_TakesYoursFirst_OrTheUnitYouPick_WithinTwo()
    {
        var beam = OneToken(SearingBeam);
        var battle = Started(["Ab..c"], new FixedDiceRoller(20, 1, 1, 15, 5), Caster(Charge, beam), Friend('b'), Foe('c'));
        battle.Use('A', Charge, 'A');
        battle.Use('A', Charge, 'b');
        var target = battle.UnitOf('c').Position;
        var sources = battle.Engine.GetChoosableCells(Id('A'), beam.Id, target);
        Assert.Equal(new[] { battle.UnitOf('A').Position, battle.UnitOf('b').Position }, sources);

        var result = battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), beam.Id, target, null, [battle.UnitOf('b').Position]));

        Assert.True(result.IsAccepted);
        Assert.True(battle.UnitOf('A').HasCondition(Charged));
        Assert.False(battle.UnitOf('b').HasCondition(Charged));
    }

    [Fact]
    public void SpendingOneCharged_CanTakeAnEnemysWithinTwo_ButNotFartherAway()
    {
        var beam = OneToken(SearingBeam);
        var near = Started(["A.c"], new FixedDiceRoller(20, 1, 15, 5), Caster(Charge, beam), Foe('c'));
        near.Use('A', Charge, 'c');
        Assert.True(near.Use('A', beam, 'c').IsAccepted); // the target's own Charged pays
        Assert.False(near.UnitOf('c').HasCondition(Charged));

        var far = Started(["A..c"], new FixedDiceRoller(20, 1), Caster(Charge, beam), Foe('c'));
        far.Use('A', Charge, 'c');
        Assert.Equal(ValidationReason.NoChargeToSpend, far.Use('A', beam, 'c').Reason);
    }

    // ---- Flare

    [Fact]
    public void Flare_DrawsOneCharge_DazzlesEveryUnitWithinOne_AlliesIncluded_AndLightsDarkness()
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
        Cast(engine, 'A', Charge, new GridPos(4, 0));

        var result = Cast(engine, 'A', Flare, new GridPos(4, 0));

        Assert.True(result.IsAccepted);
        Assert.True(engine.State.GetUnit(Id('c')).HasCondition(Dazzled));
        Assert.False(engine.State.AreaEffects.Has(new GridPos(4, 0), AreaEffect.Darkness));
    }

    // ---- Mirage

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

    // ---- Bend Light and Veiled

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
        Assert.True(battle.Engine.Validate(new UseAbilityCommand(Id('d'), TestContent.Strike.Id,
            battle.UnitOf('A').Position)).IsValid); // adjacent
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

    // ---- Shroud and darkness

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
        Assert.False(battle.Engine.Validate(new UseAbilityCommand(Id('c'), TestContent.Bow.Id, battle.UnitOf('A').Position)).IsValid);
    }
}
