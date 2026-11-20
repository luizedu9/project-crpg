namespace Crpg.Core.Dice;

/// <summary>Production roller: the same seed always yields the same sequence, so battles can be replayed.</summary>
public sealed class SeededDiceRoller : IDiceRoller
{
    private readonly Random _random;

    /// <summary>Creates a roller from <paramref name="seed"/>.</summary>
    public SeededDiceRoller(int seed)
    {
        Seed = seed;
        _random = new Random(seed);
    }

    /// <summary>The seed this roller was created with.</summary>
    public int Seed { get; }

    /// <inheritdoc />
    public int Roll(int sides)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sides, 1);
        return _random.Next(1, sides + 1);
    }
}
