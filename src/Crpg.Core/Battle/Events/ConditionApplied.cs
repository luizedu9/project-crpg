using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Unit"/> gained (or refreshed) a condition lasting <paramref name="Turns"/> turns of
/// <paramref name="Clock"/> (the caster, or the bearer itself — Rulebook §7); <paramref name="Stacks"/> held now
/// (Corruption). <paramref name="Turns"/> is 0 for a condition that lasts only this turn or until the combat ends.
/// </summary>
public sealed record ConditionApplied(
    UnitId Unit, string ConditionId, string Name, int Turns, UnitId Clock, int Stacks = 1) : IBattleEvent;
