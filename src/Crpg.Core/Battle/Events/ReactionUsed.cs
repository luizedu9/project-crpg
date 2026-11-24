using Crpg.Core.Abilities;
using Crpg.Core.Units;

namespace Crpg.Core.Battle.Events;

/// <summary>
/// <paramref name="Reactor"/> spends its reaction on <paramref name="Ability"/> (a reaction spell; opportunity attacks use
/// <see cref="OpportunityAttackMade"/>); its cost and effect follow (MAGIC_SPEC §7.13).
/// </summary>
public sealed record ReactionUsed(
    UnitId Reactor, AbilityId Ability, ReactionTrigger Trigger, UnitId Source, UnitId Target) : IBattleEvent;
