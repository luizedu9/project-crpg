namespace Crpg.Core.Items;

/// <summary>
/// Immutable item content (INVENTORY_SPEC §2): everything a unit carries. <see cref="Slots"/> lists where it can be
/// equipped (empty = carried only).
/// </summary>
/// <param name="Id">Content id, unique within a unit's inventory.</param>
/// <param name="Name">UI name.</param>
/// <param name="Slots">Slots the item fits in, in order of preference.</param>
public abstract record ItemDefinition(string Id, string Name, IReadOnlyList<EquipmentSlot> Slots)
{
    /// <summary>UI text.</summary>
    public string Description { get; init; } = "";

    /// <summary>Weapon, ammunition or body item.</summary>
    public abstract ItemCategory Category { get; }

    /// <summary>Copies share one bag entry with a quantity (ammunition); weapons don't stack.</summary>
    public virtual bool Stackable => false;

    /// <summary>True when the item lists at least one slot.</summary>
    public bool IsEquippable => Slots.Count > 0;

    /// <summary>True when the item can go in <paramref name="slot"/>.</summary>
    public bool Fits(EquipmentSlot slot) => Slots.Contains(slot);
}
