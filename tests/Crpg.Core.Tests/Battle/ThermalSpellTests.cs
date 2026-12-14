using Crpg.Core.Abilities;
using Crpg.Core.AI;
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
/// Heat and temperature (Rulebook §9.5, §9.6) and the Thermal spells (Rulebook §12). 'A' is a Thermal caster: the test
/// mage (Might 2, Finesse 0, Intellect 0, 10 mana, Heat 0–7, Defense 12, 20 HP) with free lab spells that need no token:
/// Stoke (gain Heat), Scald and Frost (a heating or chilling effect on an enemy, no roll). 'c' and 'd' are 30 HP dummies
/// (Defense 12, Strike 1d6+2, Bow 2–6).
/// </summary>
public sealed class ThermalSpellTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    /// <summary>Lab spell: free, no token, no roll; the enemy becomes Wet.</summary>
    private static readonly AbilityDefinition Douse = TestContent.Spell(
        "douse", SpellSchool.Atmosphere, Delivery.Melee, 1, 6, TargetRule.Enemy, "1d1",
        new ManaCost(0), new ApplyConditionEffect("wet")) with { Tokens = 0, Attack = AttackAttribute.None };

    /// <summary>Lab spell: free, no token, no roll; the enemy becomes Poisoned (a chemical state, Rulebook §9.9).</summary>
    private static readonly AbilityDefinition Poison = TestContent.Spell(
        "poison", SpellSchool.Electric, Delivery.Melee, 1, 6, TargetRule.Enemy, "1d1",
        new ManaCost(0), new ApplyConditionEffect("poisoned")) with { Tokens = 0, Attack = AttackAttribute.None };

    private static readonly AbilityDefinition Scald = TestContent.Scald with { Tokens = 0 };
    private static readonly AbilityDefinition Frost = TestContent.Frost with { Tokens = 0 };

    /// <summary>'A' (knowing <paramref name="spells"/> and the lab spells) against the dummy 'c'; A acts first.</summary>
    private static TestBattle Duel(string map, IDiceRoller dice, params AbilityDefinition[] spells) =>
        Started([map], dice,
            ('A', TestContent.Thermalist([Scald, Frost, Douse, Poison, TestContent.Stoke(1), TestContent.Stoke(2),
                TestContent.Stoke(3), TestContent.Stoke(4), TestContent.Stoke(5), TestContent.Stoke(6), .. spells]), P),
            ('c', TestContent.Dummy(hp: 30), E));

    private static Unit C(TestBattle battle) => battle.UnitOf('c');

    private static int Heat(TestBattle battle) => battle.UnitOf('A').Heat.Value;

    // ---- Heating and chilling (Rulebook §9.6)

    [Fact]
    public void Heating_Scorches_AndTheNextOneOverloads_IntoOverheated_For1d4FireWithoutMight()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 3));

        battle.Use('A', Scald, 'c');
        Assert.True(C(battle).HasCondition("scorched"));
        var result = battle.Use('A', Scald, 'c');

        Assert.Contains(new ConditionRemoved(Id('c'), "scorched", "Scorched"), result.Events);
        Assert.True(C(battle).HasCondition("overheated"));
        Assert.False(C(battle).HasCondition("scorched"));
        Assert.Equal(30 - 3, C(battle).Hp);
    }

    [Fact]
    public void Chilling_Chills_AndTheNextOneOverloads_IntoFrostbite_For1d4Ice()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 2));

        battle.Use('A', Frost, 'c');
        Assert.True(C(battle).HasCondition("chilled"));
        battle.Use('A', Frost, 'c');

        Assert.True(C(battle).HasCondition("frostbite"));
        Assert.False(C(battle).HasCondition("chilled"));
        Assert.Equal(30 - 2, C(battle).Hp);
    }

    [Fact]
    public void Heating_AChilledUnit_OrChilling_AScorchedOne_IsAThermalShock_1d4_AndBothEnd()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 3, 2)); // the shocks: 3 Fire, then 2 Ice

        battle.Use('A', Frost, 'c');
        battle.Use('A', Scald, 'c');
        Assert.Empty(C(battle).Conditions);
        battle.Use('A', Scald, 'c');
        battle.Use('A', Frost, 'c');

        Assert.Empty(C(battle).Conditions);
        Assert.Equal(30 - 3 - 2, C(battle).Hp);
    }

    [Fact]
    public void Overheated_IsNotEndedByAChillingEffect()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 1));
        battle.Use('A', Scald, 'c');
        battle.Use('A', Scald, 'c');

        battle.Use('A', Frost, 'c');

        Assert.True(C(battle).HasCondition("overheated"));
        Assert.True(C(battle).HasCondition("chilled"));
    }

    [Fact]
    public void Overheated_CantBeScorched()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 1));
        battle.Use('A', Scald, 'c');
        battle.Use('A', Scald, 'c'); // overheated

        var result = battle.Use('A', Scald, 'c');

        Assert.DoesNotContain(result.Events, e => e is ConditionApplied);
        Assert.False(C(battle).HasCondition("scorched"));
        Assert.True(C(battle).HasCondition("overheated"));
    }

    [Fact]
    public void Frostbite_CantBeChilled_ButCanBeScorched()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 1));
        battle.Use('A', Frost, 'c');
        battle.Use('A', Frost, 'c'); // frostbite

        var result = battle.Use('A', Frost, 'c');

        Assert.DoesNotContain(result.Events, e => e is ConditionApplied);
        Assert.False(C(battle).HasCondition("chilled"));
        battle.Use('A', Scald, 'c');
        Assert.True(C(battle).HasCondition("scorched") && C(battle).HasCondition("frostbite"));
    }

    [Fact]
    public void ASpell_IsCastAtMostOncePerTurn()
    {
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 1), new RulesConfig(), // 1: Frost's thermal shock
            ('A', TestContent.Thermalist([Scald, Frost]), P), ('c', TestContent.Dummy(hp: 30), E));
        Assert.True(battle.Use('A', Scald, 'c').IsAccepted);

        Assert.Equal(ValidationReason.SpellAlreadyCast, battle.Use('A', Scald, 'c').Reason);
        Assert.True(battle.Use('A', Frost, 'c').IsAccepted); // another spell is fine
        battle.EndTurn('A');
        battle.EndTurn('c');
        Assert.True(battle.Use('A', Scald, 'c').IsAccepted); // a new turn
    }

    [Fact]
    public void Chilling_AWetUnit_AppliesTwice_StraightToFrostbite()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 4));
        battle.Use('A', Douse, 'c');

        battle.Use('A', Frost, 'c');

        Assert.True(C(battle).HasCondition("frostbite"));
        Assert.Equal(30 - 4, C(battle).Hp);
    }

    [Fact]
    public void Heating_RemovesWet()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1));
        battle.Use('A', Douse, 'c');

        battle.Use('A', Scald, 'c');

        Assert.False(C(battle).HasCondition("wet"));
        Assert.True(C(battle).HasCondition("scorched"));
    }

    [Fact]
    public void Heating_AUnitInAChemicalState_DealsNoExtraChemical()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1));
        battle.Use('A', Poison, 'c');

        var result = battle.Use('A', Scald, 'c');

        Assert.DoesNotContain(result.Events, e => e is DamageDealt { Type: DamageType.Chemical });
        Assert.Equal(30, C(battle).Hp);
    }

    // ---- The Heat pool (Rulebook §9.5)

    [Fact]
    public void HeatPool_OnlyWithAThermalSpell_From0To7PlusResilience()
    {
        var battle = Started(["A.B.c"], new FixedDiceRoller(20, 10, 1),
            ('A', TestContent.Thermalist(TestContent.Stoke(1)), P),
            ('B', TestContent.Arcwright(attributes: new Attributes(2, 0, 0, 2)) with { Spells = [TestContent.FrostTip] }, P),
            ('c', TestContent.Dummy(), E));

        Assert.Equal((true, 0, 7), (battle.UnitOf('A').HasPool(PoolKind.Heat), Heat(battle), battle.UnitOf('A').Heat.Max));
        Assert.Equal(9, battle.UnitOf('B').Heat.Max);
        Assert.False(C(battle).HasPool(PoolKind.Heat));
    }

    [Fact]
    public void HeatGains_StopAtTheMaximum()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1));

        battle.Use('A', TestContent.Stoke(5), 'A');
        battle.Use('A', TestContent.Stoke(5), 'A');

        Assert.Equal(7, Heat(battle));
    }

    [Fact]
    public void Heat_StaysFromTurnToTurn()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1));
        battle.Use('A', TestContent.Stoke(3), 'A');

        battle.EndTurn('A');
        battle.EndTurn('c');

        Assert.Equal(3, Heat(battle)); // lost only when the combat ends (ExplorationTests) or the hero goes Downed
    }

    // ---- Fire Bolt and Ice Grasp

    [Fact]
    public void FireBolt_WithoutHeat_IsRefused_AndPaysNothing()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1), TestContent.FireBolt);

        Assert.Equal(ValidationReason.NotEnoughResources, battle.Use('A', TestContent.FireBolt, 'c').Reason);
        Assert.Equal(10, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void FireBolt_PaysHeatAndMana_DealsFire_AndScorches()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 15, 5), TestContent.FireBolt);
        battle.Use('A', TestContent.Stoke(3), 'A');

        battle.Use('A', TestContent.FireBolt, 'c');

        Assert.Equal(30 - 7, C(battle).Hp); // 1d8 = 5 + Might 2
        Assert.True(C(battle).HasCondition("scorched"));
        Assert.Equal((2, 9), (Heat(battle), battle.UnitOf('A').Mana.Value));
    }

    [Fact]
    public void FireBolt_Graze_HalfDamage_AndNoCondition()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 10, 5), TestContent.FireBolt);
        battle.Use('A', TestContent.Stoke(1), 'A');

        battle.Use('A', TestContent.FireBolt, 'c'); // 10 vs 12: a Graze

        Assert.Equal(30 - 4, C(battle).Hp); // (5 + 2) / 2, rounded up
        Assert.Empty(C(battle).Conditions);
    }

    [Theory]
    [InlineData(15, 3, true)] // a Hit: chilled, 3 Heat
    [InlineData(10, 3, false)] // a Graze: no condition, the full 3 Heat
    [InlineData(2, 3, false)] // a Miss: no condition, the full 3 Heat (Rulebook §9.5)
    public void IceGrasp_ChillsOnAHit_AndAlwaysGainsTheFullHeat(int d20, int heat, bool chilled)
    {
        var battle = Duel("Ac", new FixedDiceRoller(20, 1, d20, 4), TestContent.IceGrasp);

        battle.Use('A', TestContent.IceGrasp, 'c');

        Assert.Equal(heat, Heat(battle));
        Assert.Equal(chilled, C(battle).HasCondition("chilled"));
        Assert.Equal(9, battle.UnitOf('A').Mana.Value);
    }

    [Fact]
    public void AnObject_GivesNoHeat()
    {
        var wall = TestContent.WithTokens(0, TestContent.LabWall(30, cells: 1));
        var battle = Started(["A&...", ".....", "....c"], new FixedDiceRoller(20, 1, 4),
            ('A', TestContent.Thermalist(wall, TestContent.IceGrasp), P), ('c', TestContent.Dummy(), E));
        battle.Use('A', wall, new GridPos(1, 0));

        battle.Use('A', TestContent.IceGrasp, new GridPos(1, 0));

        Assert.Equal(0, Heat(battle));
        Assert.Equal(30 - 6, battle.State.UnitAt(new GridPos(1, 0))!.Hp);
    }

    // ---- Frost Tip

    /// <summary>
    /// The Emberwarden 'S' (Finesse 4, knows Frost Tip) casts it on itself, then (when <paramref name="shoot"/>) shoots the
    /// dummy 'c' (Defense 12) with its bow.
    /// </summary>
    private static (TestBattle Battle, CommandResult Tip, CommandResult? Shot) TipAndShoot(bool shoot, params int[] rolls)
    {
        var battle = Started(["S...c"], new FixedDiceRoller([20, 1, .. rolls]),
            ('S', TestContent.Emberwarden with { Spells = [TestContent.FrostTip] }, P), ('c', TestContent.Dummy(hp: 30), E));
        var tip = battle.Use('S', TestContent.FrostTip, 'S');
        return (battle, tip, shoot ? battle.Use('S', TestContent.RecurveBow.Abilities[0], 'c') : null);
    }

    [Fact]
    public void FrostTip_IsAOneTokenSelfSpell_WithoutARoll()
    {
        var (battle, tip, _) = TipAndShoot(shoot: false);

        Assert.True(tip.IsAccepted, tip.Reason.ToString());
        Assert.DoesNotContain(tip.Events, e => e is AttackRolled);
        Assert.True(battle.UnitOf('S').HasCondition("frost_tip"));
        Assert.Equal(2, battle.UnitOf('S').Resources.Tokens);
    }

    [Theory]
    [InlineData(15, true)] // 19 vs 12: a Hit, chilled
    [InlineData(5, false)] // 9 vs 12: a Graze, no condition
    [InlineData(2, false)] // 6: a Miss, nothing
    public void FrostTip_GainsTwoHeatOnCast_TheNextShotChillsOnAHit_ThenEnds_WhateverTheRoll(int natural, bool chilled)
    {
        var (battle, tip, shot) = TipAndShoot(true, natural, 3);

        Assert.Contains(tip.Events, e => e is ResourceChanged { Pool: PoolKind.Heat, Delta: 2 });
        Assert.True(shot!.IsAccepted);
        Assert.Equal(chilled, C(battle).HasCondition("chilled"));
        Assert.Equal(2, battle.UnitOf('S').Heat.Value); // the shot gives no Heat
        Assert.False(battle.UnitOf('S').HasCondition("frost_tip"));
        Assert.Contains(shot.Events, e => e is ConditionRemoved { ConditionId: "frost_tip" });
    }

    [Fact]
    public void FrostTip_Unused_EndsWithTheCastersTurn()
    {
        var (battle, _, _) = TipAndShoot(shoot: false);

        battle.EndTurn('S');

        Assert.False(battle.UnitOf('S').HasCondition("frost_tip"));
    }

    // ---- Kindle and Siphon Heat

    [Fact]
    public void Kindle_AtAnEmptyCell_NeedsNoRoll_AndHeatsIt()
    {
        var battle = Duel("A.&..c", new FixedDiceRoller(20, 1), TestContent.Kindle);
        battle.Use('A', TestContent.Stoke(1), 'A');

        var result = battle.Use('A', TestContent.Kindle, new GridPos(2, 0));

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.True(battle.State.Ground.Has(new GridPos(2, 0), GroundState.Burning));
        Assert.Equal((0, 9), (Heat(battle), battle.UnitOf('A').Mana.Value));
    }

    [Fact]
    public void Kindle_AtAnEnemy_Rolls_AndScorches_WithoutDamage()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 15), TestContent.Kindle);
        battle.Use('A', TestContent.Stoke(1), 'A');

        var result = battle.Use('A', TestContent.Kindle, 'c');

        Assert.Single(result.Events.OfType<AttackRolled>());
        Assert.True(C(battle).HasCondition("scorched"));
        Assert.Equal(30, C(battle).Hp);
    }

    [Fact]
    public void SiphonHeat_EndsScorched_ForTwoHeat()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1), TestContent.SiphonHeat);
        battle.Use('A', Scald, 'c');

        var result = battle.Use('A', TestContent.SiphonHeat, 'c');

        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.False(C(battle).HasCondition("scorched"));
        Assert.Equal(2, Heat(battle));
    }

    [Fact]
    public void SiphonHeat_EndsOverheated_ForThreeHeat()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 1), TestContent.SiphonHeat);
        battle.Use('A', Scald, 'c');
        battle.Use('A', Scald, 'c');

        battle.Use('A', TestContent.SiphonHeat, 'c');

        Assert.False(C(battle).HasCondition("overheated"));
        Assert.Equal(3, Heat(battle));
    }

    [Fact]
    public void SiphonHeat_PutsOutABurningCell_ForTwoHeat()
    {
        var battle = Duel("A.*.c", new FixedDiceRoller(20, 1), TestContent.SiphonHeat);

        battle.Use('A', TestContent.SiphonHeat, new GridPos(2, 0));

        Assert.False(battle.State.Ground.Has(new GridPos(2, 0), GroundState.Burning));
        Assert.Equal(2, Heat(battle));
    }

    [Fact]
    public void SiphonHeat_WithNothingToDraw_IsRefused()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1), TestContent.SiphonHeat);

        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.SiphonHeat, 'c').Reason);
        Assert.Equal(ValidationReason.InvalidTarget, battle.Use('A', TestContent.SiphonHeat, new GridPos(2, 0)).Reason);
    }

    // ---- Detonate and Shatter

    [Fact]
    public void Detonate_NeedsAnOverheatedTarget_Deals3d6PlusMightFire_AndEndsIt()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 2, 15, 3, 3, 3), TestContent.Detonate);
        battle.Use('A', TestContent.Stoke(2), 'A');

        Assert.Equal(ValidationReason.TargetLacksCondition, battle.Use('A', TestContent.Detonate, 'c').Reason);
        battle.Use('A', Scald, 'c');
        battle.Use('A', Scald, 'c'); // overload: Overheated, 1d4 = 2
        var result = battle.Use('A', TestContent.Detonate, 'c');

        Assert.Equal(9 + 2, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.Contains(new ConditionRemoved(Id('c'), "overheated", "Overheated"), result.Events);
        Assert.Equal((0, 8), (Heat(battle), battle.UnitOf('A').Mana.Value));
    }

    [Fact]
    public void Shatter_NeedsAFrostbittenTarget_Deals3d6PlusMightIce_EndsIt_AndGainsTwoHeat()
    {
        var battle = Duel("Ac", new FixedDiceRoller(20, 1, 2, 15, 3, 3, 3), TestContent.Shatter);

        Assert.Equal(ValidationReason.TargetLacksCondition, battle.Use('A', TestContent.Shatter, 'c').Reason);
        battle.Use('A', Frost, 'c');
        battle.Use('A', Frost, 'c'); // overload: Frostbite, 1d4 = 2
        var result = battle.Use('A', TestContent.Shatter, 'c');

        Assert.Equal(9 + 2, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.Contains(new ConditionRemoved(Id('c'), "frostbite", "Frostbite"), result.Events);
        Assert.Equal(2, Heat(battle));
    }

    [Fact]
    public void Detonate_AndShatter_EndTheirConditionOnAGrazeToo()
    {
        var hot = Duel("A...c", new FixedDiceRoller(20, 1, 2, 10, 3, 3, 3), TestContent.Detonate);
        hot.Use('A', TestContent.Stoke(2), 'A');
        hot.Use('A', Scald, 'c');
        hot.Use('A', Scald, 'c'); // overload: Overheated, 1d4 = 2
        var detonated = hot.Use('A', TestContent.Detonate, 'c'); // 10 vs 12: a Graze, half of 11 rounded up

        Assert.Equal(6, detonated.Events.OfType<DamageDealt>().Single().Amount);
        Assert.False(C(hot).HasCondition("overheated"));

        var cold = Duel("Ac", new FixedDiceRoller(20, 1, 2, 10, 3, 3, 3), TestContent.Shatter);
        cold.Use('A', Frost, 'c');
        cold.Use('A', Frost, 'c'); // overload: Frostbite, 1d4 = 2
        var shattered = cold.Use('A', TestContent.Shatter, 'c');

        Assert.Equal(6, shattered.Events.OfType<DamageDealt>().Single().Amount);
        Assert.False(C(cold).HasCondition("frostbite"));
        Assert.Equal(2, Heat(cold)); // the full Heat on a Graze
    }

    // ---- Cryo Snap

    [Fact]
    public void CryoSnap_AfterTheMeleeAttackResolves_ChillsTheAttacker_AndGainsTwoHeat()
    {
        var battle = Started(["cA"], new FixedDiceRoller(20, 1, 15, 5), // a Hit, 5 + 2 = 7
            ('c', TestContent.Dummy(), E), ('A', TestContent.Thermalist(TestContent.CryoSnap), P));

        var result = battle.Use('c', TestContent.Strike, 'A');

        var events = result.Events.ToList();
        var used = events.OfType<ReactionUsed>().Single();
        Assert.Equal(ReactionTrigger.MeleeHit, used.Trigger);
        Assert.True(events.IndexOf(used) > events.FindIndex(e => e is DamageDealt));
        Assert.Equal(20 - 7, battle.UnitOf('A').Hp);
        Assert.True(battle.UnitOf('c').HasCondition("chilled"));
        Assert.Equal((2, 9), (Heat(battle), battle.UnitOf('A').Mana.Value));
    }

    [Fact]
    public void CryoSnap_IsNotOffered_AgainstARangedAttack()
    {
        var battle = Started(["c..A"], new FixedDiceRoller(20, 1, 15, 5),
            ('c', TestContent.Dummy(), E), ('A', TestContent.Thermalist(TestContent.CryoSnap), P));

        var result = battle.Use('c', TestContent.Bow, 'A');

        Assert.DoesNotContain(result.Events, e => e is ReactionUsed);
    }

    // ---- Searing Weapon

    [Fact]
    public void SearingWeapon_WeaponHits_DealPlus1d4Fire_AndHeat_UntilTheTurnEnds()
    {
        var slash = TestContent.Longsword.Abilities[0];
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 4, 3),
            ('A', TestContent.Kineticist(TestContent.Stoke(2), TestContent.SearingWeapon), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.Stoke(2), 'A');
        Assert.True(battle.Use('A', TestContent.SearingWeapon, 'A').IsAccepted);

        battle.Use('A', slash, 'c');

        Assert.Equal(30 - 6 - 3, C(battle).Hp); // 1d8 = 4 + Might 2, then 1d4 = 3 Fire without Might
        Assert.True(C(battle).HasCondition("scorched"));
        battle.EndTurn('A');
        Assert.False(battle.UnitOf('A').HasCondition("searing_weapon"));
    }

    // ---- Area spells

    [Fact]
    public void Flashpoint_IgnitesTheOilInItsArea_EvenWhenEveryRollMisses()
    {
        var battle = Duel("A....&c&.", new FixedDiceRoller(20, 1, 1), TestContent.Flashpoint);
        battle.Use('A', TestContent.Stoke(5), 'A');

        var result = battle.Use('A', TestContent.Flashpoint, 'c'); // natural 1: c is missed

        Assert.False(result.Events.OfType<AttackRolled>().Single().Hit);
        Assert.Equal([new GridPos(5, 0), new GridPos(7, 0)], battle.State.Ground.CellsWith(GroundState.Burning));
        Assert.Equal((0, 7), (Heat(battle), battle.UnitOf('A').Mana.Value)); // 5 Heat and 3 mana paid anyway
    }

    [Fact]
    public void Flashpoint_ScorchesTheUnitsItHits_ButBoilsNoWaterUnderThem()
    {
        var battle = Started(["A.....c.", "......,."], new FixedDiceRoller(20, 1, 15, 3, 3, 3),
            ('A', TestContent.Thermalist(TestContent.Stoke(5), TestContent.Flashpoint), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.Stoke(5), 'A');
        battle.EndTurn('A');
        battle.Move('c', new GridPos(6, 1)); // onto the water
        battle.EndTurn('c');

        battle.Use('A', TestContent.Flashpoint, 'c');

        Assert.True(C(battle).HasCondition("scorched"));
        Assert.True(battle.State.IsWet(new GridPos(6, 1)));
        Assert.Empty(battle.State.Steam);
    }

    [Fact]
    public void EndothermicCone_Graze_HalfDamage_NoChill_ButTheFullHeat()
    {
        var battle = Duel("A.c..", new FixedDiceRoller(20, 1, 10, 3), TestContent.EndothermicCone);

        battle.Use('A', TestContent.EndothermicCone, new GridPos(2, 0)); // 10 vs 12: a Graze; 1d6 3 + 2 = 5 → 3

        Assert.Equal(30 - 3, C(battle).Hp);
        Assert.Empty(C(battle).Conditions);
        Assert.Equal(2 + 1, Heat(battle)); // 2 for the cast, 1 for the unit Grazed
    }

    [Fact]
    public void AnAreasHeatGain_StopsAtItsMaximum()
    {
        // 2 Heat per unit hit, at most 3 in all: three dummies give 3, not 6
        var burst = TestContent.WithTokens(0, TestContent.WithArea(new RadiusArea(1), TestContent.Spell(
            "lab_burst", SpellSchool.Thermal, Delivery.Ranged, 1, 9, TargetRule.Cell, "1d1",
            new ManaCost(0), new GainHeatEffect(2, 3)))) with { Attack = AttackAttribute.None };
        var battle = Started(["A..cde"], new FixedDiceRoller(20, 1, 1, 1),
            ('A', TestContent.Thermalist(burst), P), ('c', TestContent.Dummy(), E), ('d', TestContent.Dummy(), E),
            ('e', TestContent.Dummy(), E));

        battle.Use('A', burst, new GridPos(4, 0));

        Assert.Equal(3, Heat(battle));
    }

    [Fact]
    public void FlameLine_SetsFourCellsOnFire_AndBurnsTheUnitsOnThemAtOnce_WithoutARoll()
    {
        var battle = Duel("A..c...", new FixedDiceRoller(20, 1, 2), TestContent.FlameLine);
        battle.Use('A', TestContent.Stoke(3), 'A');

        var result = battle.Use('A', TestContent.FlameLine, new GridPos(1, 0));

        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal([new GridPos(1, 0), new GridPos(2, 0), new GridPos(3, 0), new GridPos(4, 0)],
            battle.State.Ground.CellsWith(GroundState.Burning));
        Assert.Equal(30 - 2, C(battle).Hp); // 1d4 Fire
        Assert.True(C(battle).HasCondition("scorched"));
        Assert.Equal((0, 8), (Heat(battle), battle.UnitOf('A').Mana.Value));
    }

    [Fact]
    public void FlameLine_BurnsAUnitAtMostTwice()
    {
        // burnt at once (2, Scorched), at c's turn start (2, an overload: 1d4 = 1), not at its next turn start
        var battle = Duel("A..c...", new FixedDiceRoller(20, 1, 2, 2, 1), TestContent.FlameLine);
        battle.Use('A', TestContent.Stoke(3), 'A');
        battle.Use('A', TestContent.FlameLine, new GridPos(1, 0));
        battle.EndTurn('A');
        battle.EndTurn('c');
        battle.EndTurn('A');

        battle.EndTurn('c'); // the dice are spent: a third burn would throw

        Assert.Equal(30 - 2 - 2 - 1, C(battle).Hp);
        Assert.True(C(battle).HasCondition("overheated"));
    }

    [Fact]
    public void Inferno_HitsItsArea_ThenSetsEveryCellOnFire()
    {
        var battle = Duel("A....c....", new FixedDiceRoller(20, 1, 15, 1, 1, 1), TestContent.Inferno);
        battle.Use('A', TestContent.Stoke(6), 'A');

        battle.Use('A', TestContent.Inferno, 'c');

        Assert.Equal(30 - 5, C(battle).Hp); // 3d6 = 3 + Might 2
        Assert.True(C(battle).HasCondition("scorched"));
        Assert.Equal(Enumerable.Range(4, 3).Select(x => new GridPos(x, 0)), battle.State.Ground.CellsWith(GroundState.Burning));
        Assert.Equal((0, 6), (Heat(battle), battle.UnitOf('A').Mana.Value));
    }

    [Fact]
    public void AbsoluteZero_OnAChilledTarget_Overloads_AndGainsTwoHeat()
    {
        var battle = Duel("A...c", new FixedDiceRoller(20, 1, 15, 3, 3, 1), TestContent.AbsoluteZero);
        battle.Use('A', Frost, 'c');

        battle.Use('A', TestContent.AbsoluteZero, 'c');

        Assert.Equal(30 - 8 - 1, C(battle).Hp); // 2d8 = 6 + Might 2, then the overload's 1d4 = 1
        Assert.True(C(battle).HasCondition("frostbite"));
        Assert.Equal((2, 6), (Heat(battle), battle.UnitOf('A').Mana.Value));
    }

    [Fact]
    public void AnAreaCondition_ReachesOnlyTheScorchedEnemies_WithoutARoll()
    {
        var battle = Started(["A...c.d"], new FixedDiceRoller(20, 1, 1, 4, 2),
            ('A', TestContent.Thermalist(Scald, TestContent.Stoke(4), TestContent.ScorchedBurst), P),
            ('c', TestContent.Dummy(hp: 30), E), ('d', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.Stoke(4), 'A');
        battle.Use('A', Scald, 'c');

        var result = battle.Use('A', TestContent.ScorchedBurst, 'c');

        Assert.DoesNotContain(result.Events, e => e is AttackRolled);
        Assert.Equal(30 - 4 - 2, C(battle).Hp); // 1d6 = 4 without Might, then the overload's 1d4 = 2
        Assert.True(C(battle).HasCondition("overheated"));
        Assert.Equal(30, battle.UnitOf('d').Hp);
        Assert.Empty(battle.UnitOf('d').Conditions);
    }

    [Fact]
    public void FrostNova_ChillsEveryOtherUnitWithinTwo_AlliesToo_AndGainsTwoHeatPlusOneEach()
    {
        // b (ally, 1 away) and c (enemy, 2 away) are reached; d (4 away) isn't; A itself is spared
        var battle = Started(["Abc..", "....d"], new FixedDiceRoller(20, 1, 1, 1, 15, 3, 3),
            ('A', TestContent.Thermalist(TestContent.FrostNova), P), ('b', TestContent.Dummy(hp: 30), P),
            ('c', TestContent.Dummy(hp: 30), E), ('d', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('A', TestContent.FrostNova, 'A');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        Assert.Equal((22, 22, 30), (battle.UnitOf('b').Hp, battle.UnitOf('c').Hp, battle.UnitOf('d').Hp)); // 2d6 6 + 2
        Assert.True(battle.UnitOf('b').HasCondition("chilled") && battle.UnitOf('c').HasCondition("chilled"));
        Assert.Empty(battle.UnitOf('A').Conditions);
        Assert.Equal((2 + 2, 10 - 4), (Heat(battle), battle.UnitOf('A').Mana.Value));
    }

    // ---- Emberwarden AI

    [Fact]
    public void RangedBrain_WithNoArrows_CastsItsSpell()
    {
        var emberwarden = TestContent.Emberwarden with { Items = [new(TestContent.RecurveBow)], Spells = [TestContent.LabBolt] };
        var battle = Started(["S...c"], new FixedDiceRoller(20, 1), ('S', emberwarden, P), ('c', TestContent.Dummy(), E));

        var command = new RangedBrain().ChooseNext(new AiContext(battle.Engine));

        Assert.Equal(new UseAbilityCommand(Id('S'), TestContent.LabBolt.Id, battle.UnitOf('c').Position), command);
    }

    [Fact]
    public void RangedBrain_Shoots_WhenTheShotScoresHigherThanTheCast()
    {
        // the same bolt at ◆ ◆ ◆: less per token than the bow's ◆ ◆ shot
        var emberwarden = TestContent.Emberwarden with { Spells = [TestContent.LabBolt with { Tokens = 3 }] };
        var battle = Started(["S...c"], new FixedDiceRoller(20, 1), ('S', emberwarden, P), ('c', TestContent.Dummy(), E));

        var command = new RangedBrain().ChooseNext(new AiContext(battle.Engine));

        Assert.Equal(TestContent.RecurveBow.Abilities[0].Id, Assert.IsType<UseAbilityCommand>(command).Ability);
    }
}
