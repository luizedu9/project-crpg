using Godot;

namespace Crpg.Game.Data;

/// <summary>Weapon content edited as <c>content/weapons/*.tres</c>: a source of abilities, held in the right hand.</summary>
[GlobalClass]
public partial class WeaponResource : ItemResource
{
    /// <summary>Abilities the weapon grants.</summary>
    [Export] public Godot.Collections.Array<AbilityResource> Abilities { get; set; } = [];

    /// <summary>Keeps the left hand empty while held (Recurve Bow, Javelin).</summary>
    [Export] public bool TwoHanded { get; set; }

    /// <summary>Can also be held in the left hand (dual wielding; no left-hand abilities yet).</summary>
    [Export] public bool OffHand { get; set; }
}
