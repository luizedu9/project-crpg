using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Refine put one <paramref name="ItemId"/> (<paramref name="Name"/>) in <paramref name="Unit"/>'s bag (Rulebook §17); it
/// now holds <paramref name="Total"/>. The <c>DiceRolled(ReagentRoll)</c> that picked it comes first.
/// </summary>
public sealed record ReagentGained(UnitId Unit, string ItemId, string Name, int Total) : IBattleEvent;
