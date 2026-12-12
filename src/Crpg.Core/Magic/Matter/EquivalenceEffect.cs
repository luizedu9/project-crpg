namespace Crpg.Core.Magic;

/// <summary>
/// Equivalence (Rulebook §17): a reaction when an enemy's attack or spell that Hits (not a Graze) is about to give the
/// caster or an ally within the spell's range of it a condition, heating or chilling. Taken, the reactor and its allies
/// within <paramref name="Reach"/> of it are covered for the rest of that cast: the attacker receives their conditions,
/// heating and chilling instead, and half the damage each would take (rounded down) (<c>Reactions.OfferEquivalence</c>).
/// </summary>
public sealed record EquivalenceEffect(int Reach = 3) : ReactionEffect;
