using Crpg.Core.Abilities;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Ability content (spec §3.5) edited as <c>content/abilities/*.tres</c>; mapped by <see cref="ContentMapper"/>.</summary>
[GlobalClass]
public partial class AbilityResource : Resource
{
    /// <summary>Identity, unique within a unit (e.g. <c>slash</c>).</summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>UI name.</summary>
    [Export] public string Name { get; set; } = "";

    /// <summary>UI text.</summary>
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";

    /// <summary>Melee or ranged attack.</summary>
    [Export] public AbilityKind Kind { get; set; }

    /// <summary>Minimum octagonal distance to the target.</summary>
    [Export] public int MinRange { get; set; } = 1;

    /// <summary>Maximum octagonal distance to the target.</summary>
    [Export] public int MaxRange { get; set; } = 1;

    /// <summary>Whether the target must be visible.</summary>
    [Export] public bool RequiresLineOfSight { get; set; } = true;

    /// <summary>What may be targeted.</summary>
    [Export] public TargetRule TargetRule { get; set; }

    /// <summary>Added to the d20 attack roll.</summary>
    [Export] public int AttackBonus { get; set; }

    /// <summary>Damage dice, e.g. <c>1d8+3</c>.</summary>
    [Export] public string Damage { get; set; } = "1d4";

    /// <summary>Damage type.</summary>
    [Export] public DamageType DamageType { get; set; }

    /// <summary>Turn resource consumed.</summary>
    [Export] public AbilityCost Cost { get; set; }

    /// <summary>Presentation key (animation / VFX lookup); no gameplay effect.</summary>
    [Export] public string VisualId { get; set; } = "";

    /// <summary>Using it removes the granting weapon from the inventory (e.g. a thrown lance).</summary>
    [Export] public bool ConsumesWeapon { get; set; }
}
