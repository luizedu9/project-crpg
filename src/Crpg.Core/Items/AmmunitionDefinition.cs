using Crpg.Core.Magic;

namespace Crpg.Core.Items;

/// <summary>
/// Ammunition content (INVENTORY_SPEC §4): fits the Ammunition slot and stacks. Abilities that need
/// <paramref name="AmmoType"/> spend one per use; on a hit, <paramref name="OnHit"/> applies to the target after the
/// damage (Fire Arrow: <see cref="ThermalEffect"/> +3).
/// </summary>
/// <param name="Id">Content id.</param>
/// <param name="Name">UI name.</param>
/// <param name="AmmoType">Kind of ammunition.</param>
/// <param name="OnHit">Effects on the target after a hit's damage; only <see cref="ThermalEffect"/> for now.</param>
public sealed record AmmunitionDefinition(string Id, string Name, AmmoType AmmoType, IReadOnlyList<SpellEffect> OnHit)
    : ItemDefinition(Id, Name, [EquipmentSlot.Ammunition])
{
    /// <inheritdoc />
    public override ItemCategory Category => ItemCategory.Ammunition;

    /// <inheritdoc />
    public override bool Stackable => true;
}
