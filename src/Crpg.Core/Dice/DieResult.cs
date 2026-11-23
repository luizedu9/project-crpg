namespace Crpg.Core.Dice;

/// <summary>One rolled die: its number of <paramref name="Sides"/> and the face it landed on (<c>1..Sides</c>).</summary>
public readonly record struct DieResult(int Sides, int Value);
