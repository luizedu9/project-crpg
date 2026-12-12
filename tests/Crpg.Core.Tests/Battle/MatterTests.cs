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
/// The Matter school (Rulebook §17) and Radiated going off (§7). 'A' is the test mage (Might 2, Intellect 0,
/// 10 mana, Defense 12, 20 HP, 3 of each component) knowing the spells given; other letters are 30 HP dummies (Defense
/// 12). <see cref="Mark"/> is a lab spell giving a unit conditions. In maps <c>,</c> is water, <c>&amp;</c> oil,
/// <c>=</c> ice, <c>+</c> Toxic Cloud. Initiative rolls come first, one per unit in argument order.
/// </summary>
public sealed class MatterTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly AbilityDefinition Transmute = TestContent.Spell(
        "transmute", SpellSchool.Matter, Delivery.Ranged, 1, 8, TargetRule.Cell, "1d1", new ManaCost(2),
        new TransmuteEffect()) with { Attack = AttackAttribute.None, Tokens = 2 };

    private static readonly AbilityDefinition Transpose = TestContent.Spell(
        "transpose", SpellSchool.Matter, Delivery.Ranged, 1, 6, TargetRule.Cell, "1d1",
        new ComponentCost(0, 1, 0, 2), new TransposeEffect()) with { Attack = AttackAttribute.None, Tokens = 2 };

    private static readonly AbilityDefinition Fixation = TestContent.WithTokens(3,
        TestContent.WithArea(new RadiusArea(2), TestContent.Spell(
            "fixation", SpellSchool.Matter, Delivery.Ranged, 2, 8, TargetRule.Cell, "1d1", new ManaCost(3),
            new FixationEffect()))) with { Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Diffusion = TestContent.WithIntellect(TestContent.WithTokens(3,
        TestContent.Spell(
            "diffusion", SpellSchool.Matter, Delivery.Ranged, 2, 8, TargetRule.AnyUnit, "1d1",
            new ComponentCost(0, 1, 0, 3), new DiffusionEffect())));

    private static readonly AbilityDefinition Fission = TestContent.WithIntellect(TestContent.WithTokens(3,
        TestContent.Spell(
            "fission", SpellSchool.Matter, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d1",
            new ComponentCost(1, 0, 0, 3), new ApplyConditionEffect("radiated"))));

    private static readonly AbilityDefinition Equivalence = TestContent.Spell(
        "equivalence", SpellSchool.Matter, Delivery.Melee, 0, 3, TargetRule.SelfOrAlly, "1d1",
        new ComponentCost(0, 1, 0, 2), new EquivalenceEffect())
        with { Cost = AbilityCost.Reaction, Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Solidify = TestContent.Spell(
        "solidify", SpellSchool.Matter, Delivery.Ranged, 1, 8, TargetRule.Cell, "1d1",
        new ComponentCost(0, 0, 2, 4), new SolidifyEffect("stone_wall", "Stone Wall"))
        with { Attack = AttackAttribute.None, Tokens = 3 };

    private static readonly AbilityDefinition Fusion = TestContent.WithIntellect(TestContent.WithTokens(3,
        TestContent.Spell(
            "fusion", SpellSchool.Matter, Delivery.Ranged, 3, 8, TargetRule.Enemy, "2d8",
            new ComponentCost(1, 0, 1, 5), new DamageEffect(DiceExpression.Parse("2d8")),
            new ApplyConditionEffect("overheated"), new FusionEffect(DiceExpression.Parse("2d6")))))
        with { DamageType = DamageType.Fire };

    private static readonly AbilityDefinition ChainReaction = EnemiesOnly(Chemical(TestContent.WithIntellect(
        TestContent.WithTokens(3, TestContent.WithArea(new RadiusArea(3), TestContent.Spell(
            "chain_reaction", SpellSchool.Matter, Delivery.Ranged, 3, 8, TargetRule.Cell, "2d6",
            new ComponentCost(1, 1, 0, 5), new DamageEffect(DiceExpression.Parse("2d6")),
            new ChainReactionEffect(DiceExpression.Parse("1d6"))))))));

    private static readonly AbilityDefinition AcidFlask = Chemical(TestContent.WithIntellect(TestContent.WithTokens(2,
        TestContent.Spell(
            "acid_flask", SpellSchool.Chemistry, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d6",
            new ComponentCost(1, 0, 0, 1), new DamageEffect(DiceExpression.Parse("1d6")),
            new ApplyConditionEffect("corroded")))));

    /// <summary>Lab spell: free, no roll, no token; spends 2 Precipitate and makes the caster Wet.</summary>
    private static readonly AbilityDefinition Drain = TestContent.Spell(
        "drain", SpellSchool.Chemistry, Delivery.Melee, 0, 0, TargetRule.Self, "1d1", new ComponentCost(0, 0, 2, 0),
        new ApplyConditionEffect("wet")) with { Attack = AttackAttribute.None, Tokens = 0 };

    /// <summary>Lab spell: free, no roll, no sight, any unit within 9 gains <paramref name="conditions"/>.</summary>
    private static AbilityDefinition Mark(params string[] conditions) => TestContent.Spell(
        "mark_" + string.Join("_", conditions), SpellSchool.Electric, Delivery.Ranged, 0, 9, TargetRule.AnyUnit, "1d1",
        new ManaCost(0), conditions.Select(c => (SpellEffect)new ApplyConditionEffect(c)).ToArray())
        with { Attack = AttackAttribute.None, RequiresLineOfSight = false, Tokens = 0 };

    private static AbilityDefinition Chemical(AbilityDefinition spell) => spell with { DamageType = DamageType.Chemical };

    private static AbilityDefinition EnemiesOnly(AbilityDefinition spell) =>
        spell with { Spell = spell.Spell! with { EnemiesOnly = true } };

    private static UnitDefinition Mage(params AbilityDefinition[] spells) => TestContent.Arcwright() with { Spells = spells };

    private static (char, UnitDefinition, Faction) Caster(params AbilityDefinition[] spells) => ('A', Mage(spells), P);

    private static (char, UnitDefinition, Faction) Foe(char marker) => (marker, TestContent.Dummy(hp: 30), E);

    private static (char, UnitDefinition, Faction) Friend(char marker) => (marker, TestContent.Dummy(hp: 30), P);

    private static bool Has(TestBattle battle, int x, int y, GroundState state) =>
        battle.State.Ground.Has(new GridPos(x, y), state);

    private static int Left(TestBattle battle, char marker, PoolKind component) => battle.UnitOf(marker).Pool(component).Value;

    private static UseAbilityCommand Cast(
        AbilityDefinition spell, GridPos target, string? option = null, params GridPos[] chosen) =>
        new(Id('A'), spell.Id, target, Chosen: chosen, Option: option);

    // ---- Transmute

    [Fact]
    public void Transmute_WaterToOil_ChangesTheConnectedWaterWithinThree_ButNotBeyond()
    {
        var battle = Started(["A.,,,,,.", "......z."], new FixedDiceRoller(20, 1), Caster(Transmute), Foe('z'));

        var result = battle.Engine.Execute(Cast(Transmute, new GridPos(2, 0), "water_oil"));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        foreach (var x in new[] { 2, 3, 4, 5 })
        {
            Assert.True(Has(battle, x, 0, GroundState.Oil), $"oil at {x}");
            Assert.False(Has(battle, x, 0, GroundState.Water), $"no water at {x}");
        }

        Assert.True(Has(battle, 6, 0, GroundState.Water)); // 4 away from the target
        Assert.Contains(result.Events, e => e is GroundChanged { Cause: GroundChangeCause.Transmuted, State: GroundState.Oil });
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void Transmute_OffersTheCellsConversions_AndNeedsAStateThere()
    {
        var battle = Started(["A.,,=.", "....z."], new FixedDiceRoller(20, 1), Caster(Transmute), Foe('z'));

        var options = battle.Engine.GetSpellOptions(Id('A'), Transmute.Id, new GridPos(2, 0));

        Assert.Equal(["water_oil", "water_ice"], options.Select(o => o.Id));
        Assert.Equal(ValidationReason.InvalidOption,
            battle.Engine.Validate(Cast(Transmute, new GridPos(2, 0), "oil_water")).Reason);
        Assert.Equal(ValidationReason.InvalidTarget, battle.Engine.Validate(Cast(Transmute, new GridPos(1, 0))).Reason);

        battle.Engine.Execute(Cast(Transmute, new GridPos(4, 0))); // ice: its only choice, ice → water
        Assert.True(Has(battle, 4, 0, GroundState.Water));
        Assert.False(Has(battle, 4, 0, GroundState.Ice));
    }

    [Fact]
    public void Transmute_ToxicCloudToSteam_ChangesTheWholeConnectedCloud()
    {
        var battle = Started(["A.++++++", "......z."], new FixedDiceRoller(20, 1), Caster(Transmute), Foe('z'));

        var result = battle.Engine.Execute(Cast(Transmute, new GridPos(2, 0), "toxic_steam"));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Empty(battle.State.AreaEffects.CellsWith(AreaEffect.ToxicCloud));
        Assert.Equal(6, battle.State.AreaEffects.CellsWith(AreaEffect.Steam).Count);
    }

    // ---- Transpose

    [Fact]
    public void Transpose_MovesAsManyFieldCellsAsPicked_NearestTheTargetFirst()
    {
        var battle = Started(["A.&&&...", "......z."], new FixedDiceRoller(20, 1), Caster(Transpose), Foe('z'));
        var target = new GridPos(2, 0);

        Assert.Equal(ValidationReason.NothingChosen, battle.Engine.Validate(Cast(Transpose, target)).Reason);
        Assert.Equal(ValidationReason.NotConnected,
            battle.Engine.Validate(Cast(Transpose, target, null, new GridPos(1, 1), new GridPos(4, 1))).Reason);
        Assert.Equal(ValidationReason.InvalidChosenCell,
            battle.Engine.Validate(Cast(Transpose, target, null, new GridPos(4, 0))).Reason); // already oiled

        var result = battle.Engine.Execute(Cast(Transpose, target, null, new GridPos(2, 1), new GridPos(3, 1)));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.True(Has(battle, 2, 1, GroundState.Oil) && Has(battle, 3, 1, GroundState.Oil));
        Assert.False(Has(battle, 2, 0, GroundState.Oil) || Has(battle, 3, 0, GroundState.Oil));
        Assert.True(Has(battle, 4, 0, GroundState.Oil)); // the field's farthest cell stays
        Assert.Equal(2, Left(battle, 'A', PoolKind.Solvent));
    }

    // ---- Fixation

    [Fact]
    public void Fixation_ClearsTheAreasOilCloudAndAlliesStates_NoRoll_EnemiesKeepTheirs_AndGainsComponents()
    {
        var corrode = Mark("corroded");
        var poison = Mark("poisoned");
        // the area around (3,2): oil at (1..3,1), a Toxic Cloud at (5,2), c (enemy) and b (ally) marked
        var battle = Started(["A.....", ".&&&c.", "...b.+", "......"], new FixedDiceRoller(20, 1, 1),
            Caster(corrode, poison, Drain, Fixation), Foe('c'), Friend('b'));
        battle.Use('A', corrode, 'c');
        battle.Use('A', corrode, 'b');
        battle.Use('A', poison, 'b');
        battle.Use('A', Drain, 'A'); // Precipitate 3 → 1: the only component not full, so no die picks it

        var result = battle.Engine.Execute(Cast(Fixation, new GridPos(3, 2)));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.True(battle.UnitOf('c').HasCondition("corroded")); // enemies keep theirs
        Assert.Equal(30, battle.UnitOf('c').Hp);
        Assert.False(battle.UnitOf('b').HasCondition("corroded") || battle.UnitOf('b').HasCondition("poisoned"));
        Assert.Empty(battle.State.Ground.CellsWith(GroundState.Oil));
        Assert.Empty(battle.State.AreaEffects.CellsWith(AreaEffect.ToxicCloud));
        Assert.Equal(3, Left(battle, 'A', PoolKind.Precipitate)); // 2 conditions + 4 cells (1): 3, as far as it fills
    }

    [Fact]
    public void Fixation_WithOnlyAnEnemysState_IsRefused()
    {
        var corrode = Mark("corroded");
        var battle = Started(["A.....", "...c..", "......"], new FixedDiceRoller(20, 1),
            Caster(corrode, Fixation), Foe('c'));
        Assert.Equal(ValidationReason.NoEffect, battle.Engine.Validate(Cast(Fixation, new GridPos(3, 1))).Reason);
        battle.Use('A', corrode, 'c');

        Assert.Equal(ValidationReason.NoEffect, battle.Engine.Validate(Cast(Fixation, new GridPos(3, 1))).Reason);
    }

    // ---- Diffusion

    [Fact]
    public void Diffusion_SpreadsTheTargetsChemicalConditionsToEnemiesWithinTwoOnAHit_AndTheTargetKeepsThem()
    {
        var mark = Mark("corroded", "poisoned");
        var battle = Started(["A.....", "..cd..", "...be."], new FixedDiceRoller(20, 1, 1, 1, 1, 15),
            Caster(mark, Diffusion), Foe('c'), Foe('d'), Friend('b'), Foe('e'));
        battle.Use('A', mark, 'c');
        var turns = battle.UnitOf('c').Conditions.Single(c => c.Definition.Id == "corroded").TurnsLeft;

        var result = battle.Use('A', Diffusion, 'c');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.True(battle.UnitOf('c').HasCondition("corroded"));
        Assert.True(battle.UnitOf('d').HasCondition("poisoned"));
        Assert.Equal(turns, battle.UnitOf('d').Conditions.Single(c => c.Definition.Id == "corroded").TurnsLeft);
        Assert.True(battle.UnitOf('e').HasCondition("corroded")); // 2 cells away
        Assert.False(battle.UnitOf('b').HasCondition("corroded")); // allies are spared
    }

    [Fact]
    public void Diffusion_NeedsAChemicalConditionOnTheTarget()
    {
        var battle = Started(["A.....", "..cd..", "......"], new FixedDiceRoller(20, 1, 1),
            Caster(Diffusion), Foe('c'), Foe('d'));

        Assert.Equal(ValidationReason.TargetLacksCondition, battle.Engine.Validate(Cast(Diffusion, new GridPos(2, 1))).Reason);
    }

    // ---- Fission and Radiated

    [Fact]
    public void Fission_MakesTheTargetEnemyRadiated_NotTheUnitsBesideIt()
    {
        var battle = Started(["A.....", "...cb.", "......"], new FixedDiceRoller(20, 1, 1, 15),
            Caster(Fission), Foe('c'), Friend('b'));

        var result = battle.Use('A', Fission, 'c');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.True(battle.UnitOf('c').HasCondition("radiated"));
        Assert.False(battle.UnitOf('b').HasCondition("radiated"));
        Assert.Equal(2, Left(battle, 'A', PoolKind.Catalyst));
    }

    [Fact]
    public void Radiated_GoesOffAtTheEndOfItsBearersNextTurn_3d6PlusTheCastersMight_And1d6Around()
    {
        var radiated = Mark("radiated");
        var battle = Started(["A.....", "...cd.", "......"], new FixedDiceRoller(20, 10, 1, 2, 3, 4, 5),
            Caster(radiated), Foe('c'), Foe('d'));
        battle.Use('A', radiated, 'c');
        battle.EndTurn('A');
        Assert.Equal(30, battle.UnitOf('c').Hp);

        var result = battle.EndTurn('c');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.False(battle.UnitOf('c').HasCondition("radiated"));
        Assert.Equal(19, battle.UnitOf('c').Hp); // 2 + 3 + 4 + the caster's Might 2
        Assert.Equal(25, battle.UnitOf('d').Hp); // 5, no Might
        Assert.Equal(20, battle.UnitOf('A').Hp); // not within 1
    }

    // ---- Equivalence

    [Fact]
    public void Equivalence_SendsTheConditionAndHalfTheDamageBackToTheAttacker()
    {
        var battle = Started(["Ab....z"], new FixedDiceRoller(1, 1, 20, 15, 4),
            Caster(Equivalence), Friend('b'), ('z', Mage(AcidFlask), E));

        var result = battle.Use('z', AcidFlask, 'b');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Contains(result.Events, e => e is ReactionUsed { Ability.Value: "equivalence" });
        Assert.Equal(27, battle.UnitOf('b').Hp); // 4 + Might 2 = 6: 3 to b
        Assert.False(battle.UnitOf('b').HasCondition("corroded"));
        Assert.Equal(17, battle.UnitOf('z').Hp); // 3 back to the attacker
        Assert.True(battle.UnitOf('z').HasCondition("corroded"));
        Assert.Equal(8, battle.UnitOf('A').Mana.Value);
        Assert.Equal(2, Left(battle, 'A', PoolKind.Solvent));
    }

    // ---- Solidify

    [Fact]
    public void Solidify_TurnsConnectedCellsIntoWallSectionsOfThreeCells()
    {
        var battle = Started(["A.,,,,&..", "........z"], new FixedDiceRoller(20, 1), Caster(Solidify), Foe('z'));
        var target = new GridPos(2, 0);
        Assert.Equal(ValidationReason.InvalidTarget, battle.Engine.Validate(Cast(Solidify, new GridPos(1, 0))).Reason);
        Assert.Equal(ValidationReason.NotConnected,
            battle.Engine.Validate(Cast(Solidify, target, null, new GridPos(4, 0))).Reason);

        var result = battle.Engine.Execute(Cast(Solidify, target, null,
            new GridPos(3, 0), new GridPos(4, 0), new GridPos(5, 0), new GridPos(6, 0)));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        var first = battle.State.UnitAt(target)!;
        var second = battle.State.UnitAt(new GridPos(6, 0))!;
        Assert.True(first.IsObject && second.IsObject);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(30, first.Hp);
        Assert.Equal(20, second.Hp); // 2 cells: its share
        Assert.Same(first, battle.State.UnitAt(new GridPos(4, 0)));
        Assert.False(Has(battle, 2, 0, GroundState.Water) || Has(battle, 6, 0, GroundState.Oil));
        Assert.Equal(1, Left(battle, 'A', PoolKind.Precipitate));
    }

    // ---- Fusion

    [Fact]
    public void Fusion_BurnsTheWetTarget_OverheatsIt_UsesUpItsWater_AndFlashesLuminousAround_WithTheTargetsD20()
    {
        var wet = Mark("wet");
        var battle = Started(["A.....", "....cd", "...b.."], new FixedDiceRoller(20, 1, 1, 1, 15, 3, 4, 1, 2),
            Caster(wet, Fusion), Foe('c'), Foe('d'), Friend('b'));
        Assert.Equal(ValidationReason.TargetLacksCondition, battle.Engine.Validate(Cast(Fusion, new GridPos(4, 1))).Reason);
        battle.Use('A', wet, 'c');
        var reach = battle.Engine.GetReachCells(Id('A'), Fusion.Id, new GridPos(4, 1));
        Assert.Contains(new GridPos(2, 2), reach); // the flash's radius 2 is shown
        Assert.DoesNotContain(new GridPos(4, 1), reach);
        Assert.DoesNotContain(new GridPos(1, 1), reach);

        var result = battle.Use('A', Fusion, 'c');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(21, battle.UnitOf('c').Hp); // 3 + 4 + Might 2 Fire
        Assert.True(battle.UnitOf('c').HasCondition("overheated"));
        Assert.False(battle.UnitOf('c').HasCondition("wet"));
        Assert.Equal(27, battle.UnitOf('d').Hp); // 1 + 2 Luminous, no Might
        Assert.Equal(27, battle.UnitOf('b').Hp); // allies too: the same d20 and the same 2d6
        Assert.Equal(20, battle.UnitOf('A').Hp); // beyond 2
    }

    // ---- Chain Reaction

    [Fact]
    public void ChainReaction_Adds1d6PerChemicalStateUpTo2d6_ThenConsumesEveryChemicalStateInTheArea()
    {
        var mark = Mark("poisoned", "corroded");
        var poison = Mark("poisoned");
        var battle = Started(["A........", "....cb...", "....&...."], new FixedDiceRoller(20, 1, 1, 15, 1, 1, 1, 1),
            Caster(mark, poison, ChainReaction), Foe('c'), Friend('b'));
        battle.Use('A', mark, 'c');
        battle.Use('A', poison, 'b');

        var result = battle.Use('A', ChainReaction, new GridPos(4, 1));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal(24, battle.UnitOf('c').Hp); // 2d6 + 2d6 (Poisoned, Corroded) = 4 + Might 2
        Assert.Empty(battle.UnitOf('c').Conditions);
        Assert.False(battle.UnitOf('b').HasCondition("poisoned"));
        Assert.Equal(30, battle.UnitOf('b').Hp);
        Assert.False(Has(battle, 4, 2, GroundState.Oil));
    }
}
