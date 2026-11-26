using Crpg.Core.Abilities;

namespace Crpg.Core.Battle.Events;

/// <summary>The number a roll had to reach (a Defense) and its outcome tier.</summary>
public sealed record RollCheck(int TargetNumber, RollOutcome Outcome)
{
    /// <summary>A Hit or a Critical.</summary>
    public bool Success => Outcome >= RollOutcome.Hit;

    /// <summary>A natural 20.</summary>
    public bool Critical => Outcome == RollOutcome.Critical;

    /// <summary>A Graze.</summary>
    public bool Graze => Outcome == RollOutcome.Graze;
}
