using Crpg.Core.Items;
using Godot;

namespace Crpg.Game.Data;

/// <summary>Ammunition content edited as <c>content/ammunition/*.tres</c> (INVENTORY_SPEC §4): stacks, fits the Ammunition slot.</summary>
[GlobalClass]
public partial class AmmunitionResource : ItemResource
{
    /// <summary>Kind of ammunition (which abilities can spend it).</summary>
    [Export] public AmmoType AmmoType { get; set; }

    /// <summary>Effects on the target after a hit's damage (only thermal for now, e.g. Fire Arrow +3).</summary>
    [Export] public Godot.Collections.Array<SpellEffectResource> OnHit { get; set; } = [];
}
