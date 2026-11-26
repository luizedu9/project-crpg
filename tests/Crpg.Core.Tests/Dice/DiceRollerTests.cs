using Crpg.Core.Dice;

namespace Crpg.Core.Tests.Dice;

/// <summary>Seeded and fixed rollers (Rulebook §2.1).</summary>
public sealed class DiceRollerTests
{
    [Fact]
    public void SeededRoller_SameSeed_SameSequence()
    {
        var a = new SeededDiceRoller(42);
        var b = new SeededDiceRoller(42);

        var first = Enumerable.Range(0, 50).Select(_ => a.Roll(20)).ToList();
        var second = Enumerable.Range(0, 50).Select(_ => b.Roll(20)).ToList();

        Assert.Equal(first, second);
    }

    [Fact]
    public void SeededRoller_RollsStayWithinOneToSides()
    {
        var roller = new SeededDiceRoller(7);
        var rolls = Enumerable.Range(0, 2000).Select(_ => roller.Roll(6)).ToList();

        Assert.All(rolls, r => Assert.InRange(r, 1, 6));
        Assert.Equal(6, rolls.Distinct().Count());
    }

    [Fact]
    public void FixedRoller_ReturnsValuesInOrder()
    {
        var roller = new FixedDiceRoller(20, 1, 7);

        Assert.Equal(20, roller.Roll(20));
        Assert.Equal(1, roller.Roll(20));
        Assert.Equal(7, roller.Roll(8));
    }

    [Fact]
    public void FixedRoller_Exhausted_Throws()
    {
        var roller = new FixedDiceRoller(3);
        roller.Roll(6);

        Assert.Throws<InvalidOperationException>(() => roller.Roll(6));
    }

    [Fact]
    public void FixedRoller_ValueAboveSides_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => new FixedDiceRoller(9).Roll(8));
    }
}
