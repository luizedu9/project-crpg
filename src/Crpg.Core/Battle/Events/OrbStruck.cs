using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Caster"/>'s Ball Lightning on <paramref name="Orb"/> strikes <paramref name="Target"/> at a round's end
/// (Rulebook §5.4, §14); its <see cref="AttackRolled"/> and damage follow.
/// </summary>
public sealed record OrbStruck(UnitId Caster, GridPos Orb, UnitId Target) : IBattleEvent;
