using Crpg.Core.Abilities;
using Crpg.Core.Grid;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// An opportunity attack a move provokes (Rulebook §6.2): <paramref name="Reactor"/> strikes with <paramref name="Ability"/>
/// as the mover leaves <paramref name="From"/>, the cell at index <paramref name="Step"/> of the path.
/// </summary>
public sealed record OpportunityThreat(UnitId Reactor, AbilityId Ability, GridPos From, int Step);
