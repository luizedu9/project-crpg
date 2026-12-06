namespace Crpg.Core.Magic;

/// <summary>
/// Chain Reaction (Rulebook §16): on a Hit (not a Graze) each enemy in the area gains every chemical condition (Poisoned,
/// Corroded — <c>ConditionDefinition.Chemical</c>) that any enemy in the area held before the cast, from the caster.
/// </summary>
public sealed record ChainReactionEffect : SpellEffect;
