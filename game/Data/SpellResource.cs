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

    /// <summary>Which energy cost type.</summary>
    [Export] public SpellCostType CostType { get; set; } = SpellCostType.ResourceOrMana;

    /// <summary>Resource kind of the cost (ignored for <see cref="SpellCostType.Mana"/>).</summary>
    [Export] public EnergyKind CostKind { get; set; }

    /// <summary>Resource amount of the cost.</summary>
    [Export] public int CostAmount { get; set; }

    /// <summary>Mana amount of the cost (ignored for <see cref="SpellCostType.Resource"/>).</summary>
    [Export] public int CostMana { get; set; }

    /// <summary>Effects in order.</summary>
    [Export] public Godot.Collections.Array<SpellEffectResource> Effects { get; set; } = [];

    /// <summary>Presentation key (animation / VFX lookup); no gameplay effect.</summary>
    [Export] public string VisualId { get; set; } = "";
}
