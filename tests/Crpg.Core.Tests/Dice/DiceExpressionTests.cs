using Crpg.Core.Dice;

namespace Crpg.Core.Tests.Dice;

/// <summary>Dice expression parsing and rolling (Rulebook §2.1).</summary>
public sealed class DiceExpressionTests
{
    [Theory]
    [InlineData("1d8+3", 1, 8, 3)]
    [InlineData("2d6", 2, 6, 0)]
    [InlineData("1d4-1", 1, 4, -1)]
    [InlineData(" 3 D 10 + 2 ", 3, 10, 2)]
    public void Dice_Parse_ReadsCountSidesBonus(string text, int count, int sides, int bonus)
    {
        var dice = DiceExpression.Parse(text);

        Assert.Equal(new DiceExpression(count, sides, bonus), dice);
    }

    [Theory]
    [InlineData("")]
    [InlineData("d6")]
    [InlineData("0d6")]
    [InlineData("1d0")]
    [InlineData("1d6+")]
    [InlineData("1x6")]
    [InlineData("1d6+2+1")]
    public void Dice_Parse_RejectsMalformedText(string text)
    {
        Assert.False(DiceExpression.TryParse(text, out _));
        Assert.Throws<FormatException>(() => DiceExpression.Parse(text));
    }

    [Theory]
    [InlineData("1d8+3")]
    [InlineData("2d6")]
    [InlineData("1d4-1")]
    public void Dice_ToString_RoundTrips(string text)
    {
        Assert.Equal(text, DiceExpression.Parse(text).ToString());
    }

    [Fact]
    public void Dice_MinAndMax_AreAllOnesAndAllMax()
    {
        var dice = DiceExpression.Parse("2d6+1");

        Assert.Equal(3, dice.Min);
        Assert.Equal(13, dice.Max);
    }

    [Fact]
    public void Dice_Roll_SumsDiceAndAddsBonus()
    {
        var roller = new FixedDiceRoller(3, 5);

        Assert.Equal(9, DiceExpression.Parse("2d6+1").Roll(roller));
        Assert.Equal(0, roller.Remaining);
    }

    [Fact]
    public void Dice_Roll_WithMultiplier_RollsMoreDice_AddsBonusOnce()
    {
        var roller = new FixedDiceRoller(5, 6);

        Assert.Equal(5 + 6 + 3, DiceExpression.Parse("1d8+3").Roll(roller, 2));
        Assert.Equal(0, roller.Remaining);
    }

    [Fact]
    public void Dice_InvalidConstruction_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DiceExpression(0, 6));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DiceExpression(1, 0));
    }
}
