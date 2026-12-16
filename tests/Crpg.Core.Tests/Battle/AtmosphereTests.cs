using Crpg.Core.Abilities;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The Atmosphere school (Rulebook §13): Condense, Vaporize, Slipstream, Rime, Wind, Quench and the weather zones. In maps
/// <c>,</c> is water, <c>=</c> ice, <c>*</c> a burning cell, <c>+</c> a Toxic Cloud, <c>#</c> a wall. 'A' is the test mage
/// (Might 2, Intellect 0, 10 mana); the other letters are 30 HP dummies (Defense 12). Initiative rolls come first, one per
/// unit in argument order. The lab spells cost only mana.
/// </summary>
public sealed class AtmosphereTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly AbilityDefinition Vaporize = WithTokens(1, TestContent.WithArea(new RadiusArea(2), LabArea(
        "vaporize", "2d6", 2, new VaporizeEffect(), new DamageEffect(DiceExpression.Parse("2d6")), new HeatingEffect()))) with
    {
        DamageType = DamageType.Fire,
    };

    private static readonly AbilityDefinition Rime = LabArea(
        "rime", "1d1", 3, new RimeEffect(HeatPerCell: 1, MaxHeat: 6), new ChillingEffect()) with { DamageType = DamageType.Ice };

    private static readonly AbilityDefinition Wind = TestContent.WithIntellect(TestContent.WithArea(new ConeArea(5),
        TestContent.Spell("wind", SpellSchool.Atmosphere, Delivery.Ranged, 1, 5, TargetRule.Cell, "1d1", new ManaCost(1),
            new WindEffect(), new PushEffect(1, DiceExpression.Parse("1d6"), GrazeShoves: false))));

    private static readonly AbilityDefinition Cyclone = TestContent.WithArea(new RadiusArea(2), LabArea(
        "cyclone", "1d6", 3, new DamageEffect(DiceExpression.Parse("1d6")), new ChillingEffect(), new GravityWellEffect(1, 0, null),
        new ZoneEffect(AreaEffect.Cyclone, 3))) with { DamageType = DamageType.Ice };

    private static readonly AbilityDefinition HeatWave = LabArea(
        "heat_wave", "2d6", 3, new DamageEffect(DiceExpression.Parse("2d6")), new HeatingEffect(),
        new ZoneEffect(AreaEffect.HeatWave, 3)) with { DamageType = DamageType.Fire };

    private static readonly AbilityDefinition Tempest = LabArea(
        "tempest", "3d6", 4, new DamageEffect(DiceExpression.Parse("3d6")), new ApplyConditionEffect("wet"),
        new ApplyConditionEffect("charged"), new ZoneEffect(AreaEffect.Tempest, 3)) with { DamageType = DamageType.Electric };

    /// <summary>An enemy's fire in radius 1 (a heating effect, no damage), to Quench.</summary>
    private static readonly AbilityDefinition HeatBurst = TestContent.WithIntellect(TestContent.WithArea(new RadiusArea(1),
        TestContent.Spell("heat_burst", SpellSchool.Thermal, Delivery.Ranged, 1, 6, TargetRule.Cell, "1d1",
            new ManaCost(2), new HeatingEffect()))) with { DamageType = DamageType.Fire };

    private static (char, UnitDefinition, Faction) Foe(char marker) => (marker, TestContent.Dummy(hp: 30), E);

    private static (char, UnitDefinition, Faction) Ally(char marker) => (marker, TestContent.Dummy(hp: 30), P);

    private static (char, UnitDefinition, Faction) Mage(params AbilityDefinition[] spells) =>
        ('A', TestContent.Arcwright() with { Spells = spells }, P);

    [Fact]
    public void Condense_WetsEveryDryCellOfItsArea_WithoutARoll_AndGivesThreeHeat()
    {
        var battle = Started(["A...", "..c.", "...."], new FixedDiceRoller(20, 1), Mage(TestContent.Condense), Foe('c'));

        var result = battle.Use('A', TestContent.Condense, 'c');

        Assert.True(result.IsAccepted);
        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.Equal(9, battle.State.Water.Count);
        Assert.True(battle.UnitOf('c').HasCondition("wet"));
        Assert.Equal(3, battle.UnitOf('A').Heat.Value); // knowing an Atmosphere spell gives the Heat pool (Rulebook §9.2)
    }

    [Fact]
    public void Condense_OnABurningCell_BoilsIntoSteam_AndPutsTheFireOut()
    {
        var battle = Started(["A..*", "..c.", "...."], new FixedDiceRoller(20, 1), Mage(TestContent.Condense), Foe('c'));
        Assert.True(battle.State.Ground.Has(new GridPos(3, 0), GroundState.Burning));

        battle.Use('A', TestContent.Condense, 'c');

        Assert.False(battle.State.Ground.Has(new GridPos(3, 0), GroundState.Burning));
        Assert.True(battle.State.AreaEffects.Has(new GridPos(3, 0), AreaEffect.Steam));
        Assert.False(battle.State.IsWet(new GridPos(3, 0)));
    }

    [Fact]
    public void Vaporize_BoilsTheWetAndIcyCells_AndScaldsOnlyTheUnitsOnThem()
    {
        var battle = Started(["A......", "...c.d="], new FixedDiceRoller(20, 1, 1, 15, 3, 3),
            Mage(TestContent.Condense, Vaporize), Foe('c'), Foe('d'));
        battle.Use('A', TestContent.Condense, 'c'); // c's cell and those around it are wet; d's isn't

        var result = battle.Use('A', Vaporize, new GridPos(4, 1));

        Assert.True(result.IsAccepted);
        Assert.Equal(22, battle.UnitOf('c').Hp); // 3 + 3 + Might 2
        Assert.True(battle.UnitOf('c').HasCondition("scorched"));
        Assert.Equal(30, battle.UnitOf('d').Hp);
        Assert.Empty(battle.State.Water);
        Assert.False(battle.State.Ground.Has(new GridPos(6, 1), GroundState.Ice));
        Assert.Contains(new GridPos(6, 1), battle.State.Steam);
    }

    [Fact]
    public void Steam_BlocksTheLineToItsDeeperCells_ButNotAnAreaSpreadingFromItsEdge()
    {
        var battle = Started(["A..,,,,,.c"], new FixedDiceRoller(20, 1), Mage(Vaporize), Foe('c'));
        battle.Use('A', Vaporize, new GridPos(5, 0)); // steam on (2..7, 0)
        Assert.Contains(new GridPos(2, 0), battle.State.Steam);

        var cells = battle.Engine.GetAreaCells(TestBattle.Id('A'), Vaporize.Id, new GridPos(2, 0));

        Assert.Equal([new GridPos(0, 0), new GridPos(1, 0), new GridPos(2, 0), new GridPos(3, 0), new GridPos(4, 0)], cells);
        Assert.Equal(Crpg.Core.Battle.Validation.ValidationReason.NoLineOfSight, battle.Use('A', Vaporize, new GridPos(4, 0)).Reason);
    }

    [Fact]
    public void Slipstream_IsItsSidesTailwind_NoOpportunityAttacks_StridePlusTwo_EnemiesMinusTwo()
    {
        // the tailwind covers (2..4, 0..2): B and the foe c beside it are inside, the caster isn't
        var battle = Started(["A.....", "...Bc.", "......"], new FixedDiceRoller(20, 1, 1),
            Mage(TestContent.Slipstream), Ally('B'), Foe('c'));

        var result = battle.Use('A', TestContent.Slipstream, new GridPos(3, 1));

        Assert.True(result.IsAccepted);
        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.True(battle.State.AreaEffects.Has(new GridPos(3, 1), AreaEffect.Slipstream));
        Assert.Equal(P, Tailwind.Side(battle.State, new GridPos(3, 1)));
        Assert.Equal(6 + 2, Tailwind.StrideOf(battle.State, battle.UnitOf('B')));
        Assert.Equal(6 - 2, Tailwind.StrideOf(battle.State, battle.UnitOf('c')));
        Assert.Equal(battle.UnitOf('A').StridePerToken, Tailwind.StrideOf(battle.State, battle.UnitOf('A')));
        Assert.Empty(battle.Engine.PreviewMove(battle.UnitOf('B').Id, new GridPos(1, 1))); // leaves c's reach freely
    }

    [Fact]
    public void Slipstream_EndsAfterItsRoundEnds_AndIsForgotten()
    {
        var battle = Started(["A.....", "...Bc.", "......"], new FixedDiceRoller(20, 1, 1),
            Mage(TestContent.Slipstream), Ally('B'), Foe('c'));
        battle.Use('A', TestContent.Slipstream, new GridPos(3, 1));
        var cast = battle.State.Round;

        while (battle.State.Round < cast + 3)
        {
            Assert.True(battle.Engine.Execute(new EndTurnCommand(battle.State.ActiveUnit!.Value)).IsAccepted);
        }

        Assert.False(battle.State.AreaEffects.Has(new GridPos(3, 1), AreaEffect.Slipstream));
        Assert.Null(Tailwind.Side(battle.State, new GridPos(3, 1)));
        Assert.Equal(battle.UnitOf('B').StridePerToken, Tailwind.StrideOf(battle.State, battle.UnitOf('B')));
    }

    [Fact]
    public void Rime_FreezesTheWetCells_GainsHeatForEach_AndChillsEveryUnitInTheArea()
    {
        var battle = Started(["A.....", "..,c,.", "..,,.."], new FixedDiceRoller(20, 1, 15), Mage(Rime), Foe('c'));

        var result = battle.Use('A', Rime, 'c');

        Assert.True(result.IsAccepted);
        Assert.Equal(4, battle.State.Ground.CellsWith(GroundState.Ice).Count);
        Assert.Empty(battle.State.Water);
        Assert.Equal(4, battle.UnitOf('A').Heat.Value);
        Assert.True(battle.UnitOf('c').HasCondition("chilled")); // its dry cell: rolled against all the same
    }

    [Fact]
    public void Wind_BlowsTheAirborneEffectsOutOfItsCone_ThenPushesEachUnitOneCell()
    {
        var battle = Started(["+A+c...", "......."], new FixedDiceRoller(20, 1, 15), Mage(Wind), Foe('c'));
        var state = battle.State;

        var result = battle.Use('A', Wind, new GridPos(2, 0)); // east

        Assert.True(result.IsAccepted);
        Assert.Contains(result.Events, e => e is AreaEffectChanged { Effect: AreaEffect.ToxicCloud } changed
            && changed.Removed.Contains(new GridPos(2, 0)));
        Assert.Equal([new GridPos(0, 0)], state.AreaEffects.CellsWith(AreaEffect.ToxicCloud)); // behind: untouched
        Assert.Equal(new GridPos(4, 0), battle.UnitOf('c').Position); // a Hit: 1 cell away
    }

    [Fact]
    public void Wind_OnAGraze_MovesNoOne()
    {
        var battle = Started(["A.c...."], new FixedDiceRoller(20, 1, 9), Mage(Wind), Foe('c'));

        var result = battle.Use('A', Wind, new GridPos(1, 0));

        Assert.Contains(result.Events, e => e is AttackRolled { Outcome: RollOutcome.Graze });
        Assert.Equal(new GridPos(2, 0), battle.UnitOf('c').Position);
    }

    [Fact]
    public void Wind_OverAWeatherZonesEdge_DoesNothing_OverItsCentre_BlowsTheWholeZoneAway()
    {
        var battle = Started(["A........", ".........", "........c"], new FixedDiceRoller(20, 1),
            Mage(Wind, TestContent.Slipstream), Foe('c'));
        battle.Use('A', TestContent.Slipstream, new GridPos(6, 1)); // (5..7, 0..2), centred on (6, 1)
        Assert.Equal(new GridPos(6, 1), WeatherCentre.Of(battle.State, new GridPos(5, 0), AreaEffect.Slipstream));
        Assert.Equal([(AreaEffect.Slipstream, new GridPos(6, 1))], WeatherCentre.All(battle.State));
        battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.True(battle.Use('A', Wind, new GridPos(1, 0)).IsAccepted); // the gust reaches its edge, not its centre
        Assert.Equal(9, battle.State.AreaEffects.CellsWith(AreaEffect.Slipstream).Count);
        battle.EndTurn('A');
        battle.EndTurn('c');

        battle.Move('A', new GridPos(1, 1));
        Assert.True(battle.Use('A', Wind, new GridPos(2, 1)).IsAccepted); // over its centre

        Assert.Empty(battle.State.AreaEffects.CellsWith(AreaEffect.Slipstream)); // (7, 2) too, out of the cone
        Assert.Empty(WeatherCentre.All(battle.State));
        Assert.Null(Tailwind.Side(battle.State, new GridPos(7, 2)));
    }

    [Fact]
    public void Wind_NeverBlowsHushAway_EvenOverItsCentre()
    {
        var hush = Ground("hush_zone", new ZoneEffect(AreaEffect.Hush, 3));
        var battle = Started(["A........", ".........", "........c"], new FixedDiceRoller(20, 1),
            Mage(Wind, hush), Foe('c'));
        battle.Use('A', hush, new GridPos(3, 1)); // (2..4, 0..2)
        battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.True(battle.Use('A', Wind, new GridPos(1, 0)).IsAccepted); // the cone covers its centre

        Assert.Equal(9, battle.State.AreaEffects.CellsWith(AreaEffect.Hush).Count);
    }

    [Fact]
    public void Wind_NeverBlowsAGravityZoneAway_EvenOverItsCentre()
    {
        var warp = Ground("warp_zone", new ZoneEffect(AreaEffect.WarpField, 3));
        var well = Ground("well_zone", new GravityWellEffect(2, 1, null), new ZoneEffect(AreaEffect.GravityWell, 3));
        var battle = Started(["A........", ".........", "........c"], new FixedDiceRoller(20, 1),
            Mage(Wind, warp, well), Foe('c'));
        battle.Use('A', warp, new GridPos(3, 0));
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.Use('A', well, new GridPos(4, 2));
        battle.EndTurn('A');
        battle.EndTurn('c');
        var warped = battle.State.AreaEffects.CellsWith(AreaEffect.WarpField).ToList();
        var wells = battle.State.AreaEffects.CellsWith(AreaEffect.GravityWell).ToList();
        Assert.NotEmpty(warped);
        Assert.NotEmpty(wells);
        Assert.Null(WeatherCentre.Of(battle.State, new GridPos(3, 0), AreaEffect.WarpField)); // no "Wind blows it away" text
        Assert.Null(WeatherCentre.Of(battle.State, new GridPos(4, 2), AreaEffect.GravityWell));
        var gust = battle.Engine.GetAreaCells(Id('A'), Wind.Id, new GridPos(1, 0));
        Assert.Contains(new GridPos(3, 0), gust);
        Assert.Contains(new GridPos(4, 2), gust);

        var result = battle.Use('A', Wind, new GridPos(1, 0)); // the gust covers both centres

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.DoesNotContain(result.Events, e => e is AreaEffectChanged);
        Assert.Equal(warped, battle.State.AreaEffects.CellsWith(AreaEffect.WarpField));
        Assert.Equal(wells, battle.State.AreaEffects.CellsWith(AreaEffect.GravityWell));
    }

    /// <summary>A lab gravity zone spell: radius 1 on a cell, 1 token, no roll.</summary>
    private static AbilityDefinition Ground(string id, params SpellEffect[] effects) => WithTokens(1, TestContent.WithArea(
        new RadiusArea(1), TestContent.Spell(id, SpellSchool.Gravity, Delivery.Ranged, 0, 8, TargetRule.Cell, "1d1",
            new ManaCost(1), effects))) with { Attack = AttackAttribute.None };

    [Fact]
    public void Quench_ProtectsTheWholeGroupForTheRestOfTheSpell_WettingEach_AndGainingHeat()
    {
        var pyromancer = TestContent.Arcwright() with { Spells = [HeatBurst] };
        var battle = Started(["A.BC...e"], new FixedDiceRoller(1, 1, 1, 20, 15, 15),
            Mage(TestContent.Quench), Ally('B'), Ally('C'), ('e', pyromancer, E));

        var result = battle.Use('e', HeatBurst, new GridPos(3, 0));

        Assert.Single(result.Events.OfType<ReactionUsed>()); // one offer: C is covered without asking again
        foreach (var marker in "BC")
        {
            Assert.False(battle.UnitOf(marker).HasCondition("scorched"));
            Assert.True(battle.UnitOf(marker).HasCondition("wet"));
        }

        Assert.Equal(2, battle.UnitOf('A').Heat.Value);
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Cyclone_ChillsAndPullsEachUnitOneCellTowardItsCentre_CostsDoubleMovement_ChillsAtTurnEnd_PullsAtRoundEnd()
    {
        var battle = Started(["A.......", "......c.", "........"], new FixedDiceRoller(20, 1, 15, 3, 2), Mage(Cyclone),
            Foe('c'));

        var result = battle.Use('A', Cyclone, new GridPos(4, 1));

        Assert.True(result.IsAccepted);
        Assert.Equal(new GridPos(5, 1), battle.UnitOf('c').Position); // a Hit: 1 cell toward the centre
        Assert.Equal(25, battle.UnitOf('c').Hp); // 3 + Might 2 Ice
        Assert.True(battle.UnitOf('c').HasCondition("chilled"));
        Assert.Equal(3, battle.State.AreaEffects.RoundsLeft(new GridPos(4, 1), AreaEffect.Cyclone));
        Assert.Equal(2, battle.State.Map.EnterCost(new GridPos(3, 1), 1)); // its cells cost double movement
        Assert.Equal(1, battle.State.Map.EnterCost(new GridPos(7, 1), 1)); // outside it: normal
        battle.EndTurn('A');
        battle.EndTurn('c'); // c ends its turn inside: chilled again, an overload (1d4 = 2); then the round end pulls

        Assert.True(battle.UnitOf('c').HasCondition("frostbite"));
        Assert.Equal(new GridPos(4, 1), battle.UnitOf('c').Position);
        Assert.Equal(23, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void Cyclone_OnAGraze_PullsNoOne_HalfDamage_NoChill()
    {
        var battle = Started(["A.......", "......c.", "........"], new FixedDiceRoller(20, 1, 9, 3), Mage(Cyclone), Foe('c'));

        battle.Use('A', Cyclone, new GridPos(4, 1));

        Assert.Equal(new GridPos(6, 1), battle.UnitOf('c').Position);
        Assert.Equal(27, battle.UnitOf('c').Hp); // half of 3 + Might 2, rounded up
        Assert.False(battle.UnitOf('c').HasCondition("chilled"));
    }

    [Fact]
    public void HeatWave_BurnsAndHeatsItsUnitsWhenCast_ThawsIce_BoilsWater_AndHeatsAUnitEndingItsTurnInside()
    {
        var battle = Started(["A....", "..,c=", "....."], new FixedDiceRoller(20, 1, 15, 1, 1, 2), Mage(HeatWave), Foe('c'));

        battle.Use('A', HeatWave, 'c');

        Assert.Equal(26, battle.UnitOf('c').Hp); // 1 + 1 + Might 2 Fire
        Assert.True(battle.UnitOf('c').HasCondition("scorched"));
        Assert.Equal([new GridPos(4, 1)], battle.State.Water); // the ice thawed into water
        Assert.Contains(new GridPos(2, 1), battle.State.Steam); // the water boiled
        battle.EndTurn('A'); // c starts its turn inside: nothing
        Assert.False(battle.UnitOf('c').HasCondition("overheated"));
        battle.EndTurn('c'); // c ends its turn inside: a second heating effect overloads it (1d4 = 2)
        Assert.True(battle.UnitOf('c').HasCondition("overheated"));
        Assert.Equal(24, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void HeatWave_HeatsAUnitThatWalksIn_OnceForTheWalk()
    {
        var battle = Started([".......", "B......", "A.....c"], new FixedDiceRoller(20, 10, 1), Mage(HeatWave), Ally('B'),
            Foe('c'));
        battle.Use('A', HeatWave, new GridPos(4, 1)); // nobody inside: no roll
        battle.EndTurn('A');

        var result = battle.Move('B', new GridPos(5, 1)); // enters at (3, 1), then walks on inside

        Assert.True(result.IsAccepted);
        Assert.True(battle.UnitOf('B').HasCondition("scorched"));
        Assert.False(battle.UnitOf('B').HasCondition("overheated"));
    }

    [Fact]
    public void Tempest_HitsWetsAndChargesWhenCast_RainsOnItsCells_AndRechargesAUnitEndingItsTurnInside()
    {
        var battle = Started(["A...", "..c."], new FixedDiceRoller(20, 1, 15, 1, 1, 1), Mage(Tempest), Foe('c'));

        battle.Use('A', Tempest, 'c');

        Assert.Equal(25, battle.UnitOf('c').Hp); // 1 + 1 + 1 + Might 2
        Assert.True(battle.UnitOf('c').HasCondition("wet"));
        Assert.True(battle.UnitOf('c').HasCondition("charged"));
        Assert.True(battle.State.IsWet(new GridPos(1, 0))); // the rain: every cell of its area
        Assert.True(battle.State.IsWet(new GridPos(3, 1)));
        Assert.False(battle.State.IsWet(new GridPos(0, 0))); // outside it: dry
        battle.EndTurn('A');
        var roundEnd = battle.EndTurn('c'); // c ends its turn inside: Wet and Charged again; the round end deals no damage
        Assert.Contains(roundEnd.Events, e => e is ConditionApplied { ConditionId: "charged" });
        Assert.Contains(roundEnd.Events, e => e is ConditionApplied { ConditionId: "wet" });
        Assert.Equal(25, battle.UnitOf('c').Hp);
        Assert.DoesNotContain(roundEnd.Events, e => e is DamageDealt);
    }

    [Fact]
    public void Setup_AcceptsAnAtmosphereSpellCostingHeat_RejectsOneCostingKinetic_AndWindWithoutAnArea()
    {
        var heat = Rime with { Spell = Rime.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Heat, 2, 2) } };
        var kinetic = Rime with { Spell = Rime.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Kinetic, 1, 1) } };
        var wide = Wind with { Spell = Wind.Spell! with { Area = null } };

        Assert.NotNull(Create(["A.c"], new FixedDiceRoller(), Mage(heat), Foe('c')));
        Assert.Throws<ArgumentException>(() => Create(["A.c"], new FixedDiceRoller(), Mage(kinetic), Foe('c')));
        Assert.Throws<ArgumentException>(() => Create(["A.c"], new FixedDiceRoller(), Mage(wide), Foe('c')));
    }

    /// <summary>A ranged Atmosphere area spell, radius 1 at a cell 1–6, Intellect, 3 tokens, costing <paramref name="mana"/>.</summary>
    private static AbilityDefinition LabArea(string id, string damage, int mana, params SpellEffect[] effects) =>
        TestContent.WithIntellect(TestContent.WithTokens(3, TestContent.WithArea(new RadiusArea(1), TestContent.Spell(
            id, SpellSchool.Atmosphere, Delivery.Ranged, 1, 6, TargetRule.Cell, damage, new ManaCost(mana), effects))));

    private static AbilityDefinition WithTokens(int tokens, AbilityDefinition spell) => spell with { Tokens = tokens };
}
