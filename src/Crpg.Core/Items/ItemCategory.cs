namespace Crpg.Core.Items;

/// <summary>Kind of item (Rulebook §8): groups it in the UI and decides which extra fields apply.</summary>
public enum ItemCategory
{
    /// <summary>Grants abilities while in the right hand.</summary>
    Weapon,

    /// <summary>Spent by abilities that need it; stacks.</summary>
    Ammunition,

    /// <summary>Worn gear: armor, shields and body pieces (Rulebook §8.8, §8.9).</summary>
    Body,

    /// <summary>Used up from the bag for an effect on its user (Mana Shard); stacks.</summary>
    Consumable,

    /// <summary>Spent from the bag by Chemistry spells (Rulebook §8.5); stacks, not usable on its own.</summary>
    Reagent,
}
