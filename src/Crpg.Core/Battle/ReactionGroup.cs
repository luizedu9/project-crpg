using Crpg.Core.Units;

namespace Crpg.Core.Battle;

/// <summary>
/// Every reaction offered at one moment that waits for the player (Rulebook §6.1): one shot about to fly, one cell being
/// left, one blow landing. Each reactor takes at most one of its offers; with <paramref name="OneEachAbility"/> (reaction
/// spells) each spell is taken by one reactor at most. Answer with <c>ReactCommand</c>.
/// </summary>
/// <param name="Offers">The offers in order (reactor by reactor in initiative order, the order they apply in).</param>
/// <param name="OneEachAbility">True: a spell picked by one reactor can't be picked by another (Accelerate Shot once per shot).</param>
public sealed record ReactionGroup(IReadOnlyList<PendingReaction> Offers, bool OneEachAbility)
{
    /// <summary>The reactors in the group, in order of their first offer.</summary>
    public IReadOnlyList<UnitId> Reactors => Offers.Select(o => o.Reactor).Distinct().ToList();

    /// <summary>The offers of <paramref name="reactor"/>, in order.</summary>
    public IReadOnlyList<PendingReaction> OffersOf(UnitId reactor) => Offers.Where(o => o.Reactor == reactor).ToList();

    /// <summary>
    /// Whether <paramref name="taken"/> is a valid answer: offers of this group, at most one per reactor and (with
    /// <see cref="OneEachAbility"/>) at most one per ability.
    /// </summary>
    public bool IsValidChoice(IReadOnlyList<PendingReaction> taken)
    {
        ArgumentNullException.ThrowIfNull(taken);
        return taken.All(Offers.Contains)
            && taken.Select(o => o.Reactor).Distinct().Count() == taken.Count
            && (!OneEachAbility || taken.Select(o => o.Ability).Distinct().Count() == taken.Count);
    }

    /// <summary>
    /// Whether <paramref name="offer"/> can still be added to <paramref name="taken"/>: its reactor and (with
    /// <see cref="OneEachAbility"/>) its ability aren't taken yet.
    /// </summary>
    public bool CanAdd(IReadOnlyList<PendingReaction> taken, PendingReaction offer)
    {
        ArgumentNullException.ThrowIfNull(taken);
        ArgumentNullException.ThrowIfNull(offer);
        return !taken.Any(t => t.Reactor == offer.Reactor || (OneEachAbility && t.Ability == offer.Ability));
    }
}
