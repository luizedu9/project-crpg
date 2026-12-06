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

    private static readonly AbilityDefinition Wind = TestContent.Spell(
        "wind", SpellSchool.Atmosphere, Delivery.Melee, 1, 1, TargetRule.Cell, "1d1", new ManaCost(1), new WindEffect())
        with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Downpour = LabArea(
        "downpour", "1d1", 3, new ZoneEffect(AreaEffect.Downpour, 3), new GainHeatEffect(3)) with
    {
        Attack = AttackAttribute.None,
    };

    private static readonly AbilityDefinition HeatWave = LabArea(
        "heat_wave", "1d1", 3, new HeatingEffect(), new ZoneEffect(AreaEffect.HeatWave, 3)) with { DamageType = DamageType.Fire };

    private static readonly AbilityDefinition Tempest = LabArea(
        "tempest", "3d6", 4, new DamageEffect(DiceExpression.Parse("3d6")), new ApplyConditionEffect("wet"),
        new ApplyConditionEffect("charged"), new ZoneEffect(AreaEffect.Tempest, 3));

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
    public void Slipstream_GivesTheCasterAndItsAlliesInRange_NotTheEnemies()
    {
        var battle = Started(["A.Bc"], new FixedDiceRoller(20, 1, 1), Mage(TestContent.Slipstream), Ally('B'), Foe('c'));

        var result = battle.Use('A', TestContent.Slipstream, 'A');

        Assert.True(result.IsAccepted);
        Assert.True(battle.UnitOf('A').HasCondition("slipstream"));
        Assert.True(battle.UnitOf('B').HasCondition("slipstream"));
        Assert.False(battle.UnitOf('c').HasCondition("slipstream"));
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
    public void Wind_MovesTheCloudsAsFarAsTheyCan_AndFeedsTheFires()
    {
        var battle = Started(["A.++...#.c", ".*++......"], new FixedDiceRoller(20, 1), Mage(Wind), Foe('c'));

        var result = battle.Use('A', Wind, new GridPos(1, 0)); // east

        Assert.True(result.IsAccepted);
        Assert.Equal( // a wall at (7, 0) stops the whole cloud after 3 cells
            [new GridPos(5, 0), new GridPos(6, 0), new GridPos(5, 1), new GridPos(6, 1)],
            battle.State.AreaEffects.CellsWith(AreaEffect.ToxicCloud).OrderBy(c => c.Y).ThenBy(c => c.X));
        Assert.Equal(3, battle.State.Ground.RoundsLeft(new GridPos(1, 1), GroundState.Burning));
    }

    [Fact]
    public void Wind_DispersesTheCloudWhoseCellTheCasterPicked()
    {
        var battle = Started(["A.++...c", "..++...."], new FixedDiceRoller(20, 1), Mage(Wind), Foe('c'));

        Assert.Equal(4, battle.Engine.GetChoosableCells(Id('A'), Wind.Id, new GridPos(1, 0)).Count);
        var result = battle.Engine.Execute(new UseAbilityCommand(
            Id('A'), Wind.Id, new GridPos(1, 0), Chosen: [new GridPos(3, 1)]));

        Assert.True(result.IsAccepted);
        Assert.Empty(battle.State.AreaEffects.CellsWith(AreaEffect.ToxicCloud));
    }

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
    public void Downpour_PutsOutFires_WetsTheGroundAndTheUnits_AndGivesThreeHeat()
    {
        var battle = Started(["A...", "..*c", "...."], new FixedDiceRoller(20, 1), Mage(Downpour), Foe('c'));

        var result = battle.Use('A', Downpour, new GridPos(2, 1));

        Assert.True(result.IsAccepted);
        Assert.Empty(result.Events.OfType<AttackRolled>());
        Assert.False(battle.State.Ground.Has(new GridPos(2, 1), GroundState.Burning));
        Assert.True(battle.State.IsWet(new GridPos(2, 1)));
        Assert.True(battle.UnitOf('c').HasCondition("wet"));
        Assert.Equal(3, battle.UnitOf('A').Heat.Value);
        Assert.Equal(3, battle.State.AreaEffects.RoundsLeft(new GridPos(2, 1), AreaEffect.Downpour));
    }

    [Fact]
    public void HeatWave_HeatsItsUnitsWhenCast_DriesTheWater_AndHeatsAUnitStartingItsTurnInside()
    {
        var battle = Started(["A....", "..,c.", "....."], new FixedDiceRoller(20, 1, 15, 2), Mage(HeatWave), Foe('c'));

        battle.Use('A', HeatWave, 'c');

        Assert.True(battle.UnitOf('c').HasCondition("scorched"));
        Assert.Empty(battle.State.Water);
        Assert.Empty(battle.State.Steam); // dried without steam
        battle.EndTurn('A'); // c starts its turn inside: a second heating effect overloads it (1d4 = 2)
        Assert.True(battle.UnitOf('c').HasCondition("overheated"));
        Assert.Equal(28, battle.UnitOf('c').Hp);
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
    public void Tempest_HitsWetsAndChargesWhenCast_AndBattersItsUnitsAtTheRoundEnd()
    {
        var battle = Started(["A...", "..c."], new FixedDiceRoller(20, 1, 15, 1, 1, 1, 4), Mage(Tempest), Foe('c'));

        battle.Use('A', Tempest, 'c');

        Assert.Equal(25, battle.UnitOf('c').Hp); // 1 + 1 + 1 + Might 2
        Assert.True(battle.UnitOf('c').HasCondition("wet"));
        Assert.True(battle.UnitOf('c').HasCondition("charged"));
        battle.EndTurn('A');
        battle.EndTurn('c'); // the round ends: 1d6 = 4, no Might
        Assert.Equal(21, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void Setup_AcceptsAnAtmosphereSpellCostingHeat_AndRejectsWindWithAnArea()
    {
        var heat = Rime with { Spell = Rime.Spell! with { Cost = new ResourceAndManaCost(EnergyKind.Heat, 2, 2) } };
        var wide = TestContent.WithArea(new RadiusArea(1), Wind);

        Assert.NotNull(Create(["A.c"], new FixedDiceRoller(), Mage(heat), Foe('c')));
        Assert.Throws<ArgumentException>(() => Create(["A.c"], new FixedDiceRoller(), Mage(wide), Foe('c')));
    }

    /// <summary>A ranged Atmosphere area spell, radius 1 at a cell 1–6, Intellect, 3 tokens, costing <paramref name="mana"/>.</summary>
    private static AbilityDefinition LabArea(string id, string damage, int mana, params SpellEffect[] effects) =>
        TestContent.WithIntellect(TestContent.WithTokens(3, TestContent.WithArea(new RadiusArea(1), TestContent.Spell(
            id, SpellSchool.Atmosphere, Delivery.Ranged, 1, 6, TargetRule.Cell, damage, new ManaCost(mana), effects))));

    private static AbilityDefinition WithTokens(int tokens, AbilityDefinition spell) => spell with { Tokens = tokens };
}
