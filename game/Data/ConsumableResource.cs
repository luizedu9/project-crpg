using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Consumable content edited as <c>content/consumables/*.tres</c> (Rulebook §8): carried in the bag, stacks, used up
/// (double-click in the inventory) for an effect on its user. At least one effect must be set.
/// </summary>
[GlobalClass]
public partial class ConsumableResource : ItemResource
{
    /// <summary>Mana dice given to the user, up to its maximum (Mana Shard 1d4 / 2d4 / 3d4); empty = none.</summary>
    [Export] public string RestoreMana { get; set; } = "";

    /// <summary>HP dice healed on the user, up to its maximum (Vitality Salve 1d4 / 2d4 / 3d4); empty = none.</summary>
    [Export] public string Heal { get; set; } = "";

    /// <summary>
    /// Gets an Unconscious party member up with 1 HP, outside combat only (Rousing Draught, Rulebook §3.3); the only effect
    /// when set.
    /// </summary>
    [Export] public bool Rouse { get; set; }

    /// <summary>Kinetic the user gains, in combat only (Kinetic Tonic 3, Rulebook §8.4); 0 = none.</summary>
    [Export] public int Kinetic { get; set; }

    /// <summary>How far the user's Thermal moves toward 0, in combat only (Tempering Draught 4, Rulebook §8.4); 0 = none.</summary>
    [Export] public int Temper { get; set; }

    /// <summary>
    /// A condition id the user gains as if it cast it on itself, in combat only (Static Phial <c>charged</c>, Stoneskin
    /// Draught <c>stoneskin</c>; Rulebook §8.4); empty = none.
    /// </summary>
    [Export] public string Condition { get; set; } = "";

    /// <summary>Action tokens a use spends in combat (salves and shards: 1, Rulebook §8.4).</summary>
    [Export] public int CostTokens { get; set; }
}
