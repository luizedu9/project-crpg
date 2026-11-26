using Crpg.Core.Abilities;

namespace Crpg.Core.Items;

/// <summary>
/// Weapon content (PROJECT_SPEC §4.2, Rulebook §8): grants its abilities while in the right hand. Fits the right hand by
/// default; a weapon that can be dual wielded also lists the left hand.
/// </summary>
/// <param name="Id">Content id.</param>
/// <param name="Name">UI name.</param>
/// <param name="Abilities">Abilities the weapon grants.</param>
public sealed record WeaponDefinition(string Id, string Name, IReadOnlyList<AbilityDefinition> Abilities)
    : ItemDefinition(Id, Name, [EquipmentSlot.RightHand])
{
    /// <summary>Held in the right hand, keeps the left hand empty (Recurve Bow, Javelin).</summary>
    public bool TwoHanded { get; init; }

    /// <inheritdoc />
    public override ItemCategory Category => ItemCategory.Weapon;
}
