namespace Crpg.Core.Items;

/// <summary>
/// Worn gear (Rulebook §8.8, §8.9): armor (Chest), a shield (Left Hand) or a body piece (Head, Neck, Hands, Feet, Ring).
/// Works while equipped, with no action: its <see cref="Bonuses"/> count only in a slot.
/// </summary>
/// <param name="Id">Content id.</param>
/// <param name="Name">UI name.</param>
/// <param name="Slots">Slots it fits (body slots or the Left Hand; never the Right Hand or Ammunition).</param>
public sealed record GearDefinition(string Id, string Name, IReadOnlyList<EquipmentSlot> Slots)
    : ItemDefinition(Id, Name, Slots)
{
    /// <summary>What it changes while equipped.</summary>
    public GearBonuses Bonuses { get; init; } = GearBonuses.None;

    /// <inheritdoc />
    public override ItemCategory Category => ItemCategory.Body;
}
