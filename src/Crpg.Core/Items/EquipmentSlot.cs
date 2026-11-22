namespace Crpg.Core.Items;

/// <summary>Where an item can be equipped (INVENTORY_SPEC §3). One item per slot.</summary>
public enum EquipmentSlot
{
    /// <summary>The weapon in hand: abilities come from the item here.</summary>
    RightHand,

    /// <summary>Off hand: shields and dual wielding (nothing fits yet); blocked by a two-handed weapon.</summary>
    LeftHand,

    /// <summary>One stack of ammunition, spent by abilities that need it.</summary>
    Ammunition,

    /// <summary>Body slot (no items yet).</summary>
    Head,

    /// <summary>Body slot (no items yet).</summary>
    Neck,

    /// <summary>Body slot (no items yet).</summary>
    Chest,

    /// <summary>Body slot (no items yet).</summary>
    Hands,

    /// <summary>Body slot (no items yet).</summary>
    Feet,

    /// <summary>Body slot (no items yet).</summary>
    Ring1,

    /// <summary>Body slot (no items yet).</summary>
    Ring2,
}
