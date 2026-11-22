using Godot;

namespace Crpg.Game.Data;

/// <summary>Base of item content (INVENTORY_SPEC §2): weapons and ammunition derive from it.</summary>
[GlobalClass]
public abstract partial class ItemResource : Resource
{
    /// <summary>Content id.</summary>
    [Export] public string Id { get; set; } = "";

    /// <summary>UI name.</summary>
    [Export] public string Name { get; set; } = "";

    /// <summary>UI text.</summary>
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";

    /// <summary>Icon in the inventory and, for weapons, the sprite drawn in the holder's hand; null shows nothing.</summary>
    [Export] public Texture2D? Sprite { get; set; }
}
