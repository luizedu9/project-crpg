using Crpg.Core.Abilities;
using Crpg.Core.Magic;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Spell content (MAGIC_SPEC §5, §7) edited as <c>content/spells/*.tres</c>; mapped by <see cref="ContentMapper"/>.</summary>
[GlobalClass]
public partial class SpellResource : Resource
{
    /// <summary>Identity, unique within a unit (e.g. <c>push</c>).</summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>UI name.</summary>
    [Export] public string Name { get; set; } = "";

    /// <summary>UI text.</summary>
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";

    /// <summary>School (action bar group).</summary>
    [Export] public SpellSchool School { get; set; }

    /// <summary>Minimum octagonal distance to the target.</summary>
    [Export] public int MinRange { get; set; } = 1;

    /// <summary>Maximum octagonal distance to the target.</summary>
    [Export] public int MaxRange { get; set; } = 1;

    /// <summary>Whether the target must be visible.</summary>
    [Export] public bool RequiresLineOfSight { get; set; } = true;

    /// <summary>Melee (touch) or ranged (missile): the defense used against it and the melee / ranged rules that apply.</summary>
    [Export] public Delivery Delivery { get; set; }

    /// <summary>What may be targeted.</summary>
    [Export] public TargetRule TargetRule { get; set; }

    /// <summary>Turn resource spent: the Action, the bonus action (Haste) or the reaction (reaction spells are never clicked).</summary>
    [Export] public AbilityCost Cost { get; set; }

    /// <summary>Mana paid on every cast (MAGIC_SPEC §4).</summary>
    [Export] public int CostMana { get; set; }

    /// <summary>Kinetic paid on every cast; Kinetic school only (0 for Thermal spells).</summary>
    [Export] public int CostKinetic { get; set; }

    /// <summary>
    /// Spend <b>all</b> the caster's kinetic, with <see cref="CostKinetic"/> as the minimum (Momentum Strike); Kinetic
    /// school only.
    /// </summary>
    [Export] public bool SpendAllKinetic { get; set; }

    /// <summary>Consequence on the caster's thermal after the cast, hit or miss (Fire Bolt −2, Ice Grasp +2).</summary>
    [Export] public int CasterThermal { get; set; }

    /// <summary>Whether casting requires the caster's thermal to be at most <see cref="ThermalAtMost"/> (MAGIC_SPEC §4.2).</summary>
    [Export] public bool HasThermalRequirement { get; set; }

    /// <summary>The warmest thermal the caster may have to cast (Ice Wall −4); used with <see cref="HasThermalRequirement"/>.</summary>
    [Export] public int ThermalAtMost { get; set; }

    /// <summary>Whether casting requires the caster's thermal to be at least <see cref="ThermalAtLeast"/> (MAGIC_SPEC §4.2).</summary>
    [Export] public bool HasThermalMinimum { get; set; }

    /// <summary>The coldest thermal the caster may have to cast (Cauterize +2); used with <see cref="HasThermalMinimum"/>.</summary>
    [Export] public int ThermalAtLeast { get; set; }

    /// <summary>Area of effect (Fireball: Radius; Cone of Cold: Cone); None = a single target. Area spells target a cell.</summary>
    [Export] public SpellAreaShape AreaShape { get; set; }

    /// <summary>The area's radius or cone length (Fireball 1, Cone of Cold 3).</summary>
    [Export] public int AreaSize { get; set; } = 1;

    /// <summary>Condition the target must have (Detonate: <c>overheated</c>, Shatter: <c>frostbite</c>); empty = none.</summary>
    [Export] public string TargetCondition { get; set; } = "";

    /// <summary>Each cast spends one <see cref="AmmoType"/> from the Ammunition slot, hit or miss (Fling: Shot).</summary>
    [Export] public bool UsesAmmunition { get; set; }

    /// <summary>The ammunition spent when <see cref="UsesAmmunition"/> is set.</summary>
    [Export] public Crpg.Core.Items.AmmoType AmmoType { get; set; }

    /// <summary>Effects in order.</summary>
    [Export] public Godot.Collections.Array<SpellEffectResource> Effects { get; set; } = [];

    /// <summary>Presentation key (animation / VFX lookup); no gameplay effect.</summary>
    [Export] public string VisualId { get; set; } = "";

    /// <summary>Action bar icon; null shows the name.</summary>
    [Export] public Texture2D? Icon { get; set; }
}
