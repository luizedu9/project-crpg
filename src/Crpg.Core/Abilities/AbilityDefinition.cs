using Crpg.Core.Dice;
using Crpg.Core.Magic;

namespace Crpg.Core.Abilities;

/// <summary>Immutable ability content (spec §3.5).</summary>
/// <param name="Id">Identity, unique within a unit.</param>
/// <param name="Name">UI name.</param>
/// <param name="Description">UI text.</param>
/// <param name="Kind">Melee or ranged attack.</param>
/// <param name="MinRange">Minimum octagonal distance to the target.</param>
/// <param name="MaxRange">Maximum octagonal distance to the target.</param>
/// <param name="RequiresLineOfSight">Whether the target must be visible (§3.6).</param>
/// <param name="TargetRule">What may be targeted.</param>
/// <param name="AttackBonus">Added to the d20 attack roll.</param>
/// <param name="Damage">Damage dice on hit.</param>
/// <param name="DamageType">Damage type.</param>
/// <param name="Cost">Turn resource consumed.</param>
/// <param name="VisualId">Presentation key; no gameplay effect.</param>
/// <param name="ConsumesWeapon">Using it removes the granting weapon from the inventory (e.g. a thrown lance), hit or miss.</param>
/// <param name="Spell">Spell data (school, energy cost, effects) when <paramref name="Kind"/> is <see cref="AbilityKind.Spell"/>.</param>
public sealed record AbilityDefinition(
    AbilityId Id,
    string Name,
    string Description,
    AbilityKind Kind,
    int MinRange,
    int MaxRange,
    bool RequiresLineOfSight,
    TargetRule TargetRule,
    int AttackBonus,
    DiceExpression Damage,
    DamageType DamageType,
    AbilityCost Cost,
    string VisualId,
    bool ConsumesWeapon = false,
    SpellDefinition? Spell = null)
{
    /// <summary>True for melee and ranged weapon attacks (they roll to hit and deal <see cref="Damage"/>).</summary>
    public bool IsAttack => Kind is AbilityKind.MeleeAttack or AbilityKind.RangedAttack;

    /// <summary>True for spells.</summary>
    public bool IsSpell => Kind == AbilityKind.Spell;
}
