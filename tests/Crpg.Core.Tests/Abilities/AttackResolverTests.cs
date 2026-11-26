using Crpg.Core.Abilities;
using Crpg.Core.Dice;
using Crpg.Core.Tests.Battle;

namespace Crpg.Core.Tests.Abilities;

/// <summary>Attack resolution and preview numbers (Rulebook §2.2, §2.3): Critical / Hit / Graze / Miss, dice + Might.</summary>
public sealed class AttackResolverTests
{
    private static readonly RulesConfig Rules = RulesConfig.Default;
    private static readonly AbilityDefinition Slash = TestContent.Melee("slash", "1d8");

    [Fact]
    public void Attack_Natural1_AlwaysMisses()
    {
        var outcome = AttackResolver.Resolve(Slash, 50, 0, 10, new FixedDiceRoller(1), Rules);

        Assert.Equal(RollOutcome.Miss, outcome.Outcome);
        Assert.Equal(0, outcome.Damage);
    }

    [Fact]
    public void Attack_Natural20_IsACriticalAgainstAnyDefense_AndDoublesDice()
    {
        var dice = new FixedDiceRoller(20, 5, 6);

        var outcome = AttackResolver.Resolve(Slash, 5, 3, 99, dice, Rules); // Finesse 5, Might 3

        Assert.Equal(RollOutcome.Critical, outcome.Outcome);
        Assert.Equal(5 + 6 + 3, outcome.Damage); // 1d8 + Might 3 → 2d8 + 3: dice twice, Might once
        Assert.Equal(0, dice.Remaining);
    }

    [Fact]
    public void Attack_TotalEqualToDefense_Hits()
    {
        var outcome = AttackResolver.Resolve(Slash, 5, 3, 16, new FixedDiceRoller(11, 4), Rules);

        Assert.Equal(16, outcome.Total);
        Assert.Equal(RollOutcome.Hit, outcome.Outcome);
        Assert.Equal(7, outcome.Damage);
    }

    [Theory]
    [InlineData(10, 4, 4)] // total 15 = Defense − 1: 4 + 3 = 7 → 4 (rounded up)
    [InlineData(7, 5, 4)]  // total 12 = Defense − 4: 5 + 3 = 8 → 4
    public void Attack_OneToFourBelowDefense_Grazes_ForHalfDamageRoundedUp(int natural, int die, int damage)
    {
        var outcome = AttackResolver.Resolve(Slash, 5, 3, 16, new FixedDiceRoller(natural, die), Rules);

        Assert.Equal(RollOutcome.Graze, outcome.Outcome);
        Assert.Equal(damage, outcome.Damage);
    }

    [Fact]
    public void Attack_FiveBelowDefense_Misses()
    {
        var outcome = AttackResolver.Resolve(Slash, 5, 3, 16, new FixedDiceRoller(6), Rules);

        Assert.Equal(11, outcome.Total);
        Assert.Equal(RollOutcome.Miss, outcome.Outcome);
        Assert.Equal(6, outcome.NaturalRoll);
    }

    [Fact]
    public void Graze_StillDealsAtLeastOneDamage()
    {
        var feeble = TestContent.Melee("feeble", "1d4-5");

        var outcome = AttackResolver.Resolve(feeble, 0, 0, 10, new FixedDiceRoller(8, 2), Rules); // 8 = Defense − 2

        Assert.Equal((RollOutcome.Graze, 1), (outcome.Outcome, outcome.Damage));
    }

    [Fact]
    public void Downgrade_DropsOneTier_AndAMissStaysAMiss()
    {
        var critical = new AttackRoll(20, 25, RollOutcome.Critical);

        Assert.Equal(RollOutcome.Hit, critical.Downgraded().Outcome);
        Assert.Equal(RollOutcome.Graze, critical.Downgraded().Downgraded().Outcome);
        Assert.Equal(RollOutcome.Miss, new AttackRoll(1, 1, RollOutcome.Miss).Downgraded().Outcome);
    }

    [Fact]
    public void Attack_Hit_DealsAtLeastOneDamage()
    {
        var feeble = TestContent.Melee("feeble", "1d4-5");

        var outcome = AttackResolver.Resolve(feeble, 0, 0, 10, new FixedDiceRoller(15, 2), Rules);

        Assert.Equal(1, outcome.Damage);
    }

    [Theory]
    [InlineData(5, 16, 0.5, 0.2)]
    [InlineData(5, 12, 0.7, 0.2)]
    [InlineData(0, 11, 0.5, 0.2)]
    [InlineData(20, 10, 0.95, 0)]  // only a natural 1 misses
    [InlineData(0, 30, 0.05, 0)]   // only a natural 20 lands
    public void Chances_CountTheNaturalsOfEachOutcome(int bonus, int defense, double hit, double graze)
    {
        Assert.Equal(hit, AttackResolver.HitChance(bonus, defense, Rules), precision: 10);
        Assert.Equal(graze, AttackResolver.GrazeChance(bonus, defense, Rules), precision: 10);
    }

    [Fact]
    public void DamageRange_IsDiceMinToMaxPlusMight_WithMinimumOne()
    {
        Assert.Equal(4, AttackResolver.MinDamage(DiceExpression.Parse("1d8"), 3, Rules));
        Assert.Equal(11, AttackResolver.MaxDamage(DiceExpression.Parse("1d8"), 3, Rules));
        Assert.Equal(1, AttackResolver.MinDamage(DiceExpression.Parse("1d4"), -5, Rules));
    }
}
