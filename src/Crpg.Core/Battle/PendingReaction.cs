using Crpg.Core.Abilities;
using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// A reaction the battle is waiting on (Rulebook §6.1): <paramref name="Reactor"/> may use <paramref name="Ability"/> now.
/// Answer with <c>ReactCommand</c>; no other command is accepted until then.
/// </summary>
/// <param name="Reactor">The unit that may react.</param>
/// <param name="Ability">Its opportunity attack or reaction spell.</param>
/// <param name="Trigger">What it reacts to.</param>
/// <param name="Source">Who caused it: the unit walking away, the shooter, the attacker.</param>
/// <param name="Target">Who it is about: the unit walking away, the one being shot or hit (the reactor itself for Absorb).</param>
/// <param name="Amount">
/// Deflect: the attack's total, to show it would miss; Absorb Impact: the damage about to be taken; otherwise 0.
/// </param>
public sealed record PendingReaction(
    UnitId Reactor, AbilityId Ability, ReactionTrigger Trigger, UnitId Source, UnitId Target, int Amount = 0);
