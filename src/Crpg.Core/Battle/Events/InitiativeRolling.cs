using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Initiative is about to be rolled by <paramref name="Rollers"/>, in this order (Rulebook §5): at a battle's start, a
/// combat's start, or when enemies join one. One <see cref="DiceRolled"/> per roller follows; the dice tray lands them
/// together after the last.
/// </summary>
public sealed record InitiativeRolling(IReadOnlyList<UnitId> Rollers) : IBattleEvent;
