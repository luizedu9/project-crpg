namespace Crpg.Core.Magic;

/// <summary>
/// Cryo Shell (Rulebook §12.3): when an enemy's melee attack would Hit, Graze or Crit the caster (and before its
/// effects), the caster's Defense against it rises by <paramref name="DefenseBonus"/> and the roll is judged again;
/// offered only when that changes the outcome. A natural-20 Critical stays a Critical.
/// </summary>
public sealed record CryoShellEffect(int DefenseBonus) : ReactionEffect;
