using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Consumable content edited as <c>content/consumables/*.tres</c> (spec §3.12): carried in the bag, stacks, used up
/// (double-click in the inventory) for an effect on its user. At least one effect must be set.
/// </summary>
[GlobalClass]
public partial class ConsumableResource : ItemResource
{
    /// <summary>Mana dice given to the user, up to its maximum (Mana Crystal 1d4 / 2d4 / 3d4); empty = none.</summary>
    [Export] public string RestoreMana { get; set; } = "";

    /// <summary>HP dice healed on the user, up to its maximum (Healing Potion 1d4 / 2d4 / 3d4); empty = none.</summary>
    [Export] public string Heal { get; set; } = "";

    /// <summary>Actions a use spends (0 = free).</summary>
    [Export] public int CostActions { get; set; }

    /// <summary>Movement points a use spends (0 = free).</summary>
    [Export] public int CostMovePoints { get; set; }

    /// <summary>Bonus actions a use spends (potions and crystals: 1).</summary>
    [Export] public int CostBonusActions { get; set; }
}
