namespace Crpg.Core.Magic;

/// <summary>
/// Launch (Rulebook §10): the ally is thrown in the straight line the caster picks (<c>UseAbilityCommand.SecondTarget</c>)
/// and lands on the farthest free cell before a wall, object or unit, at most <paramref name="Cells"/> away
/// (<see cref="SpellMoves.LaunchLanding"/>). It ignores the ground states on the way (only the landing cell's apply),
/// provokes no Opportunity Attacks, gives no kinetic, and isn't a shove (Anchor, Pinned, Heavy and Buoyant don't change
/// it). Landing adjacent to an enemy, it gains <paramref name="ConditionId"/> (Launched: its next melee attack +1d6).
/// </summary>
public sealed record LaunchEffect(int Cells, string ConditionId) : SpellEffect;
