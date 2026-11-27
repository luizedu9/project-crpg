namespace Crpg.Core.Units;

/// <summary>
/// The result of walking a path with action tokens (<see cref="StrideSteps.Walk"/>): the index of the last cell
/// reached, the movement points paid, the Stride actions started (tokens spent), how many Stride actions earned kinetic
/// (Rulebook §9.4: they ended far enough from where they began), and the resources afterwards.
/// </summary>
public sealed record StrideWalk(int Reached, int Cost, int StridesStarted, int KineticStrides, TurnResources After);
