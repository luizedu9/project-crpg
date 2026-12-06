using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// An object that doesn't last after combat goes away when the combat ends (Rulebook §18); <see cref="UnitDefeated"/>
/// follows and frees its cells.
/// </summary>
public sealed record ObjectMelted(UnitId Unit) : IBattleEvent;
