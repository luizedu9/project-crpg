namespace Crpg.Core.Items;

/// <summary>Kind of item (spec §3.12): groups it in the UI and decides which extra fields apply.</summary>
public enum ItemCategory
{
    /// <summary>Grants abilities while in the right hand.</summary>
    Weapon,

    /// <summary>Spent by abilities that need it; stacks.</summary>
    Ammunition,

    /// <summary>Worn in a body slot (none yet).</summary>
    Body,

    /// <summary>Used up from the bag for an effect on its user (Mana Crystal); stacks.</summary>
    Consumable,
}
