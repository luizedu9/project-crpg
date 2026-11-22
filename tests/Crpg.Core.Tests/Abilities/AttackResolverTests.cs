using Crpg.Core.Abilities;
using Crpg.Core.Dice;
using Crpg.Core.Tests.Battle;

namespace Crpg.Core.Tests.Abilities;

/// <summary>Attack resolution and preview numbers (spec §3.7, ATTRIBUTES_SPEC §3.1): d20 + Finesse, dice + Might.</summary>
public sealed class AttackResolverTests
{
    private static readonly RulesConfig Rules = RulesConfig.Default;
    private static readonly AbilityDefinition Slash = TestContent.Melee("slash", "1d8");

    [Fact]
    public void Attack_Natural1_AlwaysMisses()
    {
        var outcome = AttackResolver.Resolve(Slash, 50, 0, 10, new FixedDiceRoller(1), Rules);

        Assert.False(outcome.Hit);
        Assert.Equal(0, outcome.Damage);
    }

    [Fact]
    public void Attack_Natural20_AlwaysHitsAndDoublesDice()
    {
        var dice = new FixedDiceRoller(20, 5, 6);

        var outcome = AttackResolver.Resolve(Slash, 5, 3, 99, dice, Rules); // Finesse 5, Might 3

        Assert.True(outcome.Hit);
        Assert.True(outcome.Critical);
        Assert.Equal(5 + 6 + 3, outcome.Damage); // 1d8 + Might 3 → 2d8 + 3: dice twice, Might once
        Assert.Equal(0, dice.Remaining);
    }

    [Fact]
    public void Attack_TotalEqualToAc_Hits()
    {
        var outcome = AttackResolver.Resolve(Slash, 5, 3, 16, new FixedDiceRoller(11, 4), Rules);

        Assert.Equal(16, outcome.Total);
        Assert.True(outcome.Hit);
        Assert.False(outcome.Critical);
        Assert.Equal(7, outcome.Damage);
    }

    [Fact]
    public void Attack_TotalBelowAc_Misses()
    {
        var outcome = AttackResolver.Resolve(Slash, 5, 3, 16, new FixedDiceRoller(10), Rules);

        Assert.Equal(15, outcome.Total);
        Assert.False(outcome.Hit);
        Assert.Equal(10, outcome.NaturalRoll);
    }

    [Fact]
    public void Attack_Hit_DealsAtLeastOneDamage()
    {
        var feeble = TestContent.Melee("feeble", "1d4-5");

        var outcome = AttackResolver.Resolve(feeble, 0, 0, 10, new FixedDiceRoller(15, 2), Rules);

        Assert.Equal(1, outcome.Damage);
    }

    [Theory]
    [InlineData(5, 16, 0.5)]
    [InlineData(5, 12, 0.7)]
    [InlineData(0, 11, 0.5)]
    [InlineData(20, 10, 0.95)]
    [InlineData(0, 30, 0.05)]
    public void HitChance_FollowsFormulaAndClamps(int bonus, int ac, double expected)
    {
        Assert.Equal(expected, AttackResolver.HitChance(bonus, ac, Rules), precision: 10);
    }

    [Fact]
    public void DamageRange_IsDiceMinToMaxPlusMight_WithMinimumOne()
    {
        Assert.Equal(4, AttackResolver.MinDamage(DiceExpression.Parse("1d8"), 3, Rules));
        Assert.Equal(11, AttackResolver.MaxDamage(DiceExpression.Parse("1d8"), 3, Rules));
        Assert.Equal(1, AttackResolver.MinDamage(DiceExpression.Parse("1d4"), -5, Rules));
    }
}
