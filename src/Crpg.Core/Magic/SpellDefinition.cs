namespace Crpg.Core.Magic;

/// <summary>The spell part of an ability (MAGIC_SPEC §5): school, energy cost and ordered effects.</summary>
public sealed record SpellDefinition(SpellSchool School, EnergyCost Cost, IReadOnlyList<SpellEffect> Effects);
