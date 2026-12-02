using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="User"/> used <paramref name="Ability"/> on <paramref name="Target"/>; <paramref name="VisualId"/> drives
/// presentation and <paramref name="Source"/> tells whether the weapon in hand was used.
/// </summary>
public sealed record AbilityUsed(UnitId User, AbilityId Ability, GridPos Target, string VisualId, AbilitySource Source)
    : IBattleEvent;
