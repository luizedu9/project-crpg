using Crpg.Core.Abilities;
using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Items;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The M19 Thermal spells (Rulebook §12.1). 'A' is a thermalist: the test mage (Might 2, Finesse 0, thermal ±6,
/// 10 mana, Defense 12) with lab spells that set its thermal (Warm and Chill: free, no tokens) or overload an enemy
/// (Scald, ◆). 'c' is a dummy (Defense 12, Strike 1d6+2).
/// </summary>
public sealed class ThermalSpellTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    // ---- Thermal Transfer

    [Fact]
    public void ThermalTransfer_MovesTheCastersHeatIntoAnAlly_AndTheCasterGetsTheInverse()
    {
        var warm = TestContent.Warm(3);
        var battle = Started(["AB.c"], new FixedDiceRoller(20, 10, 1),
            ('A', TestContent.Thermalist(warm, TestContent.ThermalTransfer), P), ('B', TestContent.Dummy(), P),
            ('c', TestContent.Dummy(), E));
        battle.Use('A', warm, 'A');

        var result = battle.Use('A', TestContent.ThermalTransfer, 'B');

        Assert.True(result.IsAccepted);
        Assert.Equal((0, 3), (battle.UnitOf('A').Thermal.Value, battle.UnitOf('B').Thermal.Value));
    }

    [Fact]
    public void ThermalTransfer_AtThermalZero_IsRefused()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Thermalist(TestContent.ThermalTransfer), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.NoThermalToMove, battle.Use('A', TestContent.ThermalTransfer, 'c').Reason);
    }

    [Fact]
    public void ThermalTransfer_ThatMisses_StillDrainsTheCaster()
    {
        var warm = TestContent.Warm(3);
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 2),
            ('A', TestContent.Thermalist(warm, TestContent.ThermalTransfer), P), ('c', TestContent.Dummy(), E));
        battle.Use('A', warm, 'A');

        battle.Use('A', TestContent.ThermalTransfer, 'c');

        Assert.Equal((0, 0), (battle.UnitOf('A').Thermal.Value, battle.UnitOf('c').Thermal.Value));
    }

    // ---- Detonate and Shatter

    [Fact]
    public void Detonate_NeedsAnOverheatedTarget_Deals3d6PlusMight_AndEndsIt()
    {
        var scald = TestContent.Scald(7);
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 15, 2, 15, 3, 3, 3),
            ('A', TestContent.Thermalist(scald, TestContent.Detonate), P), ('c', TestContent.Dummy(hp: 30), E));

        Assert.Equal(ValidationReason.TargetLacksCondition, battle.Use('A', TestContent.Detonate, 'c').Reason);
        battle.Use('A', scald, 'c'); // +7 heat: overload, Overheated, 1d4 = 2
        var result = battle.Use('A', TestContent.Detonate, 'c');

        Assert.Equal(9 + 2, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.Contains(new ConditionRemoved(Id('c'), "overheated", "Overheated"), result.Events);
        Assert.False(battle.UnitOf('c').HasCondition("overheated"));
        Assert.Equal(0, battle.UnitOf('A').Thermal.Value); // gives no heat, so no consequence
    }

    [Fact]
    public void Shatter_NeedsAFrostbittenTarget_Deals3d6PlusMight_AndEndsIt()
    {
        var freeze = TestContent.Scald(-7);
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 2, 15, 3, 3, 3),
            ('A', TestContent.Thermalist(freeze, TestContent.Shatter), P), ('c', TestContent.Dummy(hp: 30), E));

        Assert.Equal(ValidationReason.TargetLacksCondition, battle.Use('A', TestContent.Shatter, 'c').Reason);
        battle.Use('A', freeze, 'c');
        var result = battle.Use('A', TestContent.Shatter, 'c');

        Assert.Equal(9 + 2, result.Events.OfType<DamageDealt>().Single().Amount);
        Assert.Contains(new ConditionRemoved(Id('c'), "frostbite", "Frostbite"), result.Events);
    }

    // ---- Cauterize

    [Fact]
    public void Cauterize_NeedsThermalTwo_HealsAnAlly_AndMovesTwoHeatIntoIt()
    {
        var warm = TestContent.Warm(2);
        var battle = Started(["cBA"], new FixedDiceRoller(20, 10, 1, 15, 4, 3), // c hits B for 4 + 2; heal 3 + 2
            ('c', TestContent.Dummy(), E), ('A', TestContent.Thermalist(warm, TestContent.Cauterize), P),
            ('B', TestContent.Dummy(), P));
        battle.Use('c', TestContent.Strike, 'B');
        battle.EndTurn('c');

        Assert.Equal(ValidationReason.TooCold, battle.Use('A', TestContent.Cauterize, 'B').Reason);
        battle.Use('A', warm, 'A');
        var result = battle.Use('A', TestContent.Cauterize, 'B');

        Assert.Contains(new UnitHealed(Id('B'), 5, 9), result.Events);
        Assert.Equal((0, 2), (battle.UnitOf('A').Thermal.Value, battle.UnitOf('B').Thermal.Value));
        Assert.Equal(10 - 2, battle.UnitOf('A').Mana.Value);
    }

    // ---- Cryo Shell

    /// <summary>
    /// The dummy 'c' (Finesse 0) attacks the cold Thermalist 'A' (Defense 12, thermal −3, knows Cryo Shell) with
    /// <paramref name="ability"/>, its d20 showing <paramref name="d20"/>.
    /// </summary>
    private static (TestBattle Battle, CommandResult Result) StrikeAtShell(int d20, AbilityDefinition ability, string map = "cA")
    {
        var chill = TestContent.Chill(3);
        var battle = Started([map], new FixedDiceRoller(20, 1, d20, 5, 5), // a Critical rolls two d6
            ('A', TestContent.Thermalist(chill, TestContent.CryoShell), P), ('c', TestContent.Dummy(), E));
        battle.Use('A', chill, 'A');
        battle.EndTurn('A');
        return (battle, battle.Use('c', ability, 'A'));
    }

    [Fact]
    public void CryoShell_IsAReaction_NotCastOnTheTurn()
    {
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Thermalist(TestContent.CryoShell), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.ReactionOnly, battle.Use('A', TestContent.CryoShell, 'A').Reason);
    }

    [Fact]
    public void CryoShell_RaisesDefenseByTwo_AgainstALandingMeleeAttack()
    {
        var (battle, result) = StrikeAtShell(12, TestContent.Strike); // 12 hits Defense 12, grazes 14

        var used = result.Events.OfType<ReactionUsed>().Single();
        Assert.Equal((Id('A'), "cryo_shell", ReactionTrigger.AttackLanded), (used.Reactor, used.Ability.Value, used.Trigger));
        Assert.Contains(new DefenseRaised(Id('A'), Id('c'), Id('A'), 2), result.Events);
        Assert.Equal(RollOutcome.Graze, result.Events.OfType<AttackRolled>().Single().Outcome);
        var a = battle.UnitOf('A');
        Assert.Equal((-3 + 1 + 2, 10 - 1), (a.Thermal.Value, a.Mana.Value)); // −3, 1 back at its turn end; 2 cold and 1 mana paid
        Assert.Equal(12, a.CurrentDefense()); // only against that attack
    }

    [Theory]
    [InlineData(16)] // 16 still hits Defense 14
    [InlineData(20)] // a natural 20 stays a Critical
    public void CryoShell_IsNotOffered_WhenItWouldNotChangeTheOutcome(int d20)
    {
        var (_, result) = StrikeAtShell(d20, TestContent.Strike);

        Assert.DoesNotContain(result.Events, e => e is ReactionUsed);
    }

    [Fact]
    public void CryoShell_IsNotOffered_AgainstARangedAttack()
    {
        var (_, result) = StrikeAtShell(12, TestContent.Bow, map: "c..A");

        Assert.DoesNotContain(result.Events, e => e is ReactionUsed);
    }

    // ---- Thermal Tip

    /// <summary>
    /// The Emberwarden 'S' (Finesse 4, knows Thermal Tip) casts Thermal Tip on itself, then (when
    /// <paramref name="shoot"/>) shoots the dummy 'c' (Defense 12) with its bow.
    /// </summary>
    private static (TestBattle Battle, CommandResult Tip, CommandResult? Shot) TipAndShoot(bool shoot, params int[] rolls)
    {
        var battle = Started(["S...c"], new FixedDiceRoller([20, 1, .. rolls]),
            ('S', TestContent.Emberwarden with { Spells = [TestContent.ThermalTip] }, P), ('c', TestContent.Dummy(hp: 30), E));
        var tip = battle.Use('S', TestContent.ThermalTip, 'S');
        return (battle, tip, shoot ? battle.Use('S', TestContent.RecurveBow.Abilities[0], 'c') : null);
    }

    [Fact]
    public void ThermalTip_IsAOneTokenSelfSpell_WithoutARoll_ThatCoolsTheCaster()
    {
        var (battle, tip, _) = TipAndShoot(shoot: false);

        Assert.True(tip.IsAccepted, tip.Reason.ToString());
        Assert.DoesNotContain(tip.Events, e => e is AttackRolled);
        Assert.True(battle.UnitOf('S').HasCondition("thermal_tip"));
        Assert.Equal(-2, battle.UnitOf('S').Thermal.Value);
        Assert.Equal(2, battle.UnitOf('S').Resources.Tokens);
    }

    [Theory]
    [InlineData(15, 2)] // 19 vs 12: a Hit, +2
    [InlineData(5, 1)] // 9 vs 12: a Graze, +1
    [InlineData(2, 0)] // 6: a Miss, nothing
    public void ThermalTip_HeatsTheNextShotsTarget_ThenEnds_WhateverTheRoll(int natural, int heat)
    {
        var (battle, _, shot) = TipAndShoot(true, natural, 3);

        Assert.True(shot!.IsAccepted);
        Assert.Equal(heat, battle.UnitOf('c').Thermal.Value);
        Assert.False(battle.UnitOf('S').HasCondition("thermal_tip"));
        Assert.Contains(shot.Events, e => e is ConditionRemoved { ConditionId: "thermal_tip" });
    }

    [Fact]
    public void ThermalTip_Unused_EndsWithTheCastersTurn()
    {
        var (battle, _, _) = TipAndShoot(shoot: false);

        battle.EndTurn('S');

        Assert.False(battle.UnitOf('S').HasCondition("thermal_tip"));
    }

    // ---- Cryo Snap

    [Fact]
    public void CryoSnap_AfterAMeleeHit_ChillsTheAttacker_AndWarmsTheCaster()
    {
        var battle = Started(["cA"], new FixedDiceRoller(20, 1, 15, 5), // hit, 5 + 2 = 7
            ('c', TestContent.Dummy(), E), ('A', TestContent.Thermalist(TestContent.CryoSnap), P));

        var result = battle.Use('c', TestContent.Strike, 'A');

        var used = result.Events.OfType<ReactionUsed>().Single();
        Assert.Equal(ReactionTrigger.MeleeHit, used.Trigger);
        Assert.Equal(20 - 7, battle.UnitOf('A').Hp);
        Assert.Equal((-3, 3), (battle.UnitOf('c').Thermal.Value, battle.UnitOf('A').Thermal.Value));
    }

    // ---- Emberwarden AI

    [Fact]
    public void RangedBrain_WithNoArrows_CastsItsSpell()
    {
        var emberwarden = TestContent.Emberwarden with { Items = [new(TestContent.RecurveBow)], Spells = [TestContent.ThermalBolt] };
        var battle = Started(["S...c"], new FixedDiceRoller(20, 1), ('S', emberwarden, P), ('c', TestContent.Dummy(), E));

        var command = new RangedBrain().ChooseNext(new AiContext(battle.Engine));

        Assert.Equal(new UseAbilityCommand(Id('S'), TestContent.ThermalBolt.Id, battle.UnitOf('c').Position), command);
    }

    [Fact]
    public void RangedBrain_Shoots_WhenTheShotScoresHigherThanTheCast()
    {
        var emberwarden = TestContent.Emberwarden with { Spells = [TestContent.ThermalBolt] };
        var battle = Started(["S...c"], new FixedDiceRoller(20, 1), ('S', emberwarden, P), ('c', TestContent.Dummy(), E));

        var command = new RangedBrain().ChooseNext(new AiContext(battle.Engine));

        Assert.Equal(TestContent.RecurveBow.Abilities[0].Id, Assert.IsType<UseAbilityCommand>(command).Ability);
    }

    // ---- Strong spells and Cryo Barrier (Rulebook §12.3, §12.4)

    [Fact]
    public void Flashpoint_IgnitesTheOilInItsArea_EvenWhenEveryRollMisses()
    {
        var battle = Started(["A....&c&."], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.Thermalist(TestContent.Warm(4), TestContent.Flashpoint), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.Warm(4), new GridPos(0, 0));

        var result = battle.Use('A', TestContent.Flashpoint, 'c'); // natural 1: c is missed

        Assert.False(result.Events.OfType<AttackRolled>().Single().Hit);
        Assert.Equal([new GridPos(5, 0), new GridPos(7, 0)], battle.State.Ground.CellsWith(GroundState.Burning));
        Assert.Equal(0, battle.UnitOf('A').Thermal.Value); // the 4 heat is paid anyway
    }

    [Fact]
    public void Flashpoint_HeatsTheUnitsItHits_ButBoilsNoWaterUnderThem()
    {
        var battle = Started(["A.....c.", "......,."], new FixedDiceRoller(20, 1, 15, 3, 3),
            ('A', TestContent.Thermalist(TestContent.Warm(5), TestContent.Flashpoint), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.Warm(5), new GridPos(0, 0)); // 4 left after A's turn ends
        battle.EndTurn('A');
        battle.Move('c', new GridPos(6, 1)); // onto the water
        battle.EndTurn('c');

        battle.Use('A', TestContent.Flashpoint, 'c');

        Assert.Equal(2, battle.UnitOf('c').Thermal.Value);
        Assert.True(battle.State.IsWet(new GridPos(6, 1)));
        Assert.Empty(battle.State.Steam);
    }

    [Fact]
    public void EndothermicCone_Graze_HalfDamage_AndMinusOne()
    {
        var battle = Started(["A.c.."], new FixedDiceRoller(20, 1, 10, 3, 3),
            ('A', TestContent.Thermalist(TestContent.Chill(4), TestContent.EndothermicCone), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', TestContent.Chill(4), new GridPos(0, 0));

        battle.Use('A', TestContent.EndothermicCone, new GridPos(2, 0)); // 10 vs 12: a Graze; 2d6 6 + 2 = 8 → 4

        Assert.Equal((30 - 4, -1), (battle.UnitOf('c').Hp, battle.UnitOf('c').Thermal.Value));
    }

    [Theory]
    [InlineData(DamageType.Fire, -3)]
    [InlineData(DamageType.Ice, -5)]
    public void CryoBarrier_AFireOrIceHitWithNoListedShift_MovesItsTemperatureByOne(DamageType type, int after)
    {
        var bolt = TestContent.Spell(
            "lab_bolt", SpellSchool.Thermal, Delivery.Ranged, 2, 6, TargetRule.Enemy, "1d4",
            new ManaCost(0), 0, new DamageEffect(DiceExpression.Parse("1d4"))) with { DamageType = type };
        var wall = TestContent.WithTokens(0, TestContent.LabCryoBarrier());
        var battle = Started([".....", "..A..", ".....", "....c"], new FixedDiceRoller(20, 1, 1),
            ('A', TestContent.WallArcwright(wall, bolt), P), ('c', TestContent.Dummy(hp: 30), E));
        battle.Use('A', wall, new GridPos(3, 1));
        var barrier = battle.State.Units.Single(u => u.IsObject);
        battle.Move('A', new GridPos(0, 1));

        battle.Use('A', bolt, new GridPos(3, 1));

        Assert.Equal(after, barrier.Thermal.Value);
    }
}
