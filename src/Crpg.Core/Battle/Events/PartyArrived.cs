using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// The party came in from another map of the campaign (Rulebook §18); <paramref name="Units"/> — its living heroes, in
/// order — stand on the entry. A detection check follows (maybe <see cref="CombatStarted"/>).
/// </summary>
public sealed record PartyArrived(IReadOnlyList<UnitId> Units) : IBattleEvent;
