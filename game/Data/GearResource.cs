using Crpg.Core.Items;
using Godot;

namespace Crpg.Game.Data;

/// <summary>
/// Worn gear edited as <c>content/gear/*.tres</c> (Rulebook §8.8, §8.9): armor (Chest), a shield (Left Hand) or a body
/// piece; works while equipped. A ring fits either ring slot.
/// </summary>
[GlobalClass]
public partial class GearResource : ItemResource
{
    /// <summary>The slot it is worn in: a body slot or the Left Hand (a shield).</summary>
    [Export] public EquipmentSlot Slot { get; set; } = EquipmentSlot.Chest;

    /// <summary>Added to Defense (armor +2 … +6, shields +1 / +2; Rulebook §8.8).</summary>
    [Export] public int Defense { get; set; }

    /// <summary>Added to Stride (heavy gear −1; Rulebook §8.8).</summary>
    [Export] public int Stride { get; set; }

    /// <summary>Added to the kinetic a long Stride action gives (Momentum Greaves +1; Rulebook §8.9).</summary>
    [Export] public int KineticPerStride { get; set; }

    /// <summary>Added to maximum Heat (Salamander Torc +2; Rulebook §8.9).</summary>
    [Export] public int HeatMax { get; set; }

    /// <summary>Added to a lightning jump's range (Conductor's Circlet +1; Rulebook §8.9).</summary>
    [Export] public int JumpRange { get; set; }

    /// <summary>Added to the maximum of one component, chosen when equipped (Alembic Bracers +1; Rulebook §8.9).</summary>
    [Export] public int ComponentMax { get; set; }

}
