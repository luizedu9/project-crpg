using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// Anchor (Rulebook §11): <paramref name="Reactor"/> held <paramref name="Target"/> in place against
/// <paramref name="Source"/>'s shove, pull or slide; the movement (and its collision) doesn't happen.
/// </summary>
public sealed record MovementAnchored(UnitId Reactor, UnitId Source, UnitId Target) : IBattleEvent;
