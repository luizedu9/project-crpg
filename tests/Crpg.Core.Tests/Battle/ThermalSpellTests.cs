using Crpg.Core.Abilities;
using Crpg.Core.AI;
using Crpg.Core.Battle;
using Crpg.Core.Battle.Commands;
using Crpg.Core.Battle.Events;
using Crpg.Core.Battle.Validation;
using Crpg.Core.Dice;
using Crpg.Core.Items;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// The M19 Thermal spells (Rulebook §12.1). 'A' is a thermalist: the test mage (Might 2, Finesse 0, thermal ±6,
/// 10 mana, Defense 12) with lab spells that set its thermal (Warm: bonus action; Chill: the Action) or overload an enemy
/// (Scald, bonus action). 'c' is a dummy (Defense 12, Strike 1d6+2).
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

    [Fact]
    public void CryoShell_NeedsThermalMinusTwo_AndGivesTwoAcAgainstMelee()
    {
        var chill = TestContent.Chill(3);
        var battle = Started(["A.c"], new FixedDiceRoller(20, 1),
            ('A', TestContent.Thermalist(chill, TestContent.CryoShell), P), ('c', TestContent.Dummy(), E));

        Assert.Equal(ValidationReason.TooWarm, battle.Use('A', TestContent.CryoShell, 'A').Reason);
        battle.Use('A', chill, 'A');
        var result = battle.Use('A', TestContent.CryoShell, 'A');

        var a = battle.UnitOf('A');
        Assert.Contains(new ConditionApplied(Id('A'), "cryo_shell", "Cryo Shell", 1, Id('A')), result.Events);
        Assert.Equal(-3 + 2, a.Thermal.Value);
        Assert.Equal(12 + 2, a.DefenseAgainst(Delivery.Melee));
        Assert.Equal(12, a.DefenseAgainst(Delivery.Ranged));
    }

    // ---- Thermal Tip

    /// <summary>The thermalist 'M' (Thermal Tip) ends its turn; the Emberwarden 'S' then shoots the dummy 'c'.</summary>
    private static TestBattle EmberwardenWithHeater(params int[] rolls)
    {
        var battle = Started(["M....S...c"], new FixedDiceRoller([20, 10, 1, .. rolls]),
            ('M', TestContent.Thermalist(TestContent.ThermalTip), P), ('S', TestContent.Emberwarden, P),
            ('c', TestContent.Dummy(hp: 30), E));
        battle.EndTurn('M');
        return battle;
    }

    [Fact]
    public void ThermalTip_HeatsTheTargetOnAHit_AndCoolsTheCaster()
    {
        var battle = EmberwardenWithHeater(15, 3);

        var result = battle.Use('S', TestContent.RecurveBow.Abilities[0], 'c');

        Assert.Equal(ReactionTrigger.ProjectileAttack, result.Events.OfType<ReactionUsed>().Single().Trigger);
        Assert.Equal((-2, 2), (battle.UnitOf('M').Thermal.Value, battle.UnitOf('c').Thermal.Value));
    }

    [Fact]
    public void ThermalTip_OnAMiss_StillCoolsTheCaster()
    {
        var battle = EmberwardenWithHeater(2);

        battle.Use('S', TestContent.RecurveBow.Abilities[0], 'c');

        Assert.Equal((-2, 0), (battle.UnitOf('M').Thermal.Value, battle.UnitOf('c').Thermal.Value));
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
}
