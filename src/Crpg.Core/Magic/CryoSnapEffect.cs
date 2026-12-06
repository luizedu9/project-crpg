namespace Crpg.Core.Magic;

/// <summary>
/// Cryo Snap (Rulebook §12): after an enemy Hits or Grazes the caster in melee, the attacker receives a chilling effect (no
/// roll) and the caster gains <paramref name="Heat"/>.
/// </summary>
public sealed record CryoSnapEffect(int Heat) : ReactionEffect;
