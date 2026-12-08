namespace Crpg.Core.Magic;

/// <summary>
/// Mirage (Rulebook §15): when an attack roll against the caster would Hit, Graze or Critical-hit it — weapon,
/// opportunity, single-target spell, its roll in an area or a lightning jump — the outcome drops one tier (a natural-20
/// Critical too). Not offered when the attack was already downgraded (one downgrade per attack, Rulebook §2.2).
/// </summary>
public sealed record MirageEffect : ReactionEffect;
