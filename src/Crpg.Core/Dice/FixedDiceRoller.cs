namespace Crpg.Core.Dice;

/// <summary>Deterministic roller returning a fixed sequence of values; for tests and replays.</summary>
public sealed class FixedDiceRoller : IDiceRoller
{
    private readonly Queue<int> _rolls;

    /// <summary>Creates a roller that returns <paramref name="rolls"/> in order.</summary>
    public FixedDiceRoller(params int[] rolls)
    {
        _rolls = new Queue<int>(rolls);
    }

    /// <summary>Rolls not yet consumed.</summary>
    public int Remaining => _rolls.Count;

    /// <summary>Returns the next value; throws when the sequence is exhausted or the value exceeds <paramref name="sides"/>.</summary>
    public int Roll(int sides)
    {
        if (!_rolls.TryDequeue(out var value))
        {
            throw new InvalidOperationException($"FixedDiceRoller exhausted while rolling a d{sides}.");
        }

        if (value < 1 || value > sides)
        {
            throw new InvalidOperationException($"Fixed roll {value} is impossible on a d{sides}.");
        }

        return value;
    }
}
