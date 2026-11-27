namespace Crpg.Core.Magic;

/// <summary>
/// Neutralize (Rulebook §17): a reaction when one of <paramref name="Conditions"/> (Corroded, Poisoned) is about to be
/// given to the caster or an ally within the spell's range of it (no line of sight) — the condition isn't applied; the
/// damage still is (<c>Reactions.OfferNeutralize</c>).
/// </summary>
public sealed record NeutralizeEffect(IReadOnlyList<string> Conditions) : ReactionEffect;
