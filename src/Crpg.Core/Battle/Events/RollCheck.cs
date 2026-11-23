namespace Crpg.Core.Battle.Events;

/// <summary>The number a roll had to reach (an AC) and how it went.</summary>
public sealed record RollCheck(int TargetNumber, bool Success, bool Critical);
