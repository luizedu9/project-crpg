using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Consumable content edited as <c>content/consumables/*.tres</c> (spec §3.12): carried in the bag, stacks, used up
/// (double-click in the inventory) for an effect on its user.
/// </summary>
[GlobalClass]
public partial class ConsumableResource : ItemResource
{
    /// <summary>Mana given to the user, up to its maximum (Mana Crystal 2 / 4 / 6).</summary>
    [Export] public int RestoreMana { get; set; }

    /// <summary>Actions a use spends (0 = free).</summary>
    [Export] public int CostActions { get; set; }

    /// <summary>Movement points a use spends (0 = free).</summary>
    [Export] public int CostMovePoints { get; set; }
}
