using Crpg.Core.Abilities;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Attacker"/> spends its reaction on an opportunity attack with <paramref name="Ability"/> against
/// <paramref name="Target"/>, who is leaving its reach (Rulebook §5). <see cref="AbilityUsed"/> and the attack's rolls follow.
/// </summary>
public sealed record OpportunityAttackMade(UnitId Attacker, UnitId Target, AbilityId Ability) : IBattleEvent;
