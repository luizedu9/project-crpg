using Crpg.Core.Battle.Commands;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// A debug cheat (<see cref="CheatCommand"/>) was used on <paramref name="Unit"/>: <paramref name="Detail"/> says what
/// it did. The ordinary events of its changes follow (healing, pools, levels, defeats…).
/// </summary>
public sealed record CheatUsed(UnitId Unit, CheatKind Kind, string Detail) : IBattleEvent;
