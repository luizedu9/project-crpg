namespace Crpg.Core.Magic;

/// <summary>
/// Bulwark (Rulebook §16): before the d20 of an enemy's ranged attack or ranged spell aimed at the caster or an ally in
/// range (adjacent), the target's Defense against it rises by <paramref name="DefenseBonus"/> (a reaction bonus: only
/// the highest Defense bonus applies). A natural 20 is still a Critical.
/// </summary>
public sealed record BulwarkEffect(int DefenseBonus) : ReactionEffect;
