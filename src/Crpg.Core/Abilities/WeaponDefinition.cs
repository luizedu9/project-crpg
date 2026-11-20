namespace Crpg.Core.Abilities;

/// <summary>Immutable weapon content: a named source of abilities (spec §3.5).</summary>
public sealed record WeaponDefinition(string Id, string Name, IReadOnlyList<AbilityDefinition> Abilities);
