namespace Crpg.Core.Units;

/// <summary>
/// The result of walking a path with action tokens (<see cref="StrideSteps.Walk"/>): the index of the last cell
/// reached, the movement points paid, the Stride actions started (tokens spent), the steps paid with the unit's own
/// points (not Surge's), and the resources afterwards.
/// </summary>
public sealed record StrideWalk(int Reached, int Cost, int StridesStarted, int OwnSteps, TurnResources After);
