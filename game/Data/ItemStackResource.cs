using Godot;

namespace Crpg.Game.Data;

/// <summary>A starting item of a unit (INVENTORY_SPEC §5): the item, how many, and whether it starts equipped.</summary>
[GlobalClass]
public partial class ItemStackResource : Resource
{
    /// <summary>The item.</summary>
    [Export] public ItemResource? Item { get; set; }

    /// <summary>How many (1 for items that don't stack).</summary>
    [Export] public int Quantity { get; set; } = 1;

    /// <summary>Starts in the item's first slot (right hand for weapons, Ammunition slot for ammunition).</summary>
    [Export] public bool Equipped { get; set; }
}
