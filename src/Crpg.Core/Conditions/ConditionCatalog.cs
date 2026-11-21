using Crpg.Core.Abilities;

namespace Crpg.Core.Conditions;

/// <summary>
/// The conditions the rules can apply (PROJECT_SPEC §3.14), part of <c>RulesConfig.Conditions</c>. Conditions are not
/// tied to what causes them: thermal overload applies <see cref="Overheated"/> / <see cref="Frostbite"/> today, and
/// other systems may apply these or new ones later.
/// </summary>
public sealed record ConditionCatalog
{
    /// <summary>The spec's conditions.</summary>
    public static ConditionCatalog Default { get; } = new();

    /// <summary>Melee damage dealt is halved, for 2 own turns.</summary>
    public ConditionDefinition Overheated { get; init; } = new(
        "overheated", "Overheated", "Melee damage dealt is halved.", 2,
        [new DamageDealtModifier(AbilityKind.MeleeAttack, 1, 2)]);

    /// <summary>Ranged damage dealt is halved, for 2 own turns.</summary>
    public ConditionDefinition Frostbite { get; init; } = new(
        "frostbite", "Frostbite", "Ranged damage dealt is halved.", 2,
        [new DamageDealtModifier(AbilityKind.RangedAttack, 1, 2)]);
}
