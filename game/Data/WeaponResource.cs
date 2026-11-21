using Godot;

namespace Crpg.Game.Data;

/// <summary>Weapon content edited as <c>content/weapons/*.tres</c>: a named source of abilities.</summary>
[GlobalClass]
public partial class WeaponResource : Resource
{
    /// <summary>Content id.</summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>UI name.</summary>
    [Export] public string Name { get; set; } = "";

    /// <summary>Abilities the weapon grants.</summary>
    [Export] public Godot.Collections.Array<AbilityResource> Abilities { get; set; } = [];

    /// <summary>Sprite shown in the holder's hand and in the inventory; null shows nothing.</summary>
    [Export] public Texture2D? Sprite { get; set; }
}
