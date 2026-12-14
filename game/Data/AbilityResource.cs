using Crpg.Core.Abilities;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Ability content (PROJECT_SPEC §4.2) edited as <c>content/abilities/*.tres</c>; mapped by <see cref="ContentMapper"/>.</summary>
[GlobalClass]
public partial class AbilityResource : Resource
{
    /// <summary>Identity, unique within a unit (e.g. <c>slash</c>).</summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>UI name.</summary>
    [Export] public string Name { get; set; } = "";

    /// <summary>UI text.</summary>
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";

    /// <summary>Melee or ranged: the defense used against it and the melee / ranged rules that apply.</summary>
    [Export] public Delivery Delivery { get; set; }

    /// <summary>Minimum octagonal distance to the target.</summary>
    [Export] public int MinRange { get; set; } = 1;

    /// <summary>Maximum octagonal distance to the target.</summary>
    [Export] public int MaxRange { get; set; } = 1;

    /// <summary>Whether the target must be visible.</summary>
    [Export] public bool RequiresLineOfSight { get; set; } = true;

    /// <summary>What may be targeted.</summary>
    [Export] public TargetRule TargetRule { get; set; }

    /// <summary>Damage dice, e.g. <c>1d8</c> (the user's Might is added).</summary>
    [Export] public string Damage { get; set; } = "1d4";

    /// <summary>Damage type.</summary>
    [Export] public DamageType DamageType { get; set; }

    /// <summary>Turn resource consumed.</summary>
    [Export] public AbilityCost Cost { get; set; }

    /// <summary>Action tokens a use costs (every weapon and natural attack: 2, Rulebook §5.2); ignored for reactions.</summary>
    [Export] public int CostTokens { get; set; }

    /// <summary>Presentation key (animation / VFX lookup); no gameplay effect.</summary>
    [Export] public string VisualId { get; set; } = "";

    /// <summary>Action bar icon; null falls back to the weapon's sprite (weapon abilities) or the name.</summary>
    [Export] public Texture2D? Icon { get; set; }

    /// <summary>Using it removes the granting weapon from the inventory (e.g. a thrown javelin).</summary>
    [Export] public bool ConsumesWeapon { get; set; }

    /// <summary>Each use spends one <see cref="AmmoType"/> from the Ammunition slot (Rulebook §8).</summary>
    [Export] public bool UsesAmmunition { get; set; }

    /// <summary>The ammunition spent when <see cref="UsesAmmunition"/> is set.</summary>
    [Export] public Crpg.Core.Items.AmmoType AmmoType { get; set; }

    /// <summary>The attribute added to its d20 (Rulebook §2.2): Finesse by default; Intellect for the Electric Wand.</summary>
    [Export] public AttackAttribute AttackAttribute { get; set; } = AttackAttribute.Finesse;

    /// <summary>Each use spends one Charged (the Electric Wand, Rulebook §8): the user's own, else the nearest in reach.</summary>
    [Export] public bool SpendsCharge { get; set; }

    /// <summary>How far <see cref="SpendsCharge"/> reaches for a Charged unit.</summary>
    [Export] public int ChargeReach { get; set; } = 2;
}
