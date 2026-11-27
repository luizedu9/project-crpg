using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// A Chemistry cost spent <paramref name="Count"/> of the Reagent <paramref name="ItemId"/> from <paramref name="Unit"/>'s
/// bag (Rulebook §8.5); <paramref name="Remaining"/> are left.
/// </summary>
public sealed record ReagentSpent(UnitId Unit, string ItemId, int Count, int Remaining) : IBattleEvent;
