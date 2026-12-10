using Crpg.Core.Abilities;
using Crpg.Core.Battle.Events;
using Crpg.Core.Conditions;
using Crpg.Core.Dice;
using Crpg.Core.Grid;
using Crpg.Core.Magic;
using Crpg.Core.Terrain;
using Crpg.Core.Units;
using static Crpg.Core.Tests.Battle.TestBattle;

namespace Crpg.Core.Tests.Battle;

/// <summary>
/// Dice progression (Rulebook §3.4): at levels 4, 8 and 12 every die a unit's spells cause is one size bigger; weapons
/// keep theirs; conditions and terrain keep their maker's steps; creatures have a fixed level.
/// </summary>
public sealed class DiceProgressionTests
{
    private const Faction P = Faction.Player;
    private const Faction E = Faction.Enemy;

    private static readonly AbilityDefinition Scald = TestContent.Scald with { Tokens = 0 };

    /// <summary>A Thermal caster of <paramref name="level"/> ('A', an enemy, acts first) against a 30 HP hero 'c'.</summary>
    private static TestBattle Duel(int level, IDiceRoller dice, params AbilityDefinition[] spells) =>
        Started(["A...c"], dice,
            ('A', TestContent.Thermalist([TestContent.Stoke(3), Scald, .. spells]) with { Level = level }, E),
            ('c', TestContent.Dummy(hp: 30), P));

    [Theory]
    [InlineData(1, 0)]
    [InlineData(3, 0)]
    [InlineData(4, 1)]
    [InlineData(7, 1)]
    [InlineData(8, 2)]
    [InlineData(11, 2)]
    [InlineData(12, 3)]
    public void DiceSteps_ComeAtLevelsFourEightAndTwelve(int level, int steps) =>
        Assert.Equal(steps, LevelRules.Default.DiceSteps(level));

    [Theory]
    [InlineData("1d4", 1, "1d6")]
    [InlineData("1d6", 1, "1d8")]
    [InlineData("1d8", 1, "1d10")]
    [InlineData("3d6+2", 2, "3d10+2")]
    [InlineData("1d8", 3, "1d14")]
    [InlineData("1d1", 3, "1d1")]
    [InlineData("2d6", 0, "2d6")]
    public void Stepped_AddsTwoSidesPerStep_KeepingCountAndBonus(string dice, int steps, string expected) =>
        Assert.Equal(DiceExpression.Parse(expected), DiceExpression.Parse(dice).Stepped(steps));

    [Fact]
    public void DiceText_StepsTheDiceWrittenInText_ButNotABareD20() =>
        Assert.Equal(
            "1d10 + Might Fire; 3d8 to each; d20 vs Defense",
            DiceText.Stepped("1d8 + Might Fire; 3d6 to each; d20 vs Defense", 1));

    [Fact]
    public void ACreaturesFixedLevel_GrowsItsHpManaAndSpellDice()
    {
        var battle = Duel(5, new FixedDiceRoller(20, 1), TestContent.FireBolt);
        var caster = battle.UnitOf('A');
        var plain = TestContent.Thermalist([TestContent.Stoke(3), Scald, TestContent.FireBolt]);
        var levelOne = Started(["A...c"], new FixedDiceRoller(20, 1), ('A', plain, E), ('c', TestContent.Dummy(), P))
            .UnitOf('A');

        Assert.Equal((5, 1), (caster.Level, caster.DiceSteps));
        Assert.Equal((levelOne.MaxHp + 12, levelOne.MaxHp + 12), (caster.MaxHp, caster.Hp));
        Assert.Equal((levelOne.Mana.Max + 4, levelOne.Mana.Max + 4), (caster.Mana.Max, caster.Mana.Value));
        var bolt = caster.FindAbility(TestContent.FireBolt.Id)!;
        Assert.Equal(DiceExpression.Parse("1d10"), bolt.Damage);
        Assert.Equal(DiceExpression.Parse("1d10"), bolt.Spell!.Effects.OfType<DamageEffect>().Single().Damage);
    }

    [Fact]
    public void ALevelEightCaster_RollsItsFireBoltOnAD12()
    {
        var battle = Duel(8, new FixedDiceRoller(20, 1, 15, 12), TestContent.FireBolt); // a d8 can't roll 12
        battle.Use('A', TestContent.Stoke(3), 'A');

        var result = battle.Use('A', TestContent.FireBolt, 'c');

        Assert.True(result.IsAccepted, result.Reason.ToString());
        var damage = result.Events.OfType<DiceRolled>().Single(r => r.Purpose == RollPurpose.Damage);
        Assert.Equal([new DieResult(12, 12)], damage.Dice);
        Assert.Equal(30 - 12 - 2, battle.UnitOf('c').Hp); // 1d12 = 12 + Might 2
    }

    [Fact]
    public void AnOverload_RollsOnTheAppliersLevel()
    {
        var battle = Duel(4, new FixedDiceRoller(20, 1, 6)); // level 4: the overload's 1d4 is a 1d6

        battle.Use('A', Scald, 'c');
        battle.Use('A', Scald, 'c');

        Assert.True(battle.UnitOf('c').HasCondition("overheated"));
        Assert.Equal(30 - 6, battle.UnitOf('c').Hp);
    }

    [Fact]
    public void WeaponDice_DontGrow()
    {
        var hero = TestContent.Dummy(abilities: TestContent.Strike) with { Level = 12 };
        var battle = Started(["Ac"], new FixedDiceRoller(20, 1), ('A', hero, E), ('c', TestContent.Dummy(), P));

        Assert.Equal(TestContent.Strike.Damage, battle.UnitOf('A').FindAbility(TestContent.Strike.Id)!.Damage);
    }

    [Fact]
    public void AConditionsDice_UseItsGiversSteps()
    {
        var poisoned = RulesConfig.Default.Conditions.Poisoned;
        var held = new ActiveCondition(poisoned, 2, false) { DiceSteps = 2 };

        Assert.Equal(DiceExpression.Parse("1d8"), held.Effects(2).OfType<StartOfTurnDamage>().Single().Damage);
        Assert.Equal(
            DiceExpression.Parse("1d4"),
            new ActiveCondition(poisoned, 2, false).Effects(2).OfType<StartOfTurnDamage>().Single().Damage);
    }

    [Fact]
    public void BurningCells_KeepTheStepsOfTheUnitWhoseActionLitThem()
    {
        var heatCell = TestContent.WithArea(new RadiusArea(0), TestContent.LabBolt) with { TargetRule = TargetRule.Cell };
        var caster = TestContent.Arcwright() with { Spells = [heatCell], Level = 8 };
        var battle = Started(["A....&&", "c......"], new FixedDiceRoller(20, 1),
            ('A', caster, E), ('c', TestContent.Dummy(hp: 30), P));

        Assert.True(battle.Use('A', heatCell, new GridPos(5, 0)).IsAccepted); // the fire spreads to (6, 0)

        var ground = battle.State.Ground;
        Assert.Equal([new GridPos(5, 0), new GridPos(6, 0)], ground.CellsWith(GroundState.Burning));
        Assert.All(ground.CellsWith(GroundState.Burning), c => Assert.Equal(2, ground.DiceSteps(c, GroundState.Burning)));
    }
}
