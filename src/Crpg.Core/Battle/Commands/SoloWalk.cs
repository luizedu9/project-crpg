using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Commands;

/// <summary>One hero walking on its own (an unlinked party, Rulebook §18): one step per world tick toward <paramref name="Destination"/>.</summary>
public sealed record SoloWalk(UnitId Unit, GridPos Destination);
