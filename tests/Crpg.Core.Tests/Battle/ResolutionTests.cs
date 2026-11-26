using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Attack resolution in battle (Rulebook §2.2–§2.4): Grazes, Defense bonuses that don't stack, Resistance and
/// Weakness, and reactions before the effects. Dummies have Defense 12 and Finesse 0; Strike is <c>1d6+2</c>.
/// </summary>
public sealed class ResolutionTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    [Fact]
    public void WeaponGraze_DealsHalfTheDamage_RoundedUp()
    {
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 9, 5), // 9 vs Defense 12: a graze; 5 + 2 = 7
            ('A', TestContent.Dummy(), P), ('c', TestContent.Dummy(hp: 30), E));

        var result = battle.Use('A', TestContent.Strike, 'c');

        Assert.Equal(RollOutcome.Graze, result.Events.OfType<AttackRolled>().Single().Outcome);
        Assert.Equal(4, result.Events.OfType<DamageDealt>().Single().Amount);
    }

    [Fact]
    public void SpellGraze_HalvesTheDamageAndTheThermalShift_AndAppliesNoCondition()
    {
        var bolt = TestContent.Arcwright() with { Spells = [TestContent.ThermalBolt, TestContent.Spark] };
        var battle = Started(["A...c"], new FixedDiceRoller(20, 1, 9, 5, 8, 3),
            ('A', bolt, P), ('c', TestContent.Dummy(hp: 30), E));

        battle.Use('A', TestContent.ThermalBolt, 'c'); // 9 vs 12, a graze: (5 + 2) / 2 → 4, heat +3 → +1
        Assert.Equal(1, battle.UnitOf('c').Thermal.Value);
        var spark = battle.Use('A', TestContent.Spark, 'c'); // 8 vs 12, still a graze: no Charged

        Assert.DoesNotContain(spark.Events, e => e is ConditionApplied);
        Assert.Equal(30 - 4 - 3, battle.UnitOf('c').Hp); // Spark: (3 + 2) / 2 → 3
    }

    [Fact]
    public void DefenseBonuses_DoNotStack_OnlyTheHighestApplies()
    {
        var shell = TestContent.Arcwright() with { Spells = [TestContent.Chill(2), TestContent.CryoShell] };
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1),
            ('A', shell, P), ('c', TestContent.Dummy(), E));
        battle.Use('A', TestContent.Chill(2), 'A');
        battle.Use('A', TestContent.CryoShell, 'A');

        var a = battle.UnitOf('A');

        Assert.Equal(12 + 2, a.DefenseAgainst(Delivery.Melee)); // Cryo Shell
        Assert.Equal(12 + 4, a.DefenseAgainst(Delivery.Melee, reactionBonus: 4)); // Deflect's +4 replaces it
    }

    [Theory]
    [InlineData(2, 5)]   // resistance 2: 7 → 5
    [InlineData(-2, 9)]  // weakness 2: 7 → 9
    [InlineData(10, 0)]  // never below 0
    public void Resistance_TakesOffDamageOfItsType_WeaknessAdds(int resistance, int dealt)
    {
        var target = TestContent.Dummy(hp: 30) with
        {
            Resistances = new Dictionary<DamageType, int> { [DamageType.Physical] = resistance },
        };
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1, 15, 5), // hit: 5 + 2 = 7
            ('A', TestContent.Dummy(), P), ('c', target, E));

        var result = battle.Use('A', TestContent.Strike, 'c');

        Assert.Equal(dealt, result.Events.OfType<DamageDealt>().Single().Amount);
    }

    [Fact]
    public void CryoSnap_ActsBeforeTheDamage_AndAGrazeChillsTheAttackerByOne()
    {
        var battle = Started(["cA"], new FixedDiceRoller(20, 1, 9, 5), // graze: (5 + 2) / 2 → 4
            ('c', TestContent.Dummy(), E), ('A', TestContent.Thermalist(TestContent.CryoSnap), P));

        var result = battle.Use('c', TestContent.Strike, 'A');

        var events = result.Events.ToList();
        var snap = events.FindIndex(e => e is ResourceChanged { Unit.Value: "c" });
        var damage = events.FindIndex(e => e is DamageDealt);
        Assert.True(snap >= 0 && snap < damage); // window 2: before the effects (Rulebook §6.1)
        Assert.Equal(-1, battle.UnitOf('c').Thermal.Value);
        Assert.Equal(20 - 4, battle.UnitOf('A').Hp);
    }
}
