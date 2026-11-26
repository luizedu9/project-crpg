namespace Crpg.Core.Magic;

/// <summary>
/// Static Bolt (Rulebook §14): before a physical projectile's d20 (the caster's or an ally's in range and sight), the
/// shot carries a charge: on a hit the target gets the condition <paramref name="ConditionId"/> (Charged), longer by the
/// reactor's Intellect bonus.
/// </summary>
public sealed record StaticBoltEffect(string ConditionId) : ReactionEffect;
